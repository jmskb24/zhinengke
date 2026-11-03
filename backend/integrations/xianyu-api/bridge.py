import asyncio
import base64
import ctypes
import re
import json
import os
import inspect
import traceback
import sys
import time
from ctypes import wintypes
from pathlib import Path

import requests
from goofish_live import XianyuLive
from message import make_text

ROOT = Path(__file__).resolve().parents[2]
STORE_FILE = Path(os.environ.get("XIANYU_STORE_FILE", Path(os.environ.get("LOCALAPPDATA", "")) / "YunXiaoZhu" / "merchant-stores.json"))
BACKEND = os.environ.get("XIANYU_BACKEND_URL", "http://127.0.0.1:48081").rstrip("/")
POLL_SECONDS = float(os.environ.get("XIANYU_OUTBOUND_POLL_SECONDS", "1.5"))
ITEM_ID_KEYS = {"itemid", "auctionid", "goodsid", "idleitemid"}
ITEM_TITLE_KEYS = {"itemtitle", "itemname", "goodsname", "auctiontitle", "idleitemtitle", "spuname"}


def _normalized_key(value):
    return re.sub(r"[^a-z0-9]", "", str(value).lower())


def extract_item_context(payload):
    """Extract listing fields from the nested card payloads used by Xianyu IM."""
    result = {}
    candidates = []

    def walk(value, depth=0):
        if depth > 12:
            return
        if isinstance(value, dict):
            normalized = {_normalized_key(key): child for key, child in value.items()}
            item_id = next((normalized[key] for key in ITEM_ID_KEYS if key in normalized), None)
            item_title = next((normalized[key] for key in ITEM_TITLE_KEYS if key in normalized), None)
            price = next((normalized[key] for key in ("price", "priceincents", "itemprice") if key in normalized), None)
            image = next((normalized[key] for key in ("picurl", "imageurl", "cover", "coverurl") if key in normalized), None)
            if item_id or item_title:
                candidates.append({"itemId": item_id, "title": item_title, "price": price, "imageUrl": image})
            for child in value.values():
                walk(child, depth + 1)
        elif isinstance(value, list):
            for child in value:
                walk(child, depth + 1)

    walk(payload)
    for candidate in candidates:
        for key, value in candidate.items():
            if value not in (None, "") and key not in result:
                result[key] = value
    if result.get("itemId"):
        result["itemId"] = str(result["itemId"]).strip()
    if result.get("title"):
        result["title"] = str(result["title"]).strip()
    return result


def _find_listing_fields(value, depth=0):
    """Normalize useful listing details from the API's versioned response."""
    if depth > 12:
        return {}
    if isinstance(value, dict):
        fields = {_normalized_key(key): child for key, child in value.items()}
        title = next((fields[key] for key in ("itemtitle", "title", "itemname", "goodsname", "spuname") if key in fields and isinstance(fields[key], str)), None)
        price = next((fields[key] for key in ("price", "soldprice", "itemprice") if key in fields and not isinstance(fields[key], (dict, list))), None)
        images = next((fields[key] for key in ("picurl", "imageurl", "coverurl") if key in fields and isinstance(fields[key], str)), None)
        result = {key: value for key, value in (("title", title), ("price", price), ("imageUrl", images)) if value not in (None, "")}
        if result:
            return result
        for child in value.values():
            found = _find_listing_fields(child, depth + 1)
            if found:
                return found
    elif isinstance(value, list):
        for child in value:
            found = _find_listing_fields(child, depth + 1)
            if found:
                return found
    return {}


def find_message_details(payload):
    """Find the sender/message envelope across protocol versions."""
    if isinstance(payload, dict):
        normalized = {_normalized_key(key): value for key, value in payload.items()}
        if any(key in normalized for key in ("remindercontent", "sendmessage", "messagecontent")):
            return payload
        for child in payload.values():
            found = find_message_details(child)
            if found:
                return found
    elif isinstance(payload, list):
        for child in payload:
            found = find_message_details(child)
            if found:
                return found
    return None


def find_conversation_id(payload):
    if isinstance(payload, dict):
        for key, value in payload.items():
            normalized = _normalized_key(key)
            if normalized in {"cid", "conversationid", "conversationidstr"} and value:
                return str(value).split("@")[0]
            if str(key) == "2" and isinstance(value, str) and value:
                return value.split("@")[0]
        for child in payload.values():
            found = find_conversation_id(child)
            if found:
                return found
    elif isinstance(payload, list):
        for child in payload:
            found = find_conversation_id(child)
            if found:
                return found
    return ""


def extract_sync_data(message):
    """Handle syncPushPackage variants where data is an object or a list."""
    if not isinstance(message, (dict, list)):
        return None
    if isinstance(message, dict):
        for key, value in message.items():
            if _normalized_key(key) == "syncpushpackage":
                if isinstance(value, dict):
                    data = value.get("data")
                    if isinstance(data, list) and data:
                        first = data[0]
                        return first.get("data") if isinstance(first, dict) else first
                    if data is not None:
                        return data
                if isinstance(value, list):
                    return value[0] if value else None
            found = extract_sync_data(value)
            if found is not None:
                return found
    elif isinstance(message, list):
        for child in message:
            found = extract_sync_data(child)
            if found is not None:
                return found
    return None


def decode_sync_payload(value):
    """Decode plain JSON, base64-wrapped JSON, or the API's encrypted payload."""
    if isinstance(value, (dict, list)):
        return value
    if not isinstance(value, str):
        return None
    try:
        return json.loads(value)
    except (json.JSONDecodeError, TypeError):
        pass
    try:
        decoded = base64.b64decode(value, validate=True).decode("utf-8")
        return json.loads(decoded)
    except Exception:
        pass
    from utils.goofish_utils import decrypt
    return json.loads(decrypt(value))


class DATA_BLOB(ctypes.Structure):
    _fields_ = [("cbData", wintypes.DWORD), ("pbData", ctypes.POINTER(ctypes.c_byte))]


def decrypt_dpapi(value: str) -> str:
    if not value.startswith("dpapi:"):
        return value
    encrypted = base64.b64decode(value[6:])
    source = DATA_BLOB(len(encrypted), ctypes.cast(ctypes.create_string_buffer(encrypted), ctypes.POINTER(ctypes.c_byte)))
    result = DATA_BLOB()
    if not ctypes.windll.crypt32.CryptUnprotectData(ctypes.byref(source), None, None, None, None, 0, ctypes.byref(result)):
        raise OSError("Windows DPAPI could not decrypt the saved Xianyu cookie")
    try:
        return ctypes.string_at(result.pbData, result.cbData).decode("utf-8")
    finally:
        ctypes.windll.kernel32.LocalFree(result.pbData)


def load_stores():
    if not STORE_FILE.exists():
        raise RuntimeError(f"店铺配置不存在: {STORE_FILE}")
    data = json.loads(STORE_FILE.read_text(encoding="utf-8"))
    stores = [item for item in data.get("Stores", data.get("stores", [])) if item.get("Platform", item.get("platform")) == "xianyu"]
    if not stores:
        raise RuntimeError("没有配置闲鱼店铺，请在桌面客服端增加闲鱼店铺")
    for store in stores:
        if not (store.get("Cookies") or store.get("cookies")):
            raise RuntimeError(f"闲鱼店铺“{store.get('Name', store.get('name', '未命名'))}”没有 Cookie，请在桌面端重新配置")
    return stores


class Bridge(XianyuLive):
    def __init__(self, store):
        self.store = store
        self.store_id = store.get("Id") or store.get("id") or "xianyu-main"
        self.auto_reply = store.get("AutoReply", store.get("autoReply", True))
        super().__init__(decrypt_dpapi(store.get("Cookies", store.get("cookies", ""))))
        self.http = requests.Session()
        self.listing_contexts = {}

    async def handle_message(self, message, websocket):
        try:
            data = extract_sync_data(message)
            parsed = decode_sync_payload(data)
        except Exception as decode_error:
            print(f"[xianyu] sync packet decode failed: {decode_error}", flush=True)
            return
        try:
            cid = find_conversation_id(parsed)
            packet_item_context = extract_item_context(parsed)
            if cid and packet_item_context:
                self.listing_contexts[cid] = {
                    **self.listing_contexts.get(cid, {}),
                    **packet_item_context,
                    "updatedAt": time.time(),
                }
                print(f"[xianyu] listing context cached cid={cid} keys={list(packet_item_context)}", flush=True)
            details = find_message_details(parsed) or {}
            if not details:
                if packet_item_context:
                    print(f"[xianyu] listing packet without chat message cid={cid or 'unknown'} fields={list(packet_item_context)}", flush=True)
                return
            normalized_details = {_normalized_key(key): value for key, value in details.items()}
            text = str(normalized_details.get("remindercontent") or normalized_details.get("sendmessage") or normalized_details.get("messagecontent") or "").strip()
            cid = cid or find_conversation_id(parsed)
            if not cid:
                # Sync packets also include presence/ack/system events. They
                # can contain reminder-like fields without a conversation.
                # Ignore those packets and keep a compact diagnostic so a
                # protocol change can be inspected without logging cookies.
                if details:
                    print(f"[xianyu] ignored packet without cid keys={list(normalized_details)[:20]}", flush=True)
                    print(f"[xianyu] packet sample={repr(parsed)[:3000]}", flush=True)
                return
            item_context = {**self.listing_contexts.get(cid, {}), **packet_item_context}
            item_context.pop("updatedAt", None)
            if item_context.get("itemId"):
                try:
                    listing = await asyncio.to_thread(self.xianyu.get_item_info, item_context["itemId"])
                    item_context.update({key: value for key, value in _find_listing_fields(listing).items() if not item_context.get(key)})
                except Exception as error:
                    print(f"[xianyu] listing detail unavailable item={item_context['itemId']}: {error}", flush=True)
            if not text and not item_context:
                return
            if not text:
                text = "我想咨询这个商品"
            payload = {
                "storeId": self.store_id,
                "cid": cid,
                "customerId": normalized_details.get("senderuserid") or normalized_details.get("senduserid") or "",
                "customerName": normalized_details.get("remindertitle") or normalized_details.get("sendusername") or "闲鱼买家",
                "messageId": normalized_details.get("messageid") or normalized_details.get("msgid") or "",
                "autoReply": self.auto_reply,
                "text": text,
                "itemContext": item_context,
            }
            response = await asyncio.to_thread(self.http.post, f"{BACKEND}/api/xianyu/inbound", json=payload, timeout=20)
            response.raise_for_status()
        except Exception as error:
            print(f"[xianyu] inbound failed: {error}", flush=True)
            traceback.print_exc()

    async def send_pending(self):
        while True:
            try:
                response = await asyncio.to_thread(self.http.get, f"{BACKEND}/api/xianyu/outbound", params={"storeId": self.store_id}, timeout=10)
                response.raise_for_status()
                data = response.json().get("data", {})
                for item in data.get("list", []):
                    success, error = True, ""
                    try:
                        await self.send_msg(self.ws, item.get("cid", ""), item.get("receiverId", ""), make_text(item.get("text", "")))
                        await asyncio.sleep(0.25)
                    except Exception as send_error:
                        success, error = False, str(send_error)
                    await asyncio.to_thread(self.http.post, f"{BACKEND}/api/xianyu/outbound/{item['id']}/ack", json={"success": success, "error": error}, timeout=10)
            except Exception as error:
                print(f"[xianyu] outbound poll failed: {error}", flush=True)
            await asyncio.sleep(POLL_SECONDS)

    async def main(self):
        headers = {
            "Cookie": self.cookies_str,
            "Host": "wss-goofish.dingtalk.com",
            "Connection": "Upgrade",
            "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/133.0.0.0 Safari/537.36",
            "Origin": "https://www.goofish.com",
            "Accept-Language": "zh-CN,zh;q=0.9",
        }
        import websockets
        header_option = "additional_headers" if "additional_headers" in inspect.signature(websockets.connect).parameters else "extra_headers"
        async with websockets.connect(self.base_url, ping_interval=20, ping_timeout=20, **{header_option: headers}) as websocket:
            self.ws = websocket
            await self.init(websocket)
            asyncio.create_task(self.heart_beat(websocket))
            asyncio.create_task(self.send_pending())
            async for raw in websocket:
                try:
                    message = json.loads(raw)
                    headers = message.get("headers", {})
                    ack = {"code": 200, "headers": {"mid": headers.get("mid", ""), "sid": headers.get("sid", "")}}
                    for key in ("app-key", "ua", "dt"):
                        if key in headers:
                            ack["headers"][key] = headers[key]
                    await websocket.send(json.dumps(ack))
                    await self.handle_message(message, websocket)
                except Exception as error:
                    print(f"[xianyu] websocket message failed: {error}", flush=True)


async def run_store(store):
    bridge = Bridge(store)
    while True:
        try:
            print(f"[xianyu] connecting store={bridge.store_id}", flush=True)
            await bridge.main()
        except Exception as error:
            print(f"[xianyu] connection stopped store={bridge.store_id}: {error}", flush=True)
            try:
                await asyncio.to_thread(
                    bridge.http.post,
                    f"{BACKEND}/api/xianyu/status",
                    json={"storeId": bridge.store_id, "connected": False, "error": str(error)},
                    timeout=5,
                )
            except Exception:
                pass
        await asyncio.sleep(5)


async def main():
    stores = load_stores()
    await asyncio.gather(*(run_store(store) for store in stores))


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        sys.exit(0)

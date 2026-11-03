from __future__ import annotations

import argparse
import json
import sys
import urllib.error
import urllib.request
from uuid import uuid4


def login(base_url: str, username: str, password: str) -> tuple[str, str]:
    request = urllib.request.Request(
        f"{base_url.rstrip('/')}/demo/v1/login",
        data=json.dumps({"username": username, "password": password}).encode("utf-8"),
        headers={"Content-Type": "application/json"}, method="POST",
    )
    with urllib.request.urlopen(request, timeout=10) as response:
        payload = json.loads(response.read().decode("utf-8"))
    return payload["access_token"], payload["customer_id"]


def send(base_url: str, conversation_id: str, text: str, token: str | None = None) -> dict[str, object]:
    headers = {"Content-Type": "application/json; charset=utf-8"}
    if token:
        headers["Authorization"] = f"Bearer {token}"
    request = urllib.request.Request(
        f"{base_url.rstrip('/')}/demo/v1/messages",
        data=json.dumps({"channel": "cli", "conversation_id": conversation_id, "text": text}, ensure_ascii=False).encode("utf-8", errors="replace"),
        headers=headers,
        method="POST",
    )
    with urllib.request.urlopen(request, timeout=60) as response:
        return json.loads(response.read().decode("utf-8"))


def render_result(result: dict[str, object]) -> None:
    outbound = result.get("outbound_message") or {}
    handoff = result.get("handoff") or {}
    print(f"\nAgent> {outbound.get('content') or handoff.get('summary') or result.get('status')}")
    metadata = result.get("metadata") or {}
    route = metadata.get("route") or {}
    if route:
        print(f"  route={route.get('target_agent')} intent={route.get('intent')} trace={result.get('trace_id')}")
    for tool in metadata.get("tool_results") or []:
        print(f"  tool={tool.get('tool_name')} status={tool.get('status')}")
    if outbound.get("citations"):
        print(f"  citations={', '.join(outbound['citations'])}")
    if handoff:
        print(f"  handoff={handoff.get('reason')} priority={handoff.get('priority')}")


HELP = """\
Commands:
  /new       create a new customer conversation
  /trace     show the latest Agent trace and events
  /status    show the current conversation id
  /clear     clear terminal output
  /exit      end the Terminal Agent
"""


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    parser = argparse.ArgumentParser(description="Interactive CLI client for the customer-service Agent")
    parser.add_argument("--base-url", default="http://127.0.0.1:8000")
    parser.add_argument("--conversation-id", default=f"cli-{uuid4().hex}")
    parser.add_argument("--username", choices=["shopper_a", "shopper_b"])
    parser.add_argument("--password")
    args = parser.parse_args()
    token = None
    if args.username:
        import getpass
        try:
            token, customer_id = login(args.base_url, args.username, args.password or getpass.getpass("演示账号密码: "))
        except urllib.error.HTTPError as error:
            print(f"登录失败：HTTP {error.code}")
            return 1
        print(f"已登录客户账号：{customer_id}")
    print("智服云 · 云小服 Terminal Agent")
    print(f"CIL endpoint: {args.base_url}/demo/v1/messages")
    print("Customer-service mode: order, logistics, refunds, after-sales, handoff. Type /help for commands.\n")
    last_result: dict[str, object] | None = None
    while True:
        try:
            text = input("customer> ").strip()
        except (EOFError, KeyboardInterrupt):
            print("\n会话结束。"); return 0
        if text in {"/exit", "/quit", "退出"}:
            print("会话结束。"); return 0
        if text == "/help":
            print(HELP); continue
        if text == "/new":
            args.conversation_id = f"cli-{uuid4().hex}"; last_result = None
            print(f"new conversation: {args.conversation_id}"); continue
        if text == "/status":
            print(f"conversation={args.conversation_id}"); continue
        if text == "/trace":
            if last_result:
                print(json.dumps({"run_id": last_result.get("run_id"), "trace_id": last_result.get("trace_id"), "status": last_result.get("status"), "events": last_result.get("events"), "metadata": last_result.get("metadata")}, ensure_ascii=False, indent=2))
            else:
                print("No completed Agent run in this conversation.")
            continue
        if text == "/clear":
            print("\033[2J\033[H", end=""); continue
        if not text:
            continue
        try:
            result = send(args.base_url, args.conversation_id, text, token)
        except urllib.error.URLError as error:
            print(f"连接失败：{error.reason}")
            continue
        last_result = result
        render_result(result)


if __name__ == "__main__":
    raise SystemExit(main())

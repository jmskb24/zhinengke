import unittest

import base64
import json

from bridge import _find_listing_fields, decode_sync_payload, extract_item_context, find_message_details, find_conversation_id


class XianyuItemContextTests(unittest.TestCase):
    def test_extracts_item_card_nested_in_message_extension(self):
        message = {
            "1": {
                "10": {
                    "reminderContent": "这个还有吗",
                    "extension": {"itemInfo": {"itemId": "123456", "itemTitle": "复古黄铜氛围灯", "price": "30.00"}},
                }
            }
        }
        self.assertEqual(
            extract_item_context(message),
            {"itemId": "123456", "title": "复古黄铜氛围灯", "price": "30.00"},
        )

    def test_does_not_treat_unrelated_message_title_as_listing(self):
        self.assertEqual(extract_item_context({"title": "通知", "text": "欢迎使用闲鱼"}), {})

    def test_normalizes_listing_api_response(self):
        response = {"data": {"itemDO": {"title": "闲鱼在售商品", "soldPrice": "30.00", "picUrl": "https://img.example/item.png"}}}
        self.assertEqual(
            _find_listing_fields(response),
            {"title": "闲鱼在售商品", "price": "30.00", "imageUrl": "https://img.example/item.png"},
        )

    def test_finds_message_envelope_in_protocol_variant(self):
        payload = {"body": [{"sync": {"conversationId": "cid-9@goofish", "message": {"sendUserId": "buyer-9", "sendUserName": "买家", "sendMessage": "你好"}}}]}
        details = find_message_details(payload)
        self.assertEqual(details["sendMessage"], "你好")
        self.assertEqual(find_conversation_id(payload), "cid-9")

    def test_decodes_base64_wrapped_sync_json(self):
        payload = {"1": {"10": {"reminderContent": "靴子有 43 码吗", "senderUserId": "buyer-1"}}}
        wrapped = base64.b64encode(json.dumps(payload, ensure_ascii=False).encode("utf-8")).decode("ascii")
        decoded = decode_sync_payload(wrapped)
        self.assertEqual(find_message_details(decoded)["reminderContent"], "靴子有 43 码吗")


if __name__ == "__main__":
    unittest.main()

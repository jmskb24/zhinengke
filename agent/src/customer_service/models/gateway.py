from __future__ import annotations

from typing import Protocol

from customer_service.context.assembler import ConversationContext


class ModelGateway(Protocol):
    def answer(self, message: str, context: ConversationContext) -> str: ...


class StarterModelGateway:
    """Deterministic development fallback until a real model provider is configured."""

    def answer(self, message: str, context: ConversationContext) -> str:
        if message.startswith("[闲鱼商品咨询]"):
            item = message.split("商品：", 1)[1].split("。买家问题：", 1)[0] if "商品：" in message else "您咨询的商品"
            question = message.split("。买家问题：", 1)[1].strip() if "。买家问题：" in message else ""
            if any(word in question for word in ("尺码", "码", "大小", "库存", "有没有")):
                return f"您咨询的是闲鱼商品“{item}”。关于尺码和库存，请以当前商品页面可选规格为准；如果页面有 43 码可选即可直接下单，没有显示则暂时没有可拍库存。"
            return f"您咨询的“{item}”是当前闲鱼店铺商品。商品价格、规格和可拍数量请以闲鱼商品页面显示为准；您还想了解哪方面的信息？"
        if any(keyword in message for keyword in ("发票", "开票", "税号")):
            return "我可以协助您申请电子发票。我会先自动匹配您当前订单，再确认发票类型和抬头；企业发票还需要税号。"
        if any(keyword in message for keyword in ("价保", "退差价", "买贵", "降价")):
            return "我会先自动匹配您当前订单，再核验签收后七天价保资格和差价；请提供商品当前售价。"
        if any(keyword in message for keyword in ("\u7269\u6d41", "\u5feb\u9012", "\u53d1\u8d27", "\u8ba2\u5355")):
            return "\u5df2\u6536\u5230\u60a8\u7684\u7269\u6d41\u54a8\u8be2\u3002\u6211\u4f1a\u6839\u636e\u8ba2\u5355\u548c\u7269\u6d41\u5de5\u5177\u67e5\u8be2\u6700\u65b0\u72b6\u6001\uff0c\u8bf7\u7a0d\u5019\u3002"
        if any(keyword in message for keyword in ("\u9000\u8d27", "\u6362\u8d27", "\u9000\u6b3e", "\u552e\u540e")):
            return "\u6211\u4f1a\u5148\u81ea\u52a8\u5339\u914d\u60a8\u5f53\u524d\u8ba2\u5355\u5e76\u6838\u9a8c\u552e\u540e\u6761\u4ef6\uff0c\u8bf7\u7a0d\u5019\u3002"
        if any(keyword in message for keyword in ("\u653f\u7b56", "\u89c4\u5219", "\u591a\u4e45", "\u600e\u4e48")):
            return "\u6211\u4f1a\u7ed3\u5408\u77e5\u8bc6\u5e93\u653f\u7b56\u4e3a\u60a8\u6838\u5bf9\u7b54\u6848\uff0c\u5e76\u5c3d\u91cf\u7ed9\u51fa\u53ef\u8ffd\u6eaf\u7684\u8bf4\u660e\u3002"
        return "\u5df2\u6536\u5230\u60a8\u7684\u54a8\u8be2\u3002\u6211\u4f1a\u7ed3\u5408\u8ba2\u5355\u3001\u77e5\u8bc6\u5e93\u548c\u4f1a\u8bdd\u4e0a\u4e0b\u6587\u7ee7\u7eed\u5904\u7406\u3002"

from customer_service.orchestration.runtime import build_default_tool_registry
from customer_service.orchestration.tool_loop import ToolCallRequest, ToolLoopResponse, run_tool_loop
from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.tools.executor import ToolExecutor


class FakeToolGateway:
    def __init__(self) -> None:
        self.calls = 0

    def answer_with_tools(self, message, context, tool_results):
        self.calls += 1
        if not tool_results:
            return ToolLoopResponse(None, (ToolCallRequest("c1", "knowledge.search", {"query": message}),))
        return ToolLoopResponse("已根据知识库完成回答")


def test_tool_loop_executes_then_returns_final_answer() -> None:
    registry = build_default_tool_registry()
    content, results = run_tool_loop(FakeToolGateway(), ToolExecutor(registry), "退货政策", object(), ToolZoneSnapshot.from_registry(registry))
    assert content == "已根据知识库完成回答"
    assert results[0]["tool_name"] == "knowledge.search"

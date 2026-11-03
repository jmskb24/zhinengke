from scripts.chat_cli import render_result, send


def test_cli_sends_channel_and_preserves_conversation(monkeypatch) -> None:
    captured = {}
    class Response:
        def __enter__(self): return self
        def __exit__(self, *_): return None
        def read(self): return b'{"status":"succeeded"}'
    def fake_urlopen(request, timeout):
        captured["body"] = request.data; captured["timeout"] = timeout; return Response()
    monkeypatch.setattr("scripts.chat_cli.urllib.request.urlopen", fake_urlopen)
    assert send("http://agent", "c-1", "你好")["status"] == "succeeded"
    assert '"channel": "cli"' in captured["body"].decode("utf-8")
    assert '"conversation_id": "c-1"' in captured["body"].decode("utf-8")


def test_terminal_renderer_includes_agent_metadata(capsys) -> None:
    render_result({"trace_id": "trace-1", "outbound_message": {"content": "物流已发出", "citations": ["knowledge:shipping"]}, "metadata": {"route": {"target_agent": "commerce", "intent": "commerce"}, "tool_results": [{"tool_name": "order.lookup", "status": "succeeded"}]}})
    output = capsys.readouterr().out
    assert "route=commerce" in output
    assert "tool=order.lookup" in output
    assert "knowledge:shipping" in output

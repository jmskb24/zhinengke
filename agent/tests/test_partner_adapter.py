from pathlib import Path

from customer_service.orchestration.partner_adapter import PartnerAgentAdapter


def test_partner_adapter_is_off_by_default() -> None:
    adapter = PartnerAgentAdapter(Path("llm_customer_service"), "off")
    assert not adapter.enabled
    assert not adapter.should_handle("general")


def test_hybrid_mode_only_handles_general_and_faq() -> None:
    adapter = PartnerAgentAdapter(Path("llm_customer_service"), "hybrid")
    assert adapter.should_handle("general")
    assert adapter.should_handle("faq")
    assert not adapter.should_handle("commerce")
    assert adapter.status()["available"] is True


def test_partner_mode_handles_all_routes() -> None:
    adapter = PartnerAgentAdapter(Path("llm_customer_service"), "partner")
    assert adapter.should_handle("commerce")
    assert adapter.should_handle("after_sales")

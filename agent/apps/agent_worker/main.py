from __future__ import annotations

import json
import os

from customer_service.integrations.messaging import RabbitConsumer
from apps.agent_api.main import get_runtime
from customer_service.domain.events import InboundEvent


def handle(payload: dict[str, object]) -> None:
    event = InboundEvent.model_validate(payload["event"] if "event" in payload else payload)
    result = get_runtime().handle_event(event)
    print(json.dumps({"run_id": result.run_id, "trace_id": result.trace_id, "status": result.status}, ensure_ascii=False), flush=True)


if __name__ == "__main__":
    RabbitConsumer(os.environ["RABBITMQ_URL"], os.getenv("RABBITMQ_QUEUE", "agent.runs"), int(os.getenv("RABBITMQ_MAX_RETRIES", "3"))).consume(handle)

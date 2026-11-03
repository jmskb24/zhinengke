from __future__ import annotations

import json
from dataclasses import asdict, dataclass
from datetime import datetime, timezone
from typing import Any
from uuid import uuid4


@dataclass(frozen=True)
class EventEnvelope:
    event_type: str
    payload: dict[str, Any]
    trace_id: str
    attempt: int = 0
    event_id: str = ""

    def as_dict(self) -> dict[str, Any]:
        value = asdict(self)
        value["event_id"] = value["event_id"] or uuid4().hex
        value["occurred_at"] = datetime.now(timezone.utc).isoformat()
        return value


class RabbitPublisher:
    def __init__(self, url: str, exchange: str = "agent.events") -> None:
        try:
            import pika
        except ImportError as exc:
            raise RuntimeError("install pika to use RabbitPublisher") from exc
        self._pika, self._url, self.exchange = pika, url, exchange

    def publish(self, envelope: EventEnvelope, routing_key: str) -> None:
        connection = self._pika.BlockingConnection(self._pika.URLParameters(self._url))
        try:
            channel = connection.channel()
            channel.exchange_declare(self.exchange, exchange_type="topic", durable=True)
            channel.basic_publish(self.exchange, routing_key, json.dumps(envelope.as_dict(), ensure_ascii=False), self._pika.BasicProperties(delivery_mode=2, content_type="application/json"))
        finally:
            connection.close()


class RabbitConsumer:
    """Durable consumer with bounded retry and dead-letter routing."""
    def __init__(self, url: str, queue: str = "agent.runs", max_retries: int = 3) -> None:
        try:
            import pika
        except ImportError as exc:
            raise RuntimeError("install pika to use RabbitConsumer") from exc
        self._pika, self._url, self.queue, self.max_retries = pika, url, queue, max_retries

    def consume(self, handler: Any) -> None:
        connection = self._pika.BlockingConnection(self._pika.URLParameters(self._url))
        channel = connection.channel()
        dlx = f"{self.queue}.dlx"
        channel.exchange_declare(dlx, exchange_type="direct", durable=True)
        channel.queue_declare(self.queue, durable=True)
        channel.queue_declare(f"{self.queue}.retry", durable=True, arguments={"x-message-ttl": 5000, "x-dead-letter-exchange": "", "x-dead-letter-routing-key": self.queue})
        channel.queue_declare(f"{self.queue}.dead", durable=True)
        channel.queue_bind(f"{self.queue}.dead", dlx, self.queue)
        def callback(ch: Any, method: Any, properties: Any, body: bytes) -> None:
            payload = json.loads(body)
            try:
                handler(payload)
                ch.basic_ack(method.delivery_tag)
            except Exception:
                attempt = int(payload.get("attempt", 0)) + 1
                if attempt > self.max_retries:
                    payload["attempt"] = attempt
                    ch.basic_publish(dlx, self.queue, json.dumps(payload))
                else:
                    payload["attempt"] = attempt
                    ch.basic_publish("", f"{self.queue}.retry", json.dumps(payload))
                ch.basic_ack(method.delivery_tag)
        channel.basic_qos(prefetch_count=1)
        channel.basic_consume(self.queue, callback)
        channel.start_consuming()

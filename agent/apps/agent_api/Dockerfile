FROM python:3.13-slim

WORKDIR /app

COPY pyproject.toml ./
COPY src ./src
RUN pip install --no-cache-dir .[production]

COPY apps/agent_api ./apps/agent_api
COPY scripts/ingest_knowledge.py ./scripts/ingest_knowledge.py
COPY knowledge_base/after_sales.md knowledge_base/product_parameters.md knowledge_base/refund.md knowledge_base/shipping.md ./knowledge_base/

EXPOSE 8000
CMD ["uvicorn", "apps.agent_api.main:app", "--host", "0.0.0.0", "--port", "8000"]

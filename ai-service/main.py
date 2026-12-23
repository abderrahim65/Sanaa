from time import perf_counter

from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field, field_validator

from nvidia_client import NvidiaClient, NvidiaConfig
from scripts.publish_index import rollback as rollback_index
from search import CatalogueSearch, embeddings_package_available


app = FastAPI(title="SANAA AI Search", version="1.2.0")
search_index = CatalogueSearch()


class ChatMessage(BaseModel):
    role: str = Field(pattern="^(system|user|assistant)$")
    content: str = Field(min_length=1, max_length=8000)


class ChatRequest(BaseModel):
    messages: list[ChatMessage] = Field(min_length=1, max_length=32)
    model: str | None = Field(default=None, max_length=200)
    temperature: float = Field(default=0.2, ge=0.0, le=2.0)
    max_tokens: int = Field(default=512, ge=1, le=4096)


class SearchRequest(BaseModel):
    text: str = Field(min_length=1, max_length=1000)
    admissible_ids: list[str] = Field(default_factory=list, max_length=1000)
    max_results: int = Field(default=5, ge=1, le=50)

    @field_validator("text")
    @classmethod
    def text_must_not_be_blank(cls, value: str) -> str:
        normalized = value.strip()
        if not normalized:
            raise ValueError("Search text must not be blank.")
        return normalized


@app.get("/health")
def health():
    return {
        "status": "healthy",
        "mode": search_index.mode,
        "model_version": search_index.model_version,
        "index_version": search_index.index_version,
        "documents": search_index.document_count,
    }


@app.get("/admin/status")
def admin_status():
    embeddings_ready = embeddings_package_available()
    nvidia_status = NvidiaConfig.from_env().public_status()
    return {
        "available": True,
        "mode": search_index.mode,
        "model_version": search_index.model_version,
        "index_version": search_index.index_version,
        "catalogue_fingerprint": search_index.catalogue_fingerprint,
        "documents": search_index.document_count,
        "published_at": search_index.published_at,
        "previous_version": search_index.previous_version,
        "can_rollback": search_index.can_rollback,
        "backends": {
            "tfidf": {"available": True, "documents": search_index.document_count},
            "embeddings": {
                "available": embeddings_ready or nvidia_status["configured"],
                "reason": None if (embeddings_ready or nvidia_status["configured"]) else "Neither sentence-transformers nor NVIDIA_API_KEY is configured.",
            },
            "nvidia": nvidia_status,
        },
    }


@app.post("/ai/chat")
def ai_chat(request: ChatRequest):
    client = NvidiaClient()
    if not client.config.is_configured:
        raise HTTPException(status_code=503, detail="NVIDIA_API_KEY is not configured.")
    try:
        return client.chat(
            messages=[m.model_dump() for m in request.messages],
            model=request.model,
            temperature=request.temperature,
            max_tokens=request.max_tokens,
        )
    except RuntimeError as exc:
        raise HTTPException(status_code=502, detail=str(exc)) from exc


@app.post("/admin/rollback")
def admin_rollback():
    try:
        manifest = rollback_index()
        search_index.reload()
    except RuntimeError as exc:
        raise HTTPException(status_code=409, detail=str(exc)) from exc
    return {
        "status": "rolled_back",
        "active_version": search_index.index_version,
        "mode": search_index.mode,
        "model_version": search_index.model_version,
        "manifest": manifest,
    }


@app.post("/search")
def search(request: SearchRequest):
    started_at = perf_counter()
    results = search_index.search(
        text=request.text,
        admissible_ids=request.admissible_ids,
        max_results=request.max_results,
    )
    return {
        "results": [result.__dict__ for result in results],
        "model_version": search_index.model_version,
        "index_version": search_index.index_version,
        "duration_ms": round((perf_counter() - started_at) * 1000),
        "mode": search_index.mode,
    }

from fastapi import FastAPI
from pydantic import BaseModel

app = FastAPI(title="SANAA AI Search", version="1.0.0")


class SearchRequest(BaseModel):
    text: str
    admissible_ids: list[str] = []
    max_results: int = 5


@app.get("/health")
def health():
    return {"status": "healthy", "mode": "skeleton"}


@app.post("/search")
def search(request: SearchRequest):
    # TODO: add TF-IDF and embedding backends and an atomic published-index loader.
    return {
        "results": [],
        "model_version": "not-published",
        "index_version": "not-published",
        "duration_ms": 0,
    }

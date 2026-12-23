# SANAA AI service

Private FastAPI service for semantic catalogue search.

The first retrieval backend is a deterministic scikit-learn TF-IDF baseline built from the
shared `../data/catalogue.json` file. It returns only IDs from `admissible_ids`, along with
rank, cosine score, model version, content-derived index version, and elapsed time. The
embedding backend and published-index rollback are later milestones; they are not currently
available.

```bash
python3 -m venv .venv
. .venv/bin/activate
pip install -r requirements.txt
uvicorn main:app --host 127.0.0.1 --port 8000
```

The service is not a public endpoint. ASP.NET Core applies admissible IDs and authorization
before forwarding or ranking public catalogue results.

Run the baseline tests from this directory with `python -m unittest discover -s tests`.

The provisional, manually labeled retrieval set is in `evaluation/queries.json`. It is an
initial comparison aid, not a statistically representative benchmark; review relevance labels
with the product team before using its scores as release criteria. Run the offline evaluation
with `python evaluate.py --k 5` to report Recall@k, MRR@k, and nDCG@k for the current model
and catalogue index versions.

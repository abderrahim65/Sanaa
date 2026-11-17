# SANAA AI service

Private FastAPI service for semantic catalogue search.

```bash
python3 -m venv .venv
. .venv/bin/activate
pip install -r requirements.txt
uvicorn main:app --host 127.0.0.1 --port 8000
```

The service is not a public endpoint. ASP.NET Core applies admissible IDs and authorization
before forwarding or ranking public catalogue results.

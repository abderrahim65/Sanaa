# SANAA

SANAA is a local, zero-license prototype for preparing and tracking bespoke artisanal furniture requests.

## Applications

- `frontend/`: Angular standalone frontend and interactive GLB product viewer.
- `SANAA.Api/`: ASP.NET Core 10 API, Identity, domain rules, EF Core, and PostgreSQL access.
- `ai-service/`: private FastAPI semantic-search service.
- `3d/`: Blender sources, renders, and exported GLB assets.
- `docs/`: UML, API documentation, evaluation reports, and acceptance records.
- `scripts/`: reproducible setup and launch scripts.
- `tests/`: cross-component acceptance checks.

## MVP scope

- visitor catalogue, semantic search fallback, and public product sheets;
- client requests, text messages, quote versions, and order tracking;
- artisan quote and manufacturing workflows;
- three local, interactive GLB references;
- TF-IDF baseline and multilingual embedding candidate;
- local MLflow, versioned indexes, and rollback support;
- no payment, marketplace, public GLB upload, or real-time messaging.

## Local technology choices

- Angular standalone components with TypeScript
- ASP.NET Core `.NET 10` LTS
- PostgreSQL and EF Core/Npgsql
- FastAPI, Sentence Transformers, scikit-learn
- MLflow local
- Blender and `@google/model-viewer`
- xUnit, pytest, and Playwright

## First run

```bash
cd frontend
npm ci
npm start
```

```bash
dotnet run --project SANAA.Api
```

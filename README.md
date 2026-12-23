# SANAA

SANAA is a local, zero-license prototype for preparing and tracking bespoke artisanal furniture requests.

## Applications

- `frontend/`: Angular standalone frontend and interactive GLB product viewer.
- `SANAA.Api/`: ASP.NET Core 10 API, Identity, domain rules, EF Core, PostgreSQL, and SQLite access.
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
- PostgreSQL/EF Core for the shared development database, with SQLite for offline development
- FastAPI, Sentence Transformers, scikit-learn
- MLflow local
- Blender and `@google/model-viewer`
- xUnit, pytest, and Playwright

## First run

The `http` launch profile uses PostgreSQL at `localhost:5433`; it applies EF Core
migrations and seeds the shared catalogue on startup. To work offline without Docker
or PostgreSQL, use the `sqlite` profile instead. It creates `SANAA.Api/sanaa-offline.db`
and initializes its schema on startup.

```bash
# Offline development; PostgreSQL is not required.
dotnet run --project SANAA.Api --launch-profile sqlite

# Shared PostgreSQL development database.
docker compose up -d db
dotnet run --project SANAA.Api --launch-profile http
```

The local demo credentials are listed in [docs/CONTRACTS.md](docs/CONTRACTS.md).
Outside Development, provide the database connection through
`ConnectionStrings__Default` and select `Database__Provider=PostgreSQL`; demo
accounts are not created. To override the database file, set
`ConnectionStrings__Sqlite` while selecting `Database__Provider=SQLite`.
SQLite is initialized with `EnsureCreated`; PostgreSQL migrations are not applied
to the SQLite file. Recreate that local file after schema changes.

Start the private AI service separately when semantic search is needed:

```bash
cd ai-service
.venv/bin/uvicorn main:app --host 127.0.0.1 --port 8000
```

Then start the Angular app:

```bash
cd frontend
npm ci
npm start
```

Angular CLI requires Node.js 22.22.3 or newer on the 22.x line (or 24.15.0+).
For the end-to-end demo steps, known limitations, and validation commands, see
[docs/SOUTENANCE.md](docs/SOUTENANCE.md).

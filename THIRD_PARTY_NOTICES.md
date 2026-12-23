# Third-party notices

Direct dependencies and project assets with their versions, origins, and licenses.

| Component | Version / Policy | Role | License | Origin |
|---|---|---|---|---|
| Angular (`@angular/*`) | `^22.2.0` | Frontend framework | MIT | npm |
| `@google/model-viewer` | `^4.4.0` | Browser GLB viewer | Apache-2.0 | npm |
| `rxjs` | `~7.8.0` | Reactive streams | Apache-2.0 | npm |
| `tslib` | `^2.3.0` | TypeScript runtime helpers | 0BSD | npm |
| Vitest (`vitest`) | `^5.0.0` (dev) | Frontend unit testing | MIT | npm |
| ASP.NET Core | `.NET 10` LTS | API & Identity framework | MIT | NuGet |
| EF Core / Npgsql / SQLite | `.NET 10` | Database access | MIT / PostgreSQL License | NuGet |
| xUnit (`xunit`) | `2.9.3` (test) | Backend unit testing | Apache-2.0 | NuGet |
| FastAPI | `>=0.115` | Private AI HTTP service | MIT | PyPI |
| Pydantic | `>=2.10` | Request validation | MIT | PyPI |
| scikit-learn | `>=1.6` | TF-IDF baseline | BSD-3-Clause | PyPI |
| NumPy | `>=2.2` | Vector operations | BSD-3-Clause | PyPI |
| Sentence Transformers (optional) | `>=3.3` | Multilingual embeddings | Apache-2.0 | PyPI / Hugging Face |
| MLflow (optional) | `>=2.18` | Local experiment tracking | Apache-2.0 | PyPI |
| Blender | 4.x | 3D asset creation tool | GPL (tool; exported assets are project-owned) | blender.org |
| SANAA product posters and GLB models | v1.0 | Demo 3D assets | Project assets (`3d/blender/*.blend`) | `frontend/public/images`, `frontend/public/models` |

The frontend keeps all runtime assets local: zero CDN fonts, analytics, or remote image services are used. Optional packages (`gsap`, `lenis`, `@fontsource-variable/fraunces`, `@fontsource-variable/inter`) are **not currently installed** so offline `npm ci` works out of the box; the motion layer currently uses native Web APIs and system font fallbacks.

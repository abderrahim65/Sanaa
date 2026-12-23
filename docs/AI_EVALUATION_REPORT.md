# Rapport d'évaluation IA et fiche modèle (Model Card)

## 1. Périmètre et données

- **Catalogue** : `data/catalogue.json` — **60 références fictives** (20 tables, 20 étagères, 20 tabourets), identifiants UUIDv5 déterministes, empreinte SHA-256 `3363cce84e44`.
- **Jeu d'évaluation** : `ai-service/evaluation/queries.json` (version `1.0.0`, statut `synthetic-annotated-split`).
  - **100 requêtes en français** réparties en **60 `dev` / 20 `val` / 20 `test`**.
  - Les paires de paraphrases visant un même produit sont regroupées dans le même sous-ensemble afin de limiter les fuites de données.
  - **Limite explicite** : il s'agit d'étiquettes synthétiques rédigées par l'équipe pour le prototype pédagogique, pas de journaux clients réels.

## 2. Modèles et architecture

| Approche | Version | Statut | Notes |
|---|---|---|---|
| **Baseline TF-IDF** | `tfidf-1.0.0` | **Active et publiée** | `TfidfVectorizer` (lowercase, suppression des accents, n-grammes 1–2, `sublinear_tf=True`) + similarité cosinus. 100 % hors ligne, CPU uniquement. |
| **Candidate embeddings** | `sentence-transformers/paraphrase-multilingual-MiniLM-L12-v2` | **Prête, optionnelle** | Prise en charge dans `search.py` et `scripts/publish_index.py` ; activée automatiquement dès que `sentence-transformers` est installé. |

### Publication atomique et retour arrière

- Index publié courant : `20261223T112552Z-3363cce84e44` (`ai-service/data/published/active.json`).
- Chaque publication crée un dossier immuable `ai-service/data/published/index/<version>/` avec `manifest.json`.
- La bascule se fait par remplacement atomique (`os.replace`).
- Le retour arrière (**R11**) est disponible via `python scripts/publish_index.py --rollback` ou `POST /admin/rollback` (service privé `127.0.0.1:8000`).
- Journalisation MLflow locale activée automatiquement si `mlflow` est installé (`ai-service/mlruns/`).

## 3. Résultats mesurés (TF-IDF `tfidf-1.0.0`, CPU, 5 requêtes simultanées)

| Jeu | Requêtes | Recall@5 | MRR@5 | nDCG@5 | p50 (ms) | p95 (ms) | Objectif cahier |
|---|---:|---:|---:|---:|---:|---:|---|
| **`test` (gelé)** | 20 | **0,850** | **0,679** | **0,715** | **1,47** | **2,85** | Recall@5 ≥ 0,80 ✓, p95 < 2000 ms ✓ |
| `all` (complet) | 100 | 0,905 | 0,764 | 0,794 | 1,47 | 26,16 | Indicatif |

Conditions de mesure : exécution locale CPU dans `ai-service/.venv` via `evaluate.py --split test --benchmark` (1 requête de chauffe puis 5 workers).

## 4. Transparence et limites

- Le backend `.NET` renvoie désormais le mode réel (`tfidf` vs `semantic` vs `text`) afin de ne jamais présenter la baseline TF-IDF comme un modèle d'embeddings neuronaux.
- Le score affiché côté frontend est libellé **« Proximité »**, jamais « probabilité ».
- Les requêtes brutes ne sont pas stockées en base : seul leur condensat **SHA-256** est journalisé dans `SearchQueryLogs`.
- En cas d'arrêt ou de délai dépassé (> 3 s) du service IA, `.NET` bascule automatiquement vers une recherche SQL textuelle de secours avec un bandeau discret.
- L'arabe et la darija n'ont pas été évalués sur cette baseline ; cela nécessite l'installation de la candidate multilingue et un jeu annoté dédié.

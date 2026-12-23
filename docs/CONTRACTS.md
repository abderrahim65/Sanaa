# SANAA — Contrats techniques (source de vérité)

Ce document est **normatif**. Le backend, le frontend et le service IA doivent s'y conformer.
Toute divergence doit être corrigée dans le code, pas dans ce document, sauf décision explicite.

## 1. Topologie locale

| Composant | URL de développement | Notes |
|---|---|---|
| Angular | `http://localhost:4200` | proxy `/api` → API .NET |
| API .NET | `http://localhost:5080` | HTTPS `https://localhost:7080` |
| Service IA | `http://127.0.0.1:8000` | jamais exposé publiquement |
| PostgreSQL | `localhost:5433` | base `sanaa`, user `sanaa`, mot de passe `sanaa_dev`, profil `http` |
| SQLite hors ligne | fichier `SANAA.Api/sanaa-offline.db` | profil `sqlite`, aucune dépendance Docker |
| MLflow | `http://127.0.0.1:5001` | développeurs uniquement |

Le frontend appelle **toujours** `/api/...` en relatif. En production, l'API .NET sert le build
Angular depuis `wwwroot`, ce qui garantit la même origine (cookies + anti-CSRF).
Le profil `http` utilise PostgreSQL et ses migrations EF Core. Le profil `sqlite` initialise
une base locale via `EnsureCreated`; les migrations PostgreSQL ne s'appliquent pas à ce fichier.
Après une modification du schéma, recréer le fichier SQLite de développement.

## 2. Rôles et comptes de démonstration

Rôles : `Client`, `Artisan`, `Admin`. Un visiteur non authentifié a le rôle implicite `Visitor`.

Comptes seedés (uniquement en environnement de démonstration) :

| Email | Mot de passe | Rôle |
|---|---|---|
| `client@sanaa.local` | `Client!123` | Client |
| `artisan@sanaa.local` | `Artisan!123` | Artisan |
| `admin@sanaa.local` | `Admin!123` | Admin |

L'inscription publique crée **toujours** un `Client`.

## 3. Authentification et sécurité

- ASP.NET Core Identity, cookie d'authentification HttpOnly.
- `Cookie.SameSite = Lax`, `Cookie.SecurePolicy = SameAsRequest` en développement, `Always` en production.
- Anti-CSRF : cookie HttpOnly `SANAA.Antiforgery` et cookie de requête lisible
  `XSRF-TOKEN`, envoyé dans l'en-tête `X-XSRF-TOKEN`.
  `GET /api/auth/csrf` force l'émission des cookies.
- Angular utilise `withCredentials: true` et `withXsrfConfiguration({ cookieName: 'XSRF-TOKEN', headerName: 'X-XSRF-TOKEN' })`.
- Toutes les entrées sont validées côté serveur. Les messages sont rendus en texte pur.
- Rate limiting sur `/api/auth/login` (5/min/IP) et `/api/search` (30/min/IP).

## 4. Modèle de données

Identifiants exposés : `Guid` (non séquentiels). Clés internes également `Guid`.

### User (`IdentityUser<Guid>` étendu)
`DisplayName`, `IsActive`, `CreatedAt`, `Role` via Identity.

### Product
`Id`, `Name`, `Slug`, `Description`, `ShortDescription`, `Category`, `WidthCm`, `DepthCm`,
`HeightCm`, `Material`, `Finish`, `IsPublished`, `IsArchived`, `ModelUrl?`, `PosterUrl?`,
`SearchText`, `CreatedAt`, `UpdatedAt`.

`Category` (enum sérialisé en **chaîne**) : `Table`, `Shelf`, `Stool`.
`Finish` : texte libre, valeur `"A conseiller"` autorisée.

### ProductAsset
`Id`, `ProductId`, `Type` (`Model` | `Poster` | `Photo`), `Path`, `Author`, `License`, `SizeBytes`.

### CustomRequest
`Id`, `Reference` (ex. `DEM-2026-0001`), `ClientId`, `ProductId?`, `Category`, `WidthCm`,
`DepthCm`, `HeightCm`, `Material`, `Finish`, `Quantity`, `Description`, `DesiredDate?`,
`Status`, `CreatedAt`, `UpdatedAt`.
`Status` : `Submitted`, `Quoted`, `Accepted`, `Cancelled`.

### Message
`Id`, `RequestId`, `AuthorId`, `Body`, `CreatedAt`.

### Quote
`Id`, `RequestId`, `Number` (ex. `DEV-2026-0001`), `Version` (int, ≥1), `Status`, `TotalAmount`
(decimal 12,2), `Currency` = `MAD`, `LeadTimeDays`, `ValidUntil` (date), `CreatedAt`, `SentAt?`,
`AcceptedAt?`, `CreatedByUserId`.
`Status` : `Sent`, `Accepted`, `Expired`, `Superseded`, `Rejected`.
Contraintes : unique `(RequestId, Version)` ; une seule version `Accepted` par demande.

### QuoteLine
`Id`, `QuoteId`, `Designation`, `Quantity`, `UnitPrice`, `LineTotal` (calculé serveur).

### Order
`Id`, `Reference` (ex. `CMD-2026-0001`), `RequestId` **unique**, `QuoteId`, `Status`,
`TargetDate?`, `CreatedAt`.
`Status` : `Confirmed`, `InPreparation`, `InFabrication`, `Ready`, `Delivered`, `Cancelled`.

### OrderStatusHistory
`Id`, `OrderId`, `FromStatus`, `ToStatus`, `AuthorId`, `ChangedAt`, `Note?`.

### SearchQueryLog
`Id` (= `searchId` renvoyé au client), `TextHash` (SHA-256, **jamais le texte brut**),
`ResultCount`, `DurationMs`, `ModelVersion`, `IndexVersion`, `Mode`, `Succeeded`,
`CreatedAt`.

### SearchFeedback
`Id`, `SearchQueryLogId`, `ProductId?`, `IsUseful`, `ModelVersion`, `IndexVersion`, `CreatedAt`.

### Catalogue partagé
`data/catalogue.json` est la source unique des 60 références de démonstration.
- Backend : seed au démarrage si la table `Products` est vide.
- Service IA : source d'indexation.
- Les IDs sont des UUID déterministes (`uuid5`), identiques dans les deux composants.
- Trois références portent `modelUrl` / `posterUrl` : `demo-table-01`, `demo-etagere-01`, `demo-tabouret-01`.

## 5. API publique .NET

Format d'erreur uniforme :

```json
{ "error": { "code": "quote_expired", "message": "Ce devis a expiré.", "details": { } } }
```

Codes HTTP : 400 validation, 401 non authentifié, 403 interdit, 404 introuvable,
409 conflit métier, 429 limite de débit, 502 service IA indisponible (jamais exposé au client
pour la recherche : repli transparent).

### 5.1 Auth

```
POST   /api/auth/register   { email, password, displayName }        -> 200 AuthUser
POST   /api/auth/login      { email, password, rememberMe }         -> 200 AuthUser | 401
POST   /api/auth/logout                                             -> 204
GET    /api/auth/me                                                 -> 200 AuthUser | 401
GET    /api/auth/csrf                                               -> 204 + cookie XSRF-TOKEN
```

`AuthUser` : `{ id, email, displayName, roles: string[] }`.

### 5.2 Catalogue

```
GET    /api/products?category=&material=&maxWidthCm=&maxDepthCm=&maxHeightCm=&q=&page=1&pageSize=12
GET    /api/products/{id}
POST   /api/products                 (Artisan|Admin)
PUT    /api/products/{id}            (Artisan|Admin)
PATCH  /api/products/{id}/publish    { isPublished } (Artisan|Admin)
PATCH  /api/products/{id}/archive    (Artisan|Admin)
```

`ProductSummary` :
```json
{ "id":"guid", "name":"...", "slug":"...", "category":"Table",
  "shortDescription":"...", "widthCm":60, "depthCm":40, "heightCm":45,
  "material":"Chêne", "finish":"Huile naturelle", "posterUrl":"/images/x.webp",
  "has3D":true, "isPublished":true }
```

`ProductDetail` = `ProductSummary` + `description`, `modelUrl`, `modelDisclaimer`
(`"Aperçu indicatif. Les dimensions du devis font référence."`), `assets`, `createdAt`.

`GET /api/products` réponse : `{ items: ProductSummary[], total, page, pageSize }`.

### 5.3 Recherche

```
POST /api/search
{ "text":"...", "category":null, "material":null, "maxWidthCm":null,
  "maxDepthCm":null, "maxHeightCm":null, "limit":12 }
```

Réponse :
```json
{ "searchId":"guid", "mode":"semantic|text", "degraded":false,
  "message":null,
  "modelVersion":"...", "indexVersion":"...", "durationMs":123,
  "results":[ { "product": ProductSummary, "score":0.82, "rank":1 } ] }
```

Règles :
1. Filtres déterministes appliqués **côté .NET** (catégorie, matière, dimensions, publié, non archivé).
2. Si `text` est vide → résultats filtrés triés par nom, `mode:"text"`.
3. Sinon .NET envoie au service IA les IDs admissibles et le texte.
4. Timeout .NET → IA : **3 secondes**. En cas d'échec/timeout, repli SQL sur nom,
   description, matière et finition (`ILIKE` PostgreSQL, `LIKE` SQLite), puis
   `degraded:true`, `mode:"text"`, `message` discret.
5. Le score n'est jamais présenté comme une probabilité.
6. Le texte brut n'est pas journalisé : seul le hash est conservé.

### 5.4 Demandes

```
POST   /api/requests                 (Client)
GET    /api/requests?status=&page=1&pageSize=20
GET    /api/requests/{id}
POST   /api/requests/{id}/messages   { body }
```

`POST /api/requests` body :
```json
{ "category":"Table", "widthCm":60, "depthCm":40, "heightCm":45,
  "material":"Chêne", "finish":"Huile naturelle", "quantity":1,
  "description":"...", "productId":null, "desiredDate":"2026-12-20" }
```

`RequestSummary` :
```json
{ "id":"guid", "reference":"DEM-2026-0001", "category":"Table",
  "status":"Submitted", "createdAt":"...", "updatedAt":"...",
  "productName":null, "clientName":"...", "quoteCount":0, "orderStatus":null }
```

`RequestDetail` = `RequestSummary` + `widthCm, depthCm, heightCm, material, finish, quantity,
description, desiredDate, product (ProductSummary|null), client { id, displayName, email },
messages: MessageDto[], quotes: QuoteDto[], order: OrderDto|null`.

`MessageDto` : `{ id, body, authorName, authorRole, createdAt }`.

Visibilité : un client ne voit que ses demandes ; Artisan/Admin voient tout.

### 5.5 Devis

```
POST   /api/requests/{id}/quotes      (Artisan|Admin)
POST   /api/quotes/{id}/accept        (Client propriétaire)
```

Body création :
```json
{ "validUntil":"2026-12-31", "leadTimeDays":14,
  "lines":[ { "designation":"Plateau chêne massif", "quantity":1, "unitPrice":1200.00 } ] }
```

`QuoteDto` :
```json
{ "id":"guid", "number":"DEV-2026-0001", "version":1, "status":"Sent",
  "totalAmount":1500.00, "currency":"MAD", "leadTimeDays":14,
  "validUntil":"2026-12-31", "createdAt":"...", "sentAt":"...", "acceptedAt":null,
  "lines":[ { "id":"guid", "designation":"...", "quantity":1,
              "unitPrice":1200.00, "lineTotal":1200.00 } ] }
```

Règles :
- Version auto-incrémentée par demande.
- La création d'un devis passe la demande à `Quoted` et marque `Superseded` les devis `Sent`
  antérieurs.
- Une seule version d'une demande peut être acceptée.
- `TotalAmount` = somme des `LineTotal`, recalculée serveur en `decimal`.
- Accepter : seul un devis `Sent`, non expiré (`ValidUntil >= aujourd'hui`), de la dernière
  version, peut être accepté.
- L'acceptation passe le devis à `Accepted`, la demande à `Accepted`, crée la commande
  (`Confirmed`) + première entrée d'historique, **dans une seule transaction**.
- **Idempotence** : si la demande possède déjà une commande, un nouvel appel renvoie 200 avec
  le devis accepté et la commande existante (aucune seconde commande).
- Devis expiré/remplacé → 409 `quote_not_acceptable`.

### 5.6 Commandes

```
GET    /api/orders?page=1&pageSize=20
GET    /api/orders/{id}
PATCH  /api/orders/{id}/status       (Artisan|Admin)  { status, note? }
```

Les demandes et commandes ne sont visibles par un client que si elles lui appartiennent.
La création/version d'un devis et son acceptation sont sérialisées par demande; l'acceptation
et la création de la commande avec son historique initial sont atomiques. Une répétition
d'acceptation renvoie la commande existante sans en créer une autre.

`OrderDto` :
```json
{ "id":"guid", "reference":"CMD-2026-0001", "status":"Confirmed",
  "targetDate":"...", "createdAt":"...", "requestId":"guid",
  "quoteNumber":"DEV-2026-0001", "totalAmount":1500.00,
  "history":[ { "fromStatus":null, "toStatus":"Confirmed",
                "authorName":"...", "changedAt":"...", "note":null } ],
  "allowedNextStatuses":["InPreparation","Cancelled"] }
```

Transitions autorisées :
`Confirmed → InPreparation → InFabrication → Ready → Delivered`.
`Cancelled` est accessible depuis tout état actif (non `Delivered`, non `Cancelled`).
Aucune transition depuis `Delivered` ou `Cancelled`. Toute transition interdite → 409.

### 5.7 Feedback et administration

```
POST   /api/search-feedback   { searchId, productId?, isUseful }   (Client)
GET    /api/admin/ai-status                                        (Admin|Artisan)
GET    /api/admin/users                                            (Admin)
PATCH  /api/admin/users/{id}/status  { isActive }                  (Admin)
```

`GET /api/admin/ai-status` :
```json
{ "available":true, "mode":"semantic", "modelVersion":"...", "indexVersion":"...",
  "catalogueFingerprint":"...", "documents":60, "publishedAt":"...",
  "recentSearches":42, "failureRate":0.0, "p50Ms":85, "p95Ms":190,
  "feedbackUsefulRate":0.75 }
```
Si le service IA est arrêté : `available:false`, `mode:"text"`, métriques locales conservées,
HTTP 200 (le frontend affiche l'état dégradé).

## 6. Contrat interne .NET → service IA

```
POST http://127.0.0.1:8000/search
{ "text":"...", "admissible_ids":["guid"], "max_results":12 }
```

Réponse :
```json
{ "results":[ { "id":"guid", "score":0.82, "rank":1 } ],
  "model_version":"tfidf-1.0.0|paraphrase-multilingual-MiniLM-L12-v2@<rev>",
  "index_version":"20261126T101500Z-ab12cd",
  "duration_ms":42, "mode":"tfidf|embeddings" }
```

```
GET  /health        -> { status, mode, model_version, index_version, documents }
GET  /admin/status  -> { available, mode, model_version, index_version,
                         catalogue_fingerprint, documents, published_at,
                         backends: { tfidf:{available,documents}, embeddings:{available,reason} } }
```

Le service ne renvoie que des IDs **admissibles**. .NET applique les contrôles finaux
(publication, archivage, autorisation) et charge les données.

## 7. Contrat frontend

Routes Angular :

| Route | Accès | Écran |
|---|---|---|
| `/` | public | accueil |
| `/catalogue` | public | liste + filtres + recherche sémantique |
| `/produits/:id` | public | fiche + visionneuse 3D |
| `/connexion` | public | login |
| `/inscription` | public | register |
| `/demandes/nouvelle` | Client | formulaire de demande |
| `/espace` | Client | mes demandes |
| `/demandes/:id` | Client/Artisan/Admin | dossier, messages, devis, acceptation |
| `/commandes/:id` | Client/Artisan/Admin | suivi de fabrication |
| `/atelier` | Artisan/Admin | demandes reçues, création de devis, états |
| `/admin` | Admin | état IA, comptes |

Le frontend ne calcule **jamais** un prix contractuel : il affiche les montants serveur.
Il affiche systématiquement « Aperçu indicatif » près de la 3D et les dimensions en texte.

## 8. Conventions de code

- Backend : C# nullable activé, `decimal` pour l'argent, DTOs explicites (pas d'entités exposées),
  services métier testables, `AsNoTracking` en lecture.
- Frontend : composants standalone, signals, `inject()`, services `providedIn: 'root'`,
  aucun `any` non justifié, formulaires réactifs typés.
- IA : Python typé, aucun secret, modèle et index versionnés, publication atomique.
- Aucune dépendance payante. Toute dépendance directe documentée dans `THIRD_PARTY_NOTICES.md`.

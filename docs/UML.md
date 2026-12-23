# SANAA — Diagrammes UML

Tous les diagrammes sont en Mermaid (rendu natif sur GitHub/GitLab, aucun outil payant).

## 1. Cas d'utilisation

```mermaid
flowchart LR
    V((Visiteur))
    C((Client))
    A((Artisan))
    AD((Administrateur))

    subgraph SANAA
      UC1[Consulter le catalogue]
      UC2[Rechercher une référence]
      UC3[Consulter une fiche produit]
      UC4[Explorer un modèle 3D]
      UC5[S'inscrire / se connecter]
      UC6[Déposer une demande structurée]
      UC7[Échanger par dossier]
      UC8[Consulter ses devis]
      UC9[Accepter un devis]
      UC10[Suivre la fabrication]
      UC11[Gérer le catalogue]
      UC12[Établir un devis versionné]
      UC13[Faire évoluer une commande]
      UC14[Piloter l'IA]
      UC15[Gérer les comptes]
      UC16[Donner un avis sur la recherche]
    end

    V --> UC1
    V --> UC2
    V --> UC3
    V --> UC4
    V --> UC5
    C --> UC6
    C --> UC7
    C --> UC8
    C --> UC9
    C --> UC10
    C --> UC16
    A --> UC11
    A --> UC12
    A --> UC13
    A --> UC14
    AD --> UC15
    AD --> UC14

    UC6 -.->|inclut| UC3
    UC9 -.->|inclut| UC8
    UC9 -.->|déclenche| UC10
    UC2 -.->|utilise| UC14
```

## 2. Diagramme de classes (domaine)

```mermaid
classDiagram
    class AppUser {
      +Guid Id
      +string Email
      +string DisplayName
      +bool IsActive
      +DateTime CreatedAt
    }

    class Product {
      +Guid Id
      +string Name
      +string Slug
      +string Description
      +string ShortDescription
      +ProductCategory Category
      +int WidthCm
      +int DepthCm
      +int HeightCm
      +string Material
      +string Finish
      +bool IsPublished
      +bool IsArchived
      +string? ModelUrl
      +string? PosterUrl
      +string SearchText
      +DateTime CreatedAt
      +DateTime UpdatedAt
    }

    class ProductAsset {
      +Guid Id
      +Guid ProductId
      +AssetType Type
      +string Path
      +string Author
      +string License
      +long SizeBytes
    }

    class CustomRequest {
      +Guid Id
      +string Reference
      +Guid ClientId
      +Guid? ProductId
      +ProductCategory Category
      +int WidthCm
      +int DepthCm
      +int HeightCm
      +string Material
      +string Finish
      +int Quantity
      +string Description
      +DateOnly? DesiredDate
      +RequestStatus Status
      +DateTime CreatedAt
      +DateTime UpdatedAt
    }

    class Message {
      +Guid Id
      +Guid RequestId
      +Guid AuthorId
      +string Body
      +DateTime CreatedAt
    }

    class Quote {
      +Guid Id
      +Guid RequestId
      +string Number
      +int Version
      +QuoteStatus Status
      +decimal TotalAmount
      +string Currency
      +int LeadTimeDays
      +DateOnly ValidUntil
      +DateTime CreatedAt
      +DateTime? SentAt
      +DateTime? AcceptedAt
      +Guid CreatedByUserId
    }

    class QuoteLine {
      +Guid Id
      +Guid QuoteId
      +string Designation
      +int Quantity
      +decimal UnitPrice
      +decimal LineTotal
    }

    class Order {
      +Guid Id
      +string Reference
      +Guid RequestId
      +Guid QuoteId
      +OrderStatus Status
      +DateOnly? TargetDate
      +DateTime CreatedAt
    }

    class OrderStatusHistory {
      +Guid Id
      +Guid OrderId
      +OrderStatus? FromStatus
      +OrderStatus ToStatus
      +Guid AuthorId
      +DateTime ChangedAt
      +string? Note
    }

    class SearchQueryLog {
      +Guid Id
      +string TextHash
      +int ResultCount
      +int DurationMs
      +string ModelVersion
      +string IndexVersion
      +string Mode
      +bool Succeeded
      +DateTime CreatedAt
    }

    class SearchFeedback {
      +Guid Id
      +Guid SearchQueryLogId
      +Guid? ProductId
      +bool IsUseful
      +string ModelVersion
      +string IndexVersion
      +DateTime CreatedAt
    }

    AppUser "1" --> "*" CustomRequest : dépose
    AppUser "1" --> "*" Message : écrit
    Product "0..1" --> "*" CustomRequest : inspire
    Product "1" --> "*" ProductAsset : possède
    CustomRequest "1" --> "*" Message : contient
    CustomRequest "1" --> "*" Quote : reçoit
    Quote "1" --> "*" QuoteLine : détaille
    CustomRequest "1" --> "0..1" Order : produit
    Quote "1" --> "0..1" Order : acceptée par
    Order "1" --> "*" OrderStatusHistory : historise
    SearchQueryLog "1" --> "*" SearchFeedback : reçoit
    Product "0..1" --> "*" SearchFeedback : concerne
```

### Énumérations

```mermaid
classDiagram
    class ProductCategory {
      <<enumeration>>
      Table
      Shelf
      Stool
    }
    class RequestStatus {
      <<enumeration>>
      Submitted
      Quoted
      Accepted
      Cancelled
    }
    class QuoteStatus {
      <<enumeration>>
      Sent
      Accepted
      Expired
      Superseded
      Rejected
    }
    class OrderStatus {
      <<enumeration>>
      Confirmed
      InPreparation
      InFabrication
      Ready
      Delivered
      Cancelled
    }
```

## 3. Diagramme d'états — devis

```mermaid
stateDiagram-v2
    [*] --> Sent : création (version n)
    Sent --> Superseded : nouvelle version envoyée
    Sent --> Accepted : acceptation client (dernière version, non expirée)
    Sent --> Expired : date de validité dépassée
    Accepted --> [*]
    Superseded --> [*]
    Expired --> [*]
    Rejected --> [*]
    note right of Accepted
      Une seule version acceptée par demande.
      L'acceptation crée la commande
      dans la même transaction.
    end note
```

## 4. Diagramme d'états — commande

```mermaid
stateDiagram-v2
    [*] --> Confirmed : acceptation du devis
    Confirmed --> InPreparation
    InPreparation --> InFabrication
    InFabrication --> Ready
    Ready --> Delivered
    Confirmed --> Cancelled
    InPreparation --> Cancelled
    InFabrication --> Cancelled
    Ready --> Cancelled
    Delivered --> [*]
    Cancelled --> [*]
    note right of Delivered
      Aucune transition sortante.
    end note
```

## 5. Séquence — recherche sémantique avec repli

```mermaid
sequenceDiagram
    autonumber
    actor U as Visiteur
    participant F as Angular
    participant API as API .NET
    participant DB as PostgreSQL
    participant AI as Service IA
    participant IDX as Index publié

    U->>F: saisit « meuble peu encombrant pour poser une lampe »
    F->>API: POST /api/search { text, filtres }
    API->>DB: produits publiés + filtres déterministes
    DB-->>API: IDs admissibles + ProductSummary
    alt service IA disponible
        API->>AI: POST /search { text, admissible_ids, max_results } (timeout 3 s)
        AI->>IDX: charge modèle + index compatibles
        AI-->>API: IDs classés + scores + versions + durée
        API->>API: ne garde que les IDs admissibles
        API->>DB: journalise le hash de requête (jamais le texte)
        API-->>F: 200 { searchId, mode: semantic, results, versions }
    else IA indisponible / timeout
        API->>DB: repli ILIKE sur nom/description/matière/finition
        DB-->>API: résultats textuels
        API->>DB: journalise l'échec + durée
        API-->>F: 200 { mode: text, degraded: true, message discret }
    end
    F-->>U: résultats + badge de mode + barre de pertinence
```

## 6. Séquence — acceptation d'un devis (transactionnelle et idempotente)

```mermaid
sequenceDiagram
    autonumber
    actor C as Client
    participant F as Angular
    participant API as API .NET
    participant DB as PostgreSQL

    C->>F: clique « Accepter le devis v2 »
    F->>API: POST /api/quotes/{id}/accept
    API->>DB: BEGIN (isolation Serializable)
    API->>DB: charge demande + devis + commande existante
    alt commande déjà existante
        DB-->>API: commande existante
        API-->>F: 200 { quote accepté, order existante }
        Note over API,F: idempotence — aucune seconde commande
    else devis expiré / remplacé / non dernière version
        API-->>F: 409 { error.code = quote_not_acceptable }
    else devis valide
        API->>DB: devis → Accepted, demande → Accepted
        API->>DB: INSERT Order (unique RequestId) + historique
        API->>DB: COMMIT
        API-->>F: 200 { quote, order }
        F-->>C: suivi de fabrication affiché
    end
    Note over API,DB: En cas de course, l'index unique<br/>Order.RequestId fait échouer le second INSERT ;<br/>l'API relit et renvoie la commande existante.
```

## 7. Déploiement local de référence

```mermaid
flowchart TB
    subgraph Poste["PC de démonstration (aucun service payant)"]
      subgraph Nav["Navigateur"]
        NG["Angular SPA<br/>localhost:4200 (dev)<br/>ou servi par l'API (prod)"]
        MV["model-viewer<br/>GLB statiques"]
      end
      subgraph DotNet["API .NET 10 — localhost:5080"]
        AUTH["Identity + cookies HttpOnly<br/>anti-CSRF + rate limiting"]
        BIZ["Règles métier<br/>demandes · devis · commandes"]
        SRCH["Recherche + repli"]
      end
      PG[("PostgreSQL 17<br/>localhost:5433")]
      subgraph Py["Service IA privé — 127.0.0.1:8000"]
        FA["FastAPI"]
        TF["TF-IDF baseline"]
        EMB["Embeddings (optionnel)"]
        IDX[("Index publié<br/>versionné + rollback")]
      end
      ML["MLflow local<br/>127.0.0.1:5001"]
      FILES["Assets 3D<br/>GLB &lt; 3 Mo + posters"]
    end

    NG -->|/api| DotNet
    NG --> MV
    MV --> FILES
    AUTH --> BIZ
    BIZ --> PG
    BIZ -->|HTTP 3 s| FA
    FA --> TF
    FA --> EMB
    FA --> IDX
    FA -.->|expériences| ML
    BIZ -.->|métriques| ML

    style PG fill:#f3eee7,stroke:#b07d4f
    style IDX fill:#f3eee7,stroke:#b07d4f
```

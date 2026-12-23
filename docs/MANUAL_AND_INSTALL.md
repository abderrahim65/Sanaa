# Manuel utilisateur, installation et sauvegarde

## 1. Parcours utilisateur

1. **Visiteur** : parcourir `/catalogue`, filtrer par catégorie/matière/dimensions, décrire un besoin dans la barre de recherche, ouvrir une fiche `/produits/:id` et cliquer **Explorer en 3D** (les dimensions textuelles font référence).
2. **Client** : créer un compte (`/inscription`), déposer une demande sur mesure (`/demandes/nouvelle`), suivre les messages et versions de devis (`V1`, `V2`, …) dans `/demandes/:id`, accepter la dernière version valide, puis suivre les 5 étapes de fabrication dans `/commandes/:id`.
3. **Artisan** : consulter les demandes dans `/atelier`, émettre une nouvelle version de devis et faire avancer le statut de fabrication avec une note optionnelle.
4. **Administrateur** : surveiller le statut de la recherche IA, la latence, le taux d'échec et les retours utiles dans `/admin`, et activer/désactiver des comptes.

## 2. Installation locale

### Mode hors ligne (SQLite)

```bash
dotnet run --project SANAA.Api --launch-profile sqlite
```

### Mode PostgreSQL partagé

```bash
docker compose up -d db
dotnet run --project SANAA.Api --launch-profile http
```

### Service IA (optionnel)

```bash
cd ai-service
.venv/bin/python scripts/publish_index.py --mode tfidf
.venv/bin/uvicorn main:app --host 127.0.0.1 --port 8000
```

Pour revenir à l'index précédent (**R11**) :

```bash
cd ai-service
.venv/bin/python scripts/publish_index.py --rollback
```

### Frontend Angular

Prérequis : Node.js **22.22.3+** (branche 22.x), **24.15.0+** ou **26.x**.

```bash
cd frontend
npm ci
npm run assets:check
npm start
```

## 3. Sauvegarde et restauration (R09)

### PostgreSQL (Docker)

```bash
# Sauvegarde
docker compose exec -T db pg_dump -U sanaa sanaa > backup-sanaa.sql

# Restauration
cat backup-sanaa.sql | docker compose exec -T db psql -U sanaa -d sanaa
```

### SQLite (hors ligne)

Arrêter l'API puis copier le fichier `SANAA.Api/sanaa-offline.db` vers un dossier de sauvegarde daté. Pour restaurer, recopier le fichier et redémarrer l'API.

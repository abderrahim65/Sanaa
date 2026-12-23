# Guide de soutenance SANAA

## Présentation en une minute

SANAA est un prototype local de mobilier artisanal sur mesure. Le visiteur explore un
catalogue de 60 pièces et peut décrire un projet. L'atelier transforme une demande en
devis versionné ; le client l'accepte, puis suit les étapes de fabrication. Une recherche
IA aide à explorer le catalogue, avec un repli textuel si le service IA est arrêté.

## Architecture à expliquer

- **Angular** : catalogue, fiches produit avec aperçus 3D, espace client, atelier et
  administration. Les appels API restent sur `/api`.
- **ASP.NET Core 10** : authentification par cookie, rôles, validation, règles métier,
  anti-CSRF et API REST.
- **Données** : PostgreSQL avec migrations pour le mode partagé ; SQLite pour le
  fonctionnement hors ligne local.
- **Recherche** : FastAPI/TF-IDF en service séparé et privé. L'API filtre d'abord les
  produits admissibles ; si le service n'est pas disponible, elle utilise la recherche
  textuelle et conserve les métriques sans enregistrer le texte brut.
- **3D** : modèles GLB locaux et indicatifs ; les dimensions du devis font foi.

## Démarrage de la démonstration

Prérequis : .NET 10, Node.js 22.22.3+ (branche 22.x) ou 24.15.0+, et Docker uniquement
pour PostgreSQL. La recherche IA est facultative.

### Mode PostgreSQL partagé

Terminal 1 :

```bash
docker compose up -d db
dotnet run --project SANAA.Api --launch-profile http
```

Terminal 2 :

```bash
cd frontend
npm ci
npm start
```

Ouvrir `http://localhost:4200`. Pour montrer le mode sémantique, démarrer également le
service IA selon les instructions de [README.md](../README.md). Sans lui, le catalogue et
les parcours métier restent utilisables grâce au repli textuel.

### Mode SQLite hors ligne

Remplacer le démarrage de l'API par :

```bash
dotnet run --project SANAA.Api --launch-profile sqlite
```

Ce profil ne nécessite pas Docker. SQLite utilise `EnsureCreated`, et non les migrations
PostgreSQL ; recréer le fichier local après toute évolution du schéma.

## Scénario de démonstration (8 à 10 minutes)

Les comptes et mots de passe de démonstration sont listés dans
[CONTRACTS.md](CONTRACTS.md). Ils sont créés uniquement en environnement Development.

1. **Catalogue — visiteur** : ouvrir une fiche, appliquer un filtre de matière, lancer une
   recherche et montrer un modèle 3D. Préciser que le score de recherche n'est pas une
   probabilité et que le modèle 3D est indicatif.
2. **Demande — client** : se connecter avec le compte Client, ouvrir une pièce et créer
   une demande avec dimensions, matière et description. Montrer le dossier et la
   conversation.
3. **Devis — atelier** : se connecter avec le compte Artisan, ouvrir `/atelier`, choisir
   la demande, saisir un devis et envoyer une version.
4. **Acceptation — client** : revenir au compte Client, consulter le devis, l'accepter et
   ouvrir le suivi de commande.
5. **Fabrication — atelier** : faire avancer la commande vers l'étape suivante et ajouter
   une note ; revenir au compte Client pour constater la mise à jour et l'historique.
6. **Administration** : se connecter avec le compte Admin, ouvrir `/admin`, montrer les
   métriques de recherche et les comptes. Si le service IA est arrêté, montrer l'état
   dégradé et expliquer le repli textuel.

Les actions modifient les données de la base de démonstration ; utiliser une base dédiée
à la présentation ou réinitialiser la base avant une nouvelle répétition.

## Vérifications automatisées

À la racine du dépôt :

```bash
dotnet build SANAA.slnx
dotnet test SANAA.slnx
```

Depuis `frontend/` :

```bash
npm test -- --watch=false
npm run build
```

Depuis `ai-service/`, activer l'environnement virtuel du projet puis lancer :

```bash
python -m pytest
```

Les tests .NET incluent des vérifications de filtres catalogue sous SQLite ; la suite
Angular et les tests du service IA se lancent séparément.

## Limites à présenter honnêtement

- Il s'agit d'un prototype de soutenance, pas d'un service de production déployé.
- Il n'y a ni paiement, ni notification par courriel, ni messagerie temps réel.
- Les trois aperçus 3D sont des références locales, pas des plans de fabrication.
- La recherche TF-IDF est une aide à l'exploration, pas un moteur génératif ni un
  indicateur de satisfaction.
- Le profil SQLite sert au travail hors ligne local ; les migrations EF Core sont
  maintenues pour PostgreSQL.
- Les comptes de démonstration et leurs mots de passe ne doivent pas être exposés hors
  d'un environnement de présentation local.

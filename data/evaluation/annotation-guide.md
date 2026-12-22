# SANAA : guide d’annotation (v0.1, à valider avec le membre IA)

## Objectif

Pour chaque requête, indiquer quelles références du catalogue répondent au besoin du client. Ces jugements servent à calculer Recall@5 et nDCG@5.

## Échelle de pertinence

| Niveau | Sens | Exemple pour « meuble peu encombrant pour poser une lampe » |
|---|---|---|
| 2 | Répond au besoin : on le proposerait en premier | Table d’appoint compacte |
| 1 | Réponse acceptable mais imparfaite | Tabouret pouvant servir de support |
| 0 | Ne répond pas au besoin (ne pas écrire la ligne) | Grande étagère murale |

## Règles de décision

1. Juger uniquement avec la requête et la fiche produit (catégorie, description, matière, finition, dimensions).
2. Une contrainte explicite non respectée (catégorie demandée, dimension maximale) donne 0.
3. Besoin principal satisfait mais préférence secondaire non respectée (matière, finition) : 1.
4. « Étroit » ou « peu encombrant » : largeur ou profondeur de 40 cm maximum.
5. Ne pas consulter les résultats de la recherche (TF-IDF ou embeddings) avant ou pendant l’annotation.
6. Ne pas lire le fichier de l’autre annotateur avant la comparaison.
7. Chaque requête vise 1 à 5 références pertinentes. S’il y en a 0 ou plus de 5, ne pas modifier les niveaux : noter la requête pour la reformuler.

## Procédure

1. Lire la requête dans `queries.json`.
2. Parcourir les références de `products.json`, en commençant par les catégories concernées.
3. Ajouter une ligne par référence pertinente dans son propre fichier `annotations/annotator_<lettre>.csv`.

```csv
query_id,product_code,relevance
Q001,TAB-001,2
```

## Désaccords (SN-10)

Après les deux annotations indépendantes, lister les paires (requête, produit) dont les niveaux diffèrent. Les discuter et consigner dans `disagreements.md` : requête, produit, niveau A, niveau B, niveau final, raison. Les fichiers d’origine restent inchangés.

## Gel du jeu (SN-11)

Après le tag Git v1, aucune modification sans créer une nouvelle version. Le jeu de test ne sert jamais à régler le modèle.

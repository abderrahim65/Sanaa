"""Generate the 100-case split evaluation dataset (60 dev / 20 val / 20 test).

Paraphrase pairs targeting the same product family stay in the same split to limit leakage.
Note: labels are synthetic team-authored benchmarks for local evaluation, explicitly marked.
"""

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATALOGUE_PATH = ROOT / "data" / "catalogue.json"
OUT_PATH = ROOT / "ai-service" / "evaluation" / "queries.json"


def main() -> None:
    data = json.loads(CATALOGUE_PATH.read_text(encoding="utf-8"))
    products = data["products"]
    by_name = {p["name"]: p["id"] for p in products}

    def pid(name: str) -> str:
        return by_name[name]

    # (split, query, [relevant product names])
    raw_cases: list[tuple[str, str, list[str]]] = [
        # --- DEV (60) ---
        ("dev", "petite table de salon avec rangement pour livres et paniers", ["Table d'appoint Niche", "Table d'appoint Rangement Bas"]),
        ("dev", "meuble peu encombrant pour poser une lampe près du canapé", ["Table d'appoint Niche", "Table d'appoint Compacte Studio"]),
        ("dev", "table pliante pour studio que l'on peut ranger derrière une porte", ["Table d'appoint Pliante Nomade"]),
        ("dev", "table d'appoint repliable facile à déplacer dans un petit logement", ["Table d'appoint Pliante Nomade"]),
        ("dev", "table de chevet pour chambre avec un tiroir et une niche", ["Table de chevet Alba"]),
        ("dev", "petite table de nuit en bois clair avec tiroir", ["Table de chevet Alba"]),
        ("dev", "table ronde en chêne pour coin lecture", ["Table d'appoint Rondeau"]),
        ("dev", "table d'appoint ronde minimaliste bois naturel", ["Table d'appoint Rondeau"]),
        ("dev", "table basse en noyer pour grand salon", ["Table basse Duo"]),
        ("dev", "guéridon léger en pin pour tasse de café", ["Guéridon Lune"]),
        ("dev", "petite table avec tiroir discret pour clés et lunettes", ["Table d'appoint Tiroir Secret"]),
        ("dev", "tables gigognes en frêne pour recevoir des invités", ["Table d'appoint Gigogne"]),
        ("dev", "table d'appoint trépied au style sculptural en noyer", ["Table d'appoint Trépied Sculptural"]),
        ("dev", "table sur roulettes mobile pour télétravail", ["Table d'appoint Roulettes Mobile"]),
        ("dev", "console murale fine pour entrée étroite", ["Table d'appoint Murale Console"]),
        ("dev", "table d'appoint de coin pour angle de pièce", ["Table d'appoint Angle Canto"]),
        ("dev", "tables empilables en hêtre gain de place", ["Table d'appoint Empilable Trio"]),
        ("dev", "table marquetée artisanale style zellige en acacia", ["Table d'appoint Marquetée Zellige"]),
        ("dev", "table compacte pour petit studio en chêne", ["Table d'appoint Compacte Studio"]),
        ("dev", "table haute style bar en noyer massif", ["Table d'appoint Haute Bar"]),
        ("dev", "table d'appoint bord brut naturel live edge", ["Table d'appoint Live Edge"]),
        ("dev", "table d'appoint rustique cirée en pin", ["Table d'appoint Cire Rustique"]),
        ("dev", "étagère murale en chêne pour habiller le salon", ["Étagère Murale Scala", "Étagère Murale Minimale"]),
        ("dev", "étagère fixée au mur sans encombrer le sol", ["Étagère Murale Scala", "Étagère Murale Minimale"]),
        ("dev", "étagère colonne étroite et haute en frêne", ["Étagère Colonne Verticale"]),
        ("dev", "bibliothèque verticale pour espace étroit", ["Étagère Colonne Verticale"]),
        ("dev", "étagère compacte qui utilise un coin inutilisé", ["Étagère Angle Nido"]),
        ("dev", "rangement d'angle triangulaire en pin", ["Étagère Angle Nido"]),
        ("dev", "étagère escalier en chêne pour salon", ["Étagère Escalier Gradin"]),
        ("dev", "étagère suspendue légère en hêtre", ["Étagère Suspendue Fil"]),
        ("dev", "cube de rangement modulable en frêne", ["Étagère Cube Modulable"]),
        ("dev", "bibliothèque basse en noyer pour livres sous fenêtre", ["Étagère Bibliothèque Basse"]),
        ("dev", "étagère basse pour salon avec de nombreux livres", ["Étagère Bibliothèque Basse"]),
        ("dev", "étagère avec tiroirs intégrés en acacia", ["Étagère Tiroirs Miro"]),
        ("dev", "étagère décorative en zigzag design", ["Étagère Zigzag"]),
        ("dev", "porte-revues mural ou au sol en pin", ["Étagère Porte-Revues"]),
        ("dev", "vitrine d'atelier en chêne pour objets fragiles", ["Étagère Vitrine Atelier"]),
        ("dev", "rangement étroit pour couloir ou entrée", ["Étagère Compacte Couloir"]),
        ("dev", "étagère sur pieds réglable en pin", ["Étagère Sur Pieds Ajustable"]),
        ("dev", "étagère courbe ondulée en noyer", ["Étagère Courbe Ondine"]),
        ("dev", "tabouret haut pour comptoir de cuisine", ["Tabouret Haut Comptoir", "Tabouret Dossier Comptoir"]),
        ("dev", "assise haute en chêne pour îlot central", ["Tabouret Haut Comptoir", "Tabouret Dossier Comptoir"]),
        ("dev", "tabouret bas sécurisé pour enfant en hêtre", ["Tabouret Bas Enfant"]),
        ("dev", "petit banc ou tabouret pour chambre d'enfant", ["Tabouret Bas Enfant"]),
        ("dev", "tabouret tripode sculpté en noyer", ["Tabouret Tripode Sculpté"]),
        ("dev", "tabouret pliable léger facile à transporter", ["Tabouret Pliable Voyageur"]),
        ("dev", "tabouret empilable en pin pour atelier", ["Tabouret Empilable Atelier"]),
        ("dev", "tabouret rond design forme champignon en frêne", ["Tabouret Rond Champignon"]),
        ("dev", "tabouret artisanal assise tressée en acacia", ["Tabouret Assise Tressée"]),
        ("dev", "tabouret bar style industriel métal et chêne", ["Tabouret Bar Métal-Bois"]),
        ("dev", "tabouret escabeau deux marches en pin", ["Tabouret Escabeau Deux Marches"]),
        ("dev", "marchepied en bois deux niveaux pour cuisine", ["Tabouret Escabeau Deux Marches"]),
        ("dev", "tabouret robuste quatre pieds massif en noyer", ["Tabouret Quadripode Massif"]),
        ("dev", "tabouret réglable en hauteur à vis en hêtre", ["Tabouret Réglable Vis"]),
        ("dev", "tabouret selle de ferme en chêne", ["Tabouret Selle de Ferme"]),
        ("dev", "tabouret avec rangement creux sous l'assise", ["Tabouret Rangement Creux"]),
        ("dev", "coffre tabouret en frêne avec espace intérieur", ["Tabouret Rangement Creux"]),
        ("dev", "tabouret empilable robuste pour café", ["Tabouret Empilable Café"]),
        ("dev", "petit tabouret marocain sculpté en acacia", ["Tabouret Mini Marocain"]),
        ("dev", "tabouret d'atelier mobile sur roulettes", ["Tabouret Atelier Roulettes"]),
        # --- VAL (20) ---
        ("val", "table d'appoint ligne minimaliste en frêne", ["Table d'appoint Minimaliste Ligne"]),
        ("val", "petite table moderne épurée bois clair", ["Table d'appoint Minimaliste Ligne"]),
        ("val", "table basse avec rangement inférieur en chêne", ["Table d'appoint Rangement Bas"]),
        ("val", "support en bois clair avec tablette dessous", ["Table d'appoint Rangement Bas"]),
        ("val", "table en chêne étroite pour bout de canapé", ["Table d'appoint Compacte Studio", "Table d'appoint Rangement Bas"]),
        ("val", "table gigogne gain de place en bois", ["Table d'appoint Gigogne"]),
        ("val", "cubes empilables pour organiser un bureau", ["Étagère Cubes Empilables"]),
        ("val", "modules carrés empilables en frêne", ["Étagère Cubes Empilables"]),
        ("val", "étagère murale cuisine pour épices et bocaux", ["Étagère Murale Cuisine Épices"]),
        ("val", "support mural en chêne pour condiments", ["Étagère Murale Cuisine Épices"]),
        ("val", "étagère rustique esprit campagne en pin", ["Étagère Rustique Campagne"]),
        ("val", "étagère suspendue au-dessus d'un bureau", ["Étagère Bureau Suspendue"]),
        ("val", "rangement mural en chêne pour coin travail", ["Étagère Bureau Suspendue"]),
        ("val", "petite étagère de chevet murale en acacia", ["Étagère Chambre Nuit"]),
        ("val", "tabouret de comptoir avec assise inclinée en noyer", ["Tabouret Comptoir Incliné"]),
        ("val", "assise ergonomique haute pour bar en bois foncé", ["Tabouret Comptoir Incliné"]),
        ("val", "tabouret de jardin pliable en acacia", ["Tabouret Jardin Pliable"]),
        ("val", "siège extérieur pliant en bois durable", ["Tabouret Jardin Pliable"]),
        ("val", "tabouret design aux courbes douces en frêne", ["Tabouret Design Courbe"]),
        ("val", "assise contemporaine courbée bois clair", ["Tabouret Design Courbe"]),
        # --- TEST (20) ---
        ("test", "petite table en bois pour poser une plante ou une lampe", ["Table d'appoint Rondeau", "Table d'appoint Niche"]),
        ("test", "bout de canapé pratique avec espace pour magazines", ["Table d'appoint Niche", "Table d'appoint Rangement Bas"]),
        ("test", "table d'appoint avec tiroir caché en acacia", ["Table d'appoint Tiroir Secret"]),
        ("test", "table étroite murale pour petit couloir", ["Table d'appoint Murale Console"]),
        ("test", "table ronde simple sur trois pieds en noyer", ["Table d'appoint Trépied Sculptural"]),
        ("test", "petite table qui se plie facilement pour un studio", ["Table d'appoint Pliante Nomade"]),
        ("test", "table mobile avec roulettes pour salon flexible", ["Table d'appoint Roulettes Mobile"]),
        ("test", "étagère en bois fixée au mur pour décoration minimaliste", ["Étagère Murale Minimale"]),
        ("test", "petite bibliothèque d'angle en bois de pin", ["Étagère Angle Nido"]),
        ("test", "rangement vertical peu large pour salle de bain ou couloir", ["Étagère Colonne Verticale", "Étagère Compacte Couloir"]),
        ("test", "étagère en bois foncé basse pour ranger des livres", ["Étagère Bibliothèque Basse"]),
        ("test", "étagère murale pour ranger les pots d'épices", ["Étagère Murale Cuisine Épices"]),
        ("test", "rangement mural en bois pour chambre près du lit", ["Étagère Chambre Nuit"]),
        ("test", "étagère style vitrine pour exposer de la céramique", ["Étagère Vitrine Atelier"]),
        ("test", "tabouret de bar en bois avec dossier pour cuisine", ["Tabouret Dossier Comptoir"]),
        ("test", "assise haute métal et bois style bistrot", ["Tabouret Bar Métal-Bois"]),
        ("test", "petit tabouret bas solide pour enfant", ["Tabouret Bas Enfant"]),
        ("test", "tabouret rond avec assise en corde tressée", ["Tabouret Assise Tressée"]),
        ("test", "tabouret à vis réglable pour plan de travail", ["Tabouret Réglable Vis"]),
        ("test", "siège compact pliable pour terrasse ou jardin", ["Tabouret Jardin Pliable"]),
    ]

    counts = {"dev": 0, "val": 0, "test": 0}
    cases = []
    for split, query, names in raw_cases:
        counts[split] += 1
        cases.append({
            "split": split,
            "query": query,
            "relevant_ids": [pid(n) for n in names],
        })

    assert counts == {"dev": 60, "val": 20, "test": 20}, f"Unexpected counts: {counts}"
    payload = {
        "version": "1.0.0",
        "status": "synthetic-annotated-split",
        "note": "Jeu d'évaluation pédagogique (données fictives), réparti 60 dev / 20 val / 20 test.",
        "splits": counts,
        "cases": cases,
    }
    OUT_PATH.write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote {len(cases)} cases to {OUT_PATH} ({counts})")


if __name__ == "__main__":
    main()

#!/usr/bin/env python3
"""Generate the deterministic SANAA demonstration catalogue.

The output (data/catalogue.json) is the single source of truth shared by:
  * the ASP.NET Core seeder;
  * the Python AI indexing / evaluation pipeline.

All references are fictional and produced for the pedagogical prototype.
IDs are deterministic UUIDv5 values so both services agree without a database.
"""
from __future__ import annotations

import json
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "data" / "catalogue.json"

NAMESPACE = uuid.UUID("6f9619ff-8b86-d011-b42d-00c04fc964ff")

FINISHES = {
    "Huile naturelle": "une huile naturelle qui protège le bois sans le jaunir",
    "Vernis mat": "un vernis mat qui laisse le grain visible",
    "Cire d'abeille": "une cire d'abeille nourrissante au toucher doux",
    "Brut poncé": "un bois brut simplement poncé",
    "Teinte miel": "une teinte miel chaleureuse",
    "Teinte noyer": "une teinte noyer plus profonde",
}

# (name, slug, material, finish, width, depth, height, style, feature, usage, demo)
TABLES = [
    ("Table d'appoint Rondeau", "table-appoint-rondeau", "Chêne", "Huile naturelle", 45, 45, 50, "scandinave",
     "Son plateau rond repose sur trois pieds fuselés qui allègent la silhouette.",
     "Elle convient à un salon étroit ou à un coin lecture où l'espace au sol est compté.", None),
    ("Table d'appoint Niche", "table-appoint-niche", "Frêne", "Vernis mat", 60, 40, 45, "contemporain",
     "Une niche ouverte sous le plateau permet de glisser livres et paniers à portée de main.",
     "C'est une petite table de salon avec rangement, pensée pour les pièces de vie compactes.", "demo-table-01"),
    ("Table basse Duo", "table-basse-duo", "Noyer", "Huile naturelle", 90, 60, 38, "minimaliste",
     "Une tablette inférieure ajoute un second niveau pour les magazines et les plaids.",
     "Elle structure un séjour autour du canapé sans masquer la circulation.", None),
    ("Table d'appoint Pliante Nomade", "table-appoint-pliante-nomade", "Hêtre", "Brut poncé", 50, 50, 48, "scandinave",
     "Les pieds se replient à plat contre le plateau pour un rangement derrière une porte.",
     "Elle suit les déménagements et sert de table d'appoint dans un studio.", None),
    ("Guéridon Lune", "gueridon-lune", "Pin", "Teinte miel", 40, 40, 55, "rustique",
     "Un piètement tripode porte un plateau légèrement débordant, comme une petite lune.",
     "Il accueille une lampe ou un vase près d'un fauteuil.", None),
    ("Table d'appoint Tiroir Secret", "table-appoint-tiroir-secret", "Acacia", "Cire d'abeille", 45, 35, 52, "artisanal marocain",
     "Un tiroir étroit, presque invisible, se fond dans la ceinture du meuble.",
     "Elle garde à portée de main télécommande, carnet et lunettes dans une entrée ou un salon.", None),
    ("Table d'appoint Gigogne", "table-appoint-gigogne", "Frêne", "Vernis mat", 55, 40, 45, "scandinave",
     "Deux plateaux de tailles différentes se glissent l'un sous l'autre.",
     "Elle se dédouble quand des invités arrivent puis reprend sa place contre le mur.", None),
    ("Table de chevet Alba", "table-chevet-alba", "Chêne", "Huile naturelle", 40, 35, 50, "minimaliste",
     "Un tiroir plein et une niche ouverte cohabitent sous le plateau.",
     "Elle accompagne un lit sans encombrer la chambre.", None),
    ("Table d'appoint Trépied Sculptural", "table-appoint-treied-sculptural", "Noyer", "Cire d'abeille", 45, 45, 50, "contemporain",
     "Les pieds sont taillés en facettes et se rejoignent en un triangle stable.",
     "Elle sert de pièce d'accent dans un salon ou un hall d'entrée.", None),
    ("Table d'appoint Roulettes Mobile", "table-appoint-roulettes-mobile", "Pin", "Teinte miel", 55, 40, 50, "industriel",
     "Quatre roulettes discrètes la déplacent d'une pièce à l'autre.",
     "Elle devient desserte près du canapé puis table d'appoint près du lit.", None),
    ("Table d'appoint Murale Console", "table-appoint-murale-console", "Chêne", "Vernis mat", 70, 25, 75, "minimaliste",
     "Fixée au mur, elle libère entièrement le sol et intègre une étagère basse.",
     "Elle remplace une console dans un couloir étroit ou derrière un canapé.", None),
    ("Table d'appoint Angle Canto", "table-appoint-angle-canto", "Frêne", "Huile naturelle", 45, 45, 48, "contemporain",
     "Son plateau triangulaire épouse les angles de la pièce.",
     "Elle exploite un recoin perdu près d'une fenêtre ou d'un canapé d'angle.", None),
    ("Table d'appoint Empilable Trio", "table-appoint-empilable-trio", "Hêtre", "Brut poncé", 45, 45, 45, "scandinave",
     "Trois tables identiques s'empilent en une colonne compacte.",
     "Elles se déploient pour un apéritif puis se rangent sans gêner le passage.", None),
    ("Table d'appoint Marquetée Zellige", "table-appoint-marquete-zellige", "Acacia", "Huile naturelle", 50, 40, 48, "artisanal marocain",
     "Le plateau est composé de fines pièces de bois assemblées en motif géométrique.",
     "Elle apporte une pièce décorative dans un salon ou une entrée.", None),
    ("Table d'appoint Compacte Studio", "table-appoint-compacte-studio", "Chêne", "Vernis mat", 50, 35, 45, "minimaliste",
     "Ses dimensions réduites et ses pieds droits laissent passer la lumière.",
     "C'est une table d'appoint pour petit appartement, à glisser entre deux meubles.", None),
    ("Table d'appoint Haute Bar", "table-appoint-haute-bar", "Noyer", "Huile naturelle", 45, 45, 70, "industriel",
     "Une barre de repos-pieds court entre les montants.",
     "Elle accompagne deux tabourets hauts dans une cuisine ouverte.", None),
    ("Table d'appoint Live Edge", "table-appoint-live-edge", "Noyer", "Brut poncé", 70, 45, 42, "artisanal marocain",
     "Le plateau conserve le bord naturel du tronc, adouci à la main.",
     "Elle sert de table basse ou de pièce de conversation dans un séjour.", None),
    ("Table d'appoint Cire Rustique", "table-appoint-cire-rustique", "Pin", "Cire d'abeille", 60, 45, 45, "rustique",
     "Les pieds légèrement évasés et les assemblages apparents rappellent l'atelier.",
     "Elle s'intègre à une maison de campagne ou à une décoration chaleureuse.", None),
    ("Table d'appoint Minimaliste Ligne", "table-appoint-minimaliste-ligne", "Frêne", "Huile naturelle", 55, 35, 44, "minimaliste",
     "Un plateau très fin posé sur un piètement en U aux arêtes vives.",
     "Elle convient aux intérieurs épurés où chaque ligne compte.", None),
    ("Table d'appoint Rangement Bas", "table-appoint-rangement-bas", "Chêne", "Vernis mat", 65, 45, 40, "scandinave",
     "Un tiroir large et une niche latérale rangent les objets du quotidien.",
     "Elle sert de table de salon basse avec rangement dans une petite pièce.", None),
]

SHELVES = [
    ("Étagère Murale Scala", "etagere-murale-scala", "Chêne", "Huile naturelle", 80, 20, 60, "scandinave",
     "Trois tablettes décalées en escalier créent un rythme visuel.",
     "Elle habille un mur de salon sans occuper le sol.", "demo-etagere-01"),
    ("Étagère Colonne Verticale", "etagere-colonne-verticale", "Frêne", "Vernis mat", 40, 30, 180, "minimaliste",
     "Cinq niveaux réguliers montent jusqu'au plafond d'une pièce standard.",
     "Elle range livres et objets dans un couloir ou un bureau étroit.", None),
    ("Étagère Angle Nido", "etagere-angle-nido", "Pin", "Brut poncé", 45, 45, 160, "rustique",
     "Sa forme en L s'adapte exactement à un angle de mur.",
     "Elle transforme un coin inutilisé en bibliothèque compacte.", None),
    ("Étagère Escalier Gradin", "etagere-escalier-gradin", "Chêne", "Teinte miel", 120, 35, 180, "contemporain",
     "Les tablettes montent comme un escalier, avec des hauteurs variées.",
     "Elle expose livres, plantes et céramiques dans un séjour.", None),
    ("Étagère Suspendue Fil", "etagere-suspendue-fil", "Hêtre", "Huile naturelle", 90, 25, 70, "industriel",
     "Deux câbles fins remplacent les montants latéraux.",
     "Elle donne une impression de légèreté au-dessus d'un bureau.", None),
    ("Étagère Cube Modulable", "etagere-cube-modulable", "Frêne", "Vernis mat", 70, 30, 70, "contemporain",
     "Quatre cases ouvertes peuvent être assemblées différemment.",
     "Elle sert de bibliothèque basse ou de séparation légère.", None),
    ("Étagère Bibliothèque Basse", "etagere-bibliotheque-basse", "Noyer", "Huile naturelle", 100, 30, 75, "scandinave",
     "Un long plateau bas et deux niveaux ouverts gardent le mur dégagé.",
     "Elle passe sous une fenêtre et range les livres du salon.", None),
    ("Étagère Murale Minimale", "etagere-murale-minimale", "Chêne", "Huile naturelle", 60, 18, 40, "minimaliste",
     "Deux tablettes fines presque invisibles tiennent par des équerres discrètes.",
     "Elle met en valeur quelques objets près d'un lit ou d'une entrée.", None),
    ("Étagère Tiroirs Miro", "etagere-tiroirs-miro", "Acacia", "Cire d'abeille", 80, 35, 90, "artisanal marocain",
     "Deux tiroirs fermés occupent la partie basse, surmontés de niches.",
     "Elle combine rangement fermé et présentation dans une chambre.", None),
    ("Étagère Zigzag", "etagere-zigzag", "Frêne", "Brut poncé", 90, 25, 150, "contemporain",
     "Les montants brisent la verticale en segments alternés.",
     "Elle devient un point focal dans un bureau ou un salon.", None),
    ("Étagère Porte-Revues", "etagere-porte-revues", "Pin", "Teinte miel", 50, 25, 100, "rustique",
     "Des tablettes inclinées laissent dépasser les couvertures des magazines.",
     "Elle range les revues près d'un fauteuil de lecture.", None),
    ("Étagère Vitrine Atelier", "etagere-vitrine-atelier", "Chêne", "Vernis mat", 70, 30, 160, "artisanal marocain",
     "Une porte vitrée protège les objets fragiles sur deux niveaux.",
     "Elle expose de la vaisselle ou des pièces de collection dans une salle à manger.", None),
    ("Étagère Compacte Couloir", "etagere-compacte-couloir", "Hêtre", "Huile naturelle", 55, 20, 120, "scandinave",
     "Son faible encombrement au sol laisse passer le couloir.",
     "Elle range chaussures légères et petits objets près de l'entrée.", None),
    ("Étagère Sur Pieds Ajustable", "etagere-sur-pieds-ajustable", "Pin", "Brut poncé", 80, 30, 140, "industriel",
     "Les pieds filetés se règlent pour compenser un sol irrégulier.",
     "Elle s'installe dans un atelier ou une pièce ancienne.", None),
    ("Étagère Courbe Ondine", "etagere-courbe-ondine", "Noyer", "Cire d'abeille", 75, 25, 120, "contemporain",
     "Les montants cintrés dessinent une vague continue.",
     "Elle adoucit un mur droit dans un salon ou une chambre.", None),
    ("Étagère Cubes Empilables", "etagere-cubes-empilables", "Frêne", "Vernis mat", 90, 30, 90, "scandinave",
     "Trois cubes indépendants s'empilent ou se déplacent séparément.",
     "Elle sert de rangement évolutif pour une chambre d'enfant ou un studio.", None),
    ("Étagère Murale Cuisine Épices", "etagere-murale-cuisine-epices", "Chêne", "Huile naturelle", 50, 12, 45, "minimaliste",
     "Une tablette étroite et un rebord retiennent les petits pots.",
     "Elle range épices et huiles au-dessus d'un plan de travail.", None),
    ("Étagère Rustique Campagne", "etagere-rustique-campagne", "Pin", "Cire d'abeille", 85, 28, 150, "rustique",
     "Les planches massives et les assemblages visibles assument le caractère brut.",
     "Elle meuble une cuisine de campagne ou une véranda.", None),
    ("Étagère Bureau Suspendue", "etagere-bureau-suspendue", "Chêne", "Vernis mat", 70, 22, 45, "minimaliste",
     "Une seule tablette murale sert de support au-dessus du plan de travail.",
     "Elle libère le bureau et garde les dossiers à portée de main.", None),
    ("Étagère Chambre Nuit", "etagere-chambre-nuit", "Acacia", "Huile naturelle", 45, 25, 110, "artisanal marocain",
     "Une niche fermée et deux tablettes ouvertes composent une colonne de chevet.",
     "Elle remplace une table de nuit tout en rangeant les livres du soir.", None),
]

STOOLS = [
    ("Tabouret Haut Comptoir", "tabouret-haut-comptoir", "Chêne", "Huile naturelle", 35, 35, 75, "scandinave",
     "Un repose-pieds renforcé relie les quatre montants.",
     "Il s'aligne le long d'un îlot de cuisine ou d'un comptoir.", "demo-tabouret-01"),
    ("Tabouret Bas Enfant", "tabouret-bas-enfant", "Hêtre", "Brut poncé", 28, 28, 30, "scandinave",
     "Une assise large et des pieds évasés stabilisent l'enfant qui monte dessus.",
     "Il sert de marchepied dans la salle de bain ou près du bureau.", None),
    ("Tabouret Tripode Sculpté", "tabouret-tripode-sculpte", "Noyer", "Cire d'abeille", 32, 32, 45, "artisanal marocain",
     "Trois pieds taillés à la main soutiennent une assise creusée.",
     "Il devient un siège d'appoint sculptural dans un salon.", None),
    ("Tabouret Pliable Voyageur", "tabouret-pliable-voyageur", "Frêne", "Vernis mat", 30, 30, 45, "minimaliste",
     "Les pieds se replient en un volume plat glissé sous le lit.",
     "Il se transporte facilement en week-end ou sur un balcon.", None),
    ("Tabouret Empilable Atelier", "tabouret-empilable-atelier", "Pin", "Brut poncé", 34, 34, 45, "industriel",
     "La forme conique permet d'empiler plusieurs tabourets.",
     "Il équipe un atelier, une salle de classe ou une réunion improvisée.", None),
    ("Tabouret Dossier Comptoir", "tabouret-dossier-comptoir", "Chêne", "Huile naturelle", 38, 38, 75, "contemporain",
     "Un dossier bas soutient le dos sans alourdir la ligne.",
     "Il offre un siège confortable pour un repas rapide au comptoir.", None),
    ("Tabouret Rond Champignon", "tabouret-rond-champignon", "Frêne", "Teinte miel", 35, 35, 45, "scandinave",
     "Une assise épaisse et ronde rappelle la forme d'un champignon.",
     "Il ajoute une note douce près d'une coiffeuse ou d'une table basse.", None),
    ("Tabouret Assise Tressée", "tabouret-assise-tressee", "Acacia", "Huile naturelle", 33, 33, 46, "artisanal marocain",
     "L'assise est tressée à la main en fibres naturelles.",
     "Il apporte de la texture dans une entrée ou une véranda.", None),
    ("Tabouret Bar Métal-Bois", "tabouret-bar-metal-bois", "Chêne", "Vernis mat", 36, 36, 78, "industriel",
     "Un piètement acier noir soutient une assise en bois massif.",
     "Il accompagne une table haute dans un loft ou une cuisine ouverte.", None),
    ("Tabouret Escabeau Deux Marches", "tabouret-escabeau-deux-marches", "Pin", "Brut poncé", 40, 40, 55, "rustique",
     "Une marche intermédiaire se glisse sous l'assise.",
     "Il sert à atteindre les placards hauts d'une cuisine.", None),
    ("Tabouret Quadripode Massif", "tabouret-quadripode-massif", "Noyer", "Cire d'abeille", 34, 34, 45, "contemporain",
     "Quatre pieds massifs légèrement inclinés assurent une grande stabilité.",
     "Il sert de siège polyvalent dans un salon ou un bureau.", None),
    ("Tabouret Réglable Vis", "tabouret-reglable-vis", "Hêtre", "Huile naturelle", 35, 35, 80, "industriel",
     "Une vis centrale ajuste la hauteur de l'assise.",
     "Il s'adapte à un plan de travail occupé par plusieurs personnes.", None),
    ("Tabouret Selle de Ferme", "tabouret-selle-de-ferme", "Chêne", "Teinte noyer", 40, 25, 65, "rustique",
     "L'assise en selle épouse la forme des cuisses.",
     "Il accompagne un comptoir de ferme ou un atelier de couture.", None),
    ("Tabouret Rangement Creux", "tabouret-rangement-creux", "Frêne", "Vernis mat", 35, 35, 45, "scandinave",
     "L'assise se soulève et révèle un coffre intérieur.",
     "Il range petits jouets ou linge dans une chambre.", None),
    ("Tabouret Empilable Café", "tabouret-empilable-cafe", "Chêne", "Huile naturelle", 32, 32, 46, "minimaliste",
     "Léger et empilable, il se range en pile contre le mur.",
     "Il complète les tables d'un café ou d'une terrasse couverte.", None),
    ("Tabouret Mini Marocain", "tabouret-mini-marocain", "Acacia", "Cire d'abeille", 30, 30, 40, "artisanal marocain",
     "Des motifs géométriques sont gravés sur les montants.",
     "Il sert de petite table d'appoint ou de siège bas dans un salon marocain.", None),
    ("Tabouret Atelier Roulettes", "tabouret-atelier-roulettes", "Pin", "Brut poncé", 38, 38, 50, "industriel",
     "Cinq roulettes dont une freinée le déplacent sans effort.",
     "Il suit le travail autour d'un établi ou d'une table de couture.", None),
    ("Tabouret Comptoir Incliné", "tabouret-comptoir-incline", "Noyer", "Huile naturelle", 36, 36, 76, "contemporain",
     "L'assise légèrement inclinée et le repose-pieds invitent à s'attarder.",
     "Il équipe un bar de cuisine ou un comptoir de dégustation.", None),
    ("Tabouret Jardin Pliable", "tabouret-jardin-pliable", "Acacia", "Huile naturelle", 34, 34, 44, "rustique",
     "Le bois d'acacia et les fixations inox résistent à l'extérieur abrité.",
     "Il se range facilement sur un balcon ou une terrasse.", None),
    ("Tabouret Design Courbe", "tabouret-design-courbe", "Frêne", "Vernis mat", 35, 35, 47, "contemporain",
     "L'assise et les pieds forment une courbe continue en bois cintré.",
     "Il apporte une silhouette fluide dans un intérieur moderne.", None),
]


def build_item(entry, category, index):
    name, slug, material, finish, w, d, h, style, feature, usage, demo = entry
    finish_phrase = FINISHES[finish]
    article = "Une" if category in ("Table", "Étagère") else "Un"
    noun = {"Table": "table d'appoint", "Étagère": "étagère", "Stool": "tabouret"}[category]
    made = "fabriquée" if article == "Une" else "fabriqué"

    description = (
        f"{article} {noun} au style {style}, {made} en {material.lower()} massif avec {finish_phrase}. "
        f"{feature} "
        f"Ses dimensions indicatives sont de {w} cm de largeur, {d} cm de profondeur et {h} cm de hauteur. "
        f"{usage} "
        f"Chaque pièce est réalisée à la commande dans un atelier de petit mobilier en bois."
    )
    short = f"{name} en {material.lower()}, finition {finish.lower()}, {w} × {d} × {h} cm."

    search_text = " ".join(
        [
            name,
            category,
            noun,
            material,
            finish,
            style,
            feature,
            usage,
            f"{w} cm {d} cm {h} cm",
            "meuble artisanal bois massif fait main sur mesure",
        ]
    )

    item = {
        "id": str(uuid.uuid5(NAMESPACE, f"sanaa:{slug}")),
        "name": name,
        "slug": slug,
        "category": category,
        "description": description,
        "shortDescription": short,
        "widthCm": w,
        "depthCm": d,
        "heightCm": h,
        "material": material,
        "finish": finish,
        "style": style,
        "isPublished": True,
        "isArchived": False,
        "searchText": search_text,
        "createdAt": "2026-09-01T09:00:00Z",
    }
    if demo:
        item["demoKey"] = demo
        item["modelUrl"] = f"/models/{demo.replace('demo-', '')}.glb"
        item["posterUrl"] = f"/images/{demo.replace('demo-', '')}.webp"
        # Explicit filenames required by the 3D deliverable.
        mapping = {
            "demo-table-01": ("/models/table-appoint.glb", "/images/table-appoint.webp"),
            "demo-etagere-01": ("/models/etagere-murale.glb", "/images/etagere-murale.webp"),
            "demo-tabouret-01": ("/models/tabouret-comptoir.glb", "/images/tabouret-comptoir.webp"),
        }
        item["modelUrl"], item["posterUrl"] = mapping[demo]
    else:
        item["modelUrl"] = None
        item["posterUrl"] = None
    return item


def main():
    products = []
    for i, e in enumerate(TABLES):
        products.append(build_item(e, "Table", i))
    for i, e in enumerate(SHELVES):
        products.append(build_item(e, "Étagère", i))
    for i, e in enumerate(STOOLS):
        products.append(build_item(e, "Stool", i))

    assert len(products) == 60, len(products)
    assert len({p["id"] for p in products}) == 60
    assert len({p["slug"] for p in products}) == 60
    assert sum(1 for p in products if p["modelUrl"]) == 3

    payload = {
        "schemaVersion": 1,
        "generatedBy": "scripts/generate_catalogue.py",
        "fictional": True,
        "note": "Références fictives créées pour le prototype pédagogique SANAA.",
        "count": len(products),
        "products": products,
    }
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote {len(products)} products to {OUT}")


if __name__ == "__main__":
    main()

# Procès-verbal de recette SANAA (R01–R12)

Date de vérification : 2026-12-23.

| ID | Scénario | Preuve / Commande | Statut |
|---|---|---|---|
| **R01** | Un client ne peut lire la demande ou commande d'un autre | `WorkflowRulesTests.R01_ClientCannotReadAnotherClientsRequestOrOrder` | ✅ Automatisé (pass) |
| **R02** | Recherche en langage naturel évaluée sur jeu gelé (test) | `evaluate.py --split test --benchmark` (`Recall@5 = 0.85`, `nDCG@5 = 0.7149`, `p95 = 2.85 ms`) | ✅ Mesuré (pass) |
| **R03** | Arrêt du service IA → recherche textuelle disponible | Repli implémenté dans `SearchService.cs` (`degraded: true`, timeout 3 s) | ✅ Implémenté (à vérifier manuellement en démo) |
| **R04** | Acceptation d'un devis expiré → refus explicite | `WorkflowRulesTests.R04_ExpiredQuoteCannotBeAcceptedAndIsMarkedExpired` | ✅ Automatisé (pass) |
| **R05** | Double clic / acceptation répétée → une seule commande | `WorkflowRulesTests.R05_RepeatedAcceptanceIsIdempotentAndCreatesOnlyOneOrder` | ✅ Automatisé (pass) |
| **R06** | Modification après envoi → nouvelle version conservée | `WorkflowRulesTests.R06_NewQuoteVersionSupersedesPreviousVersion` | ✅ Automatisé (pass) |
| **R07** | Transition de commande interdite → refus et état inchangé | `WorkflowRulesTests.R07_InvalidOrderStatusTransitionIsRejected` | ✅ Automatisé (pass) |
| **R08** | Modèle 3D introuvable → image de remplacement visible | `ProductViewerComponent` gère `(error)` et affiche le poster + `product-viewer.component.spec.ts` | ✅ Automatisé (click-only) + secours implémenté |
| **R09** | Sauvegarde et restauration de la base | Commandes documentées dans [MANUAL_AND_INSTALL.md](../MANUAL_AND_INSTALL.md) | ⏳ Vérification manuelle sur PostgreSQL local |
| **R10** | Redémarrage sans Internet | `npm run assets:check` (zéro lien/script externe) + profil `sqlite` hors ligne | ✅ Vérifié (assets locaux) |
| **R11** | Retour au modèle IA précédent | `test_mlops.MlopsPipelineTests.test_r11_publish_and_atomic_rollback_keeps_consistent_version` + `POST /admin/rollback` | ✅ Automatisé (pass) |
| **R12** | Utilisation clavier du parcours demande | Styles `:focus-visible`, libellés explicites, stepper et onglets ARIA | ⏳ Audit clavier / axe-core manuel avant soutenance |

## Suites exécutées

- Backend .NET (`dotnet test SANAA.slnx --no-restore`) : **7 / 7 réussis**.
- Service IA (`python -m unittest discover -s tests -v`) : **11 / 11 réussis**.
- Assets frontend (`npm run assets:check`) : **tous les budgets et contrôles hors ligne réussis**.

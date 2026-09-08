# PIG BONK — Arbre de compétences V1

Intégration dans le projet existant `D:/Unity/Project/PigBonk`.
Accès : Play → AMÉLIORATIONS. Sélectionner un nœud pour lire son effet, puis acheter depuis sa fiche.

L’interface portrait utilise un fond bleu nuit, du turquoise pour les compétences acquises, du corail pour les compétences disponibles et du gris bleu pour les branches verrouillées. Les dix pictogrammes sont dessinés en géométrie vectorielle dans Unity.

| ID | Compétence | Prérequis | Prix | Effet permanent |
|---|---|---|---:|---|
| 0 | Premier bonk | Aucun | 50 | +2 dégâts |
| 1 | Onde de choc | Premier bonk | 100 | +25 % de surface de contact |
| 2 | Second souffle | Premier bonk | 100 | +20 endurance |
| 3 | Point faible | Onde de choc | 160 | +5 points de chance critique |
| 4 | Poigne de fer | Onde de choc | 180 | +3 dégâts |
| 5 | Toute la bande | Second souffle | 150 | +2 cochons au départ, plafond adapté à 7 |
| 6 | Geste précis | Second souffle | 200 | −15 % d’endurance par frappe |
| 7 | Instinct critique | Point faible | 300 | +5 points de chance critique |
| 8 | Tirelire rentable | Poigne de fer | 250 | +20 % de gains sur les cochons |
| 9 | Grande tablée | Toute la bande | 220 | +3 places, plafond de 10 |

Une compétence s’achète une fois. Acheter un nœud déverrouille ses enfants sans les acheter. Les branches s’ouvrent indépendamment : acheter l’une ne ferme pas l’autre.

Les valeurs de l’ancien menu restent dans la sauvegarde et leurs bonus s’ajoutent aux nouvelles compétences. Les achats de l’arbre sont enregistrés dans `skillNodes`, sans changer la clé de sauvegarde. Les identifiants des nœuds sont permanents ; ajouter les futurs nœuds à la suite et étendre le masque de validation.

La surface de contact modifie le rayon du balayage de collision selon la racine carrée du multiplicateur de surface. Elle facilite le contact avec un cochon ; elle ne crée pas de dégâts de zone sur plusieurs cibles.

La réduction de consommation utilise un solde d’endurance fractionnaire. L’affichage est arrondi vers le haut ; la dernière frappe consomme le reliquat puis le marteau est lâché à zéro. Les bonus de gains s’appliquent aux récompenses des cochons, pas au coffre de progression.

La population de départ passe de 5 à 7. Avec Grande tablée, une arrivée toutes les six secondes remplit les places libres jusqu’à 10. Les cochons cassés continuent d’être remplacés pendant la run tant qu’il reste de l’endurance.

Sources : `Assets/PigBonkGame/Runtime/FarmSkills.cs`, `FarmSkillTree.cs`, `FarmRules.cs` et `FarmGame.cs`. Tests : `Assets/PigBonkGame/Editor/FarmSkillChecks.cs`, exécutés par le vérificateur existant. Les tests utilisent une sauvegarde isolée et ne dépensent pas les pièces du joueur.

Sauvegarde avant modification : `PigBonkBackups/Skills-20260906-041907`.

Validation du 6 septembre 2026 : 44 contrôles de compétences, 69 contrôles de jeu et 96 contrôles de rig réussis dans l’éditeur actuel. Tests terminés et mode Play arrêté. Aucun rendu image généré pour cette passe.

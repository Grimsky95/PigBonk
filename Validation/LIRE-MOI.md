# PIG BONK — Marche et frappes continues

Intégré le 6 septembre 2026 dans le projet existant : D:/Unity/Project/PigBonk.

## Jouer
Ouvrir la scène Assets/PigBonkGame/Scenes/PigBonkFarm.unity, lancer Play puis « COMMENCER UNE RUN ».
Maintenir et glisser le joystick pour déplacer la visée pendant les frappes. Sur PC, ZQSD ou WASD fonctionnent aussi.
Les frappes s’enchaînent automatiquement. À zéro endurance, le dernier coup se termine, la main lâche le marteau, celui-ci tombe et rebondit sur la table, puis le bilan apparaît.
« TERMINER LA RUN » termine volontairement après le coup en cours.

## Changements
- Cinq cochons animés indépendamment : jambes articulées, cycle lié à la distance, parcours avec évitement des accessoires, des bords et des voisins.
- Main articulée, levée et descente du marteau, rebonds distincts sur cochon et bois.
- Dernière fraction d’endurance consommée jusqu’à zéro, y compris avec un marteau lourd.
- HP masqués ; rougeur progressive, craquelures et éclats conservés.
- Cadre portrait 9:16, assets et progression du projet conservés.

## Validation dans l’éditeur du projet
Les rapports Continuous-Regression.txt et Rig-Regression.txt correspondent aux sources actuelles.
Les tests de jeu vérifient le joystick pendant les frappes, le déplacement indépendant des cinq cochons, l’endurance et le déroulement de fin de run.
Pour les six marteaux, les sommets réels du modèle sont contrôlés après le lâcher : contact au niveau du plateau et modèle dans le champ de la caméra.
La lecture CPU des meshes de marteaux est activée à l’import, avec un calcul de secours par les limites du mesh.
Les vérifications de jeu utilisent une session sans écriture de sauvegarde. L’éditeur est revenu hors Play et les déclencheurs de test ont été retirés.
Ces contrôles valident le fonctionnement ; le ressenti du mouvement reste à apprécier en jouant.

## Sources et reprise
Les scripts de jeu sont dans Assets/PigBonkGame/Runtime et les outils dans Assets/PigBonkGame/Editor.
Les sources Blender se trouvent dans le dossier de travail Codex, outputs/PigBonk-Animations/PigBonk_AnimationWorkshop.blend.
Sauvegarde antérieure à cette passe : PigBonkBackups/Continuous-20260905-225528/PigBonkGame.
Les anciens dossiers de livraison Codex peuvent contenir une version antérieure : ne pas les recopier sur ce projet.

# PIG BONK — Collection des cochons

Projet existant : D:/Unity/Project/PigBonk. Accès : Play → LES COCHONS.

La collection contient les six espèces existantes et dix nouvelles espèces. Les portraits de collection sont rendus à partir des mêmes modèles Blender que les FBX utilisés en jeu. Les silhouettes indiquent les espèces verrouillées. L’étagère défile verticalement en portrait ; sélectionner un cochon affiche sa description et sa condition de déblocage.

## Progression

Le Classique est disponible au départ. Chaque espèce nécessite 100 cochons cassés de l’espèce précédente. Exemple : 30 Classiques cassés = 30 % vers le Mini. Les simples coups et les frappes sur le bois ne font pas progresser la collection. Un cochon déjà cassé ne peut pas être compté deux fois.

Une nouvelle espèce rejoint immédiatement les tirages aléatoires des prochaines apparitions, y compris pendant la run en cours. Toutes les espèces débloquées ont la même probabilité d’être choisies ; les anciennes restent présentes. La quantité de cochons au départ et le plafond dépendent toujours des compétences.

Les compteurs par espèce sont enregistrés dans `FarmSave.pigKills`, sous la clé de sauvegarde existante. Les anciens records, pièces, marteaux et améliorations sont conservés. Le jeu précédent n’enregistrait pas les destructions par espèce : ces nouveaux compteurs commencent à zéro, sans attribuer artificiellement les anciens kills à une espèce.

## Ordre permanent

| ID | Espèce | Travail de personnage |
|---|---|---|
| 0 | Classique | Tirelire rose existante |
| 1 | Mini | Petit gabarit existant |
| 2 | Costaud | Gabarit renforcé existant |
| 3 | Doré | Version dorée existante |
| 4 | Sentinelle | Blindé repris : casque, visière ajourée, cuirasse enveloppante, lames de taille, épaulières, grèves articulées et cape grenat |
| 5 | Boss | Grand gabarit existant |
| 6 | Arc-en-ciel | Bandes d’émail multicolores, nuages d’oreilles et crinière en rubans |
| 7 | Monsieur Bonk | Veste ajustée, revers, chemise, col, cravate visible, boutons et pochette |
| 8 | Confetti | Costume à pois, collerette plissée, nez rouge, boucles et chapeau à pompon |
| 9 | Shōnen | Tunique de combat, ceinture, bandeau, cape et coiffure sculptée originale |
| 10 | Capitaine Groin | Tricorne bordé, manteau, cache-œil, boucle d’oreille et boucle de ceinture |
| 11 | Cosmo | Combinaison, casque ouvert devant le visage, réserve dorsale, bouteilles, tuyau et console |
| 12 | B0-NK | Châssis segmenté, grilles de refroidissement, articulations, antenne et réacteur |
| 13 | Paladin | Armure dorée, visière, protections articulées, cape royale et bouclier héraldique |
| 14 | Floraison | Corps vert, feuilles courbes nervurées et couronne de fleurs |
| 15 | Dracogroin | Cornes, crête, ailes avec armature, écailles latérales et queue |

Les identifiants sont des clés de sauvegarde : ajouter les futures espèces à la suite sans changer cet ordre.

## Sources et intégration

L’atelier Blender existant `outputs/PigBonk-Animations/PigBonk_AnimationWorkshop.blend` contient les 16 scènes de cochons. Les pièces restent séparées et éditables dans Blender. Le fichier `PigBonk_AnimationWorkshop.before-collection.blend` conserve la version précédente.

Les dix nouveaux FBX et le blindé remanié sont consolidés chacun en un seul mesh skinné à sous-matériaux lors de l’export. Ils utilisent le squelette à 14 os et les animations Walk, Hit, HeavyHit et Idle. Les protections des pattes suivent leurs articulations ; les accessoires du corps suivent Body. Les matériaux des costumes prennent également la rougeur et les craquelures de dégâts.

Les modèles exportés, portraits et manifestes sont dans `outputs/PigBonk-Collection`. Les ressources utilisées par Unity sont dans `Assets/PigBonkGame/Resources/PigBonkGame/Models`, `Portraits` et `CollectionPalette.json`.

Scripts Blender : `author_collection.py` et `render_collection.py`, fournis dans Sources. Le script d’auteur repart de la sauvegarde avant collection pour permettre une régénération sans empiler les accessoires. Le script de rendu produit les portraits de l’interface et contrôle la hauteur des meshes sur huit poses.

Sources Unity : `FarmPigCollection.cs`, `FarmPigMenu.cs`, intégration dans `FarmRules.cs`, `FarmGame.cs`, `FarmRoamer.cs` et `FarmSetup.cs`.

Sauvegarde Unity avant modification : `PigBonkBackups/Collection-20260906-170134`.

## Validation terminée

77 contrôles Collection, 44 contrôles Skills, 79 contrôles Continuous, 246 contrôles Rig réussis dans le projet Unity actuel. Les tests utilisent une session isolée sans écriture de la sauvegarde du joueur. Le mode Play est arrêté.

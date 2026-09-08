# PIG BONK — Direction arcade

La passe arcade modifie les seize espèces du projet Unity existant et leurs portraits de collection.

- Corps plus ronds et moins allongés, avec la même déformation appliquée aux vêtements.
- Groin réduit, yeux agrandis et volontairement dépareillés, petites pupilles décentrées.
- Sourcils adaptés au personnage et petits sourires asymétriques sur plusieurs espèces.
- Couleurs franches et mates ; les armures conservent leur silhouette mais abandonnent les reflets métalliques réalistes.
- Sabots assortis aux bottes pour supprimer les anciennes taches roses visibles dans les chaussures.
- Shader de jeu à larges bandes d’ombre, sans reflet spéculaire dépendant de la caméra. Rougeur et craquelures de dégâts conservées.

Les collisions du corps suivent les nouvelles proportions. Le squelette à 14 os, les animations, les déblocages de collection et les compétences sont conservés.

## Sources

L’atelier Blender existant `outputs/PigBonk-Animations/PigBonk_AnimationWorkshop.blend` contient la version arcade. `PigBonk_AnimationWorkshop.before-arcade.blend` conserve la version antérieure.

`Sources/arcade_pass.py` repart de cette sauvegarde et de `Palette.before-arcade.json` pour une régénération reproductible. Il produit les seize FBX et `ArcadeManifest.json`. `Sources/render_collection.py` génère ensuite les portraits et contrôle les poses dans Blender.

La chaîne complète est : création des tenues → source avant arcade → passe arcade → portraits → import dans le projet existant. Relancer uniquement `author_collection.py` rétablirait les proportions antérieures. Si les tenues sont retouchées, préparer une nouvelle sauvegarde source avant arcade (en conservant l’ancienne) : le script arcade relit explicitement ce fichier source, pas l’atelier courant.

Shader Unity : `Assets/PigBonkGame/Resources/PigBonkGame/CeramicDamage.shader` (nom historique conservé pour les références existantes). Test GPU : `Assets/PigBonkGame/Editor/FarmArcadeChecks.cs`.

Sauvegarde Unity avant cette passe : `PigBonkBackups/Arcade-20260906-173241`.

Validation Unity terminée : 37 contrôles Arcade, 77 contrôles Collection, 44 contrôles Skills, 79 contrôles Continuous, 253 contrôles Rig réussis. Rougeur et craquelures également vérifiées par rendu GPU en mémoire, sans capture enregistrée.

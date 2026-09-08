# PIG BONK — Boutique et déplacements

Projet modifié : `D:\Unity\Project\PigBonk`. Aucun nouveau projet Unity.

Dans la scène actuelle, lancer **Play**, puis ouvrir **BOUTIQUE** dans l’atelier. Le meuble défile verticalement en portrait : marteaux à gauche, décorations à droite. Sélectionner un objet grisé affiche ses caractéristiques et son prix ; le bouton du panneau inférieur permet de l’acheter. Un marteau acheté est équipé immédiatement, et les marteaux possédés peuvent ensuite être rééquipés gratuitement.

Les vignettes présentent les modèles 3D du jeu, avec une version monochrome pour les objets non achetés. Les mentions « ÉQUIPÉ » et « DÉJÀ ACHETÉ » remplacent le prix une fois l’achat effectué. Les caractéristiques des marteaux sont les valeurs **avant** compétences et décorations.

## Marteaux

| Marteau | Prix | Coups/s | Dégâts | Critique | Diamètre d’impact | Endurance/frappe |
|---|---:|---:|---:|---:|---:|---:|
| Bois | Déjà possédé | 2 | 2 | 5 % | 24 cm | 1 |
| Bonk orange | 180 | 2,35 | 4 | 8 % | 31 cm | 1 |
| Acier | 650 | 1,85 | 7 | 6 % | 27 cm | 1 |
| Masse | 1 300 | 1,30 | 20 | 3 % | 44 cm | 3 |
| Or | 1 900 | 2 | 6 | 10 % | 28 cm | 1 |
| À pointes | 2 800 | 1,50 | 30 | 7 % | 38 cm | 3 |

Le marteau en or conserve son multiplicateur de pièces ×1,6. Le diamètre décrit la zone de détection du contact ; le système existant applique la frappe au premier cochon rencontré. La cadence nominale pilote les durées d’animation ; le moment exact du contact varie avec la hauteur du cochon et la fréquence d’image.

## Décorations

| Objet créé dans Unity | Prix | Bonus permanent |
|---|---:|---|
| Trèfle chanceux, pot cannelé et feuilles | 240 | +3 points de chance de critique |
| Réveil Groin-Groin, cadran, groin et deux cloches | 380 | +8 % de vitesse d’attaque |
| Thermos du courage, poignée, bandes et gobelet | 280 | +15 endurance initiale |
| Coffret de fortune, couvercle ouvert et pièces | 450 | +12 % de pièces des cochons |
| Lampe cristal, gemme facettée et monture | 340 | +15 % de surface d’impact |
| Enclume miniature, socle et petit maillet | 300 | +1 dégât |

Les objets achetés sont placés sur les côtés et au fond de la table. Ils deviennent des obstacles pour la navigation. Les bonus se cumulent avec les compétences ; pour une surface d’impact accrue de 15 %, le rayon est multiplié par √1,15.

La sauvegarde existante est conservée : ajout du masque `decorOwned`, nul par défaut pour les anciennes sauvegardes. Aucun remboursement ni réinitialisation des achats antérieurs. Les contrôles d’achat empêchent les doubles débits, les achats sans fonds et les achats pendant une run.

## Déplacements

- Échelle des cochons en partie : **0,60 → 0,45**, soit **−25 %**. Les modèles de collection restent inchangés.
- Vitesse de base de chaque type : ancienne valeur **×1,35**. Cochon classique : **0,40 → 0,54 unité/s**.
- Accélération progressive, orientation amortie, anticipation des autres cochons et des obstacles, glissement le long des contacts.
- Chemins simplifiés par visibilité pour réduire les virages liés à la grille, et recalcul en cas de blocage.
- Cycle de marche synchronisé à la distance parcourue ; transitions adoucies entre marche, repos et réaction au coup.

## Fichiers et vérification

- Scripts de jeu : `Assets/PigBonkGame/Runtime/FarmShopMenu.cs`, `FarmDecor.cs`, `FarmRules.cs`, `FarmGame.cs`, `FarmRoamer.cs`, `FarmNavigation.cs`.
- Prefabs, matériaux et vignettes : `Assets/PigBonkGame/Resources/PigBonkGame/Shop/`.
- Construction des objets et aperçus : `Assets/PigBonkGame/Editor/FarmShopSetup.cs`.
- Tests : `Assets/PigBonkGame/Editor/FarmShopChecks.cs`, lancés par le système de vérification du projet.
- Rapports : `D:\Unity\Project\PigBonk\Validation` ; copie dans le dossier `Validation` joint à ce document après validation.
- Sauvegarde des sources avant modification : `D:\Unity\Project\PigBonk\PigBonkBackups\Shop-20260907-003456`.

Les tests utilisent une session temporaire qui interdit les écritures dans les PlayerPrefs du joueur.

# PIG BONK — Refonte des menus

Projet existant modifié : `D:\Unity\Project\PigBonk`.

Les menus **Compétences**, **Cochons** et **Boutique** partagent désormais une navigation à onglets, un compteur de pièces arrondi, une typographie condensée, un onglet actif souligné et un pied de page « Atelier / Jouer ».

Le format reste portrait 9:16. Palette conservée conformément au choix utilisateur : bleu nuit, menthe, corail et crème, avec bois brun pour le meuble.

- **Collection et boutique** : meuble dessiné dans Unity avec panneaux de bois, profondeur des côtés, dessus des planches, rebords biseautés et ombres. Plaques encadrées avec rivets sous les aperçus. Les pieds et les bases des objets sont alignés sur les étagères à partir de leurs contours opaques.
- **Compétences** : racine en losange, médaillons arrondis, liens fins, pictogrammes existants et halo corail sur les améliorations disponibles. Les améliorations acquises restent identifiées en menthe.
- **Détails à la demande** : l’étagère et l’arbre occupent l’espace principal à l’ouverture. Toucher un objet ou une compétence ouvre son panneau. La croix ferme le panneau pour retrouver la vue d’ensemble.
- **Interactions conservées** : déblocages, prix, achats, équipement, bonus et sauvegarde inchangés. Les onglets passent directement d’un menu à l’autre. « Jouer » lance une run ; « Atelier » revient au menu de départ.

## Sources

- `Assets/PigBonkGame/Runtime/FarmMenuUI.cs` : palette, composants communs, médaillons, meuble et cadres.
- `Assets/PigBonkGame/Runtime/FarmPigMenu.cs` : collection.
- `Assets/PigBonkGame/Runtime/FarmSkillTree.cs` : arbre et icônes vectorielles.
- `Assets/PigBonkGame/Runtime/FarmShopMenu.cs` : boutique.
- `Assets/PigBonkGame/Resources/PigBonkGame/MenuArtBounds.json` : hauteur du contour opaque de chaque aperçu, à régénérer si les portraits ou vignettes sont remplacés. Script de génération : `work/ui-refresh/art_bounds.py` dans l’espace de travail Codex.
- `Assets/PigBonkGame/Resources/PigBonkGame/Fonts/` : Barlow Condensed SemiBold et licence OFL. Source : [Google Fonts](https://github.com/google/fonts/tree/main/ofl/barlowcondensed).

## Vérification

Compilation et tests exécutés dans l’éditeur Unity du projet actuel. Le contrôle des menus vérifie la police intégrée, les onglets, les cibles de clic, le contenu des étagères, l’accès aux dernières rangées et la hauteur des textes. Les vérifications existantes de boutique, collection, compétences et gameplay ont également été exécutées.

Les tests utilisent une sauvegarde temporaire sans écriture dans les PlayerPrefs du joueur. Les captures de contrôle restent internes à `Validation`, sans image jointe au compte rendu utilisateur.

Rapports texte dans `D:\Unity\Project\PigBonk\Validation`, copiés dans le dossier `Validation` joint à ce document. Sauvegarde des anciens scripts de menu : `D:\Unity\Project\PigBonk\PigBonkBackups\UI-20260907`.

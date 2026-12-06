# Rob Run Booster

Application Windows (C# / WPF, .NET 8) pour préparer le PC avant de lancer Rob Run :

- **Tableau de bord** : GPU, processeur, RAM, disque, réseau et système en direct.
- **Boost FPS** : 3 profils (Potato, Équilibré, Qualité).
- **Couleurs** : saturation, gamma, luminosité, contraste.
- **Crosshair** : croix, point ou cercle au centre de l'écran.

## Obtenir le .exe sans rien installer

1. Envoie tous ces fichiers dans ton dépôt GitHub (Add file > Upload files).
2. Va dans l'onglet **Actions** : « Construire l'application » démarre tout seul (2 à 4 minutes).
3. Ouvre l'exécution terminée, descends jusqu'à **Artifacts** et télécharge **RobRunBooster**.
4. Dézippe et lance `RobRunBooster.exe` (Windows demandera les droits administrateur).

## Limites

- La saturation et le crosshair marchent en mode fenêtré sans bordure, pas en plein écran exclusif.
- La vibrance n'est pas disponible (elle dépend des pilotes NVIDIA/AMD).
- Certaines températures peuvent s'afficher « — » selon le matériel.

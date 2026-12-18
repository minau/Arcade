# Guide de travail · Arcade

Projet Unity mobile à la racine du dépôt. Lire [README.md](README.md), [ARCHITECTURE.md](ARCHITECTURE.md) et [ROADMAP.md](ROADMAP.md).

## Périmètre

- La V0 et la V1 ont été validées sur iPhone par l’utilisateur. La V2 active le Basketball solo et local à tour de rôle. La V3 active le Flipper Neon Galaxy. Préserver la salle, les trois jeux, les statistiques et le comportement audio iOS. La V3.1 est validée sur iPhone par l’utilisateur. La V4 ajoute une salle partagée et le duel Air Hockey en Wi-Fi. Attendre sa validation sur deux iPhone avant de poursuivre.
- Garder hors périmètre les autres jeux fonctionnels, machines supplémentaires, comptes, jeu à distance, backend, tickets, boutique, achats, publicités, classements et tournois.
- Lire les guides [Air Hockey](Documentation/AirHockey.md), [Basketball](Documentation/Basketball.md) et [Flipper](Documentation/Pinball.md), ainsi que la [vision produit](Documentation/ProductVision.md). Conserver les exports Xcode précédents, l’identifiant iOS `com.guillaumeminault.arcade` et la signature automatique de la V1. Utiliser un dossier d’export séparé. Aucun commit sans autorisation.
- N’ajouter aucun asset ou service payant. Documenter les droits si une ressource externe est introduite.

## Conventions

- Utiliser Unity **6000.7.1f1** tel que fixé dans `ProjectSettings/ProjectVersion.txt`, C#, URP et le nouvel Input System. Conserver la compatibilité iOS et Android.
- Placer le code sous `Assets/Arcade`. Règles et cycle de vie dans `Core` sans UnityEngine. Composants et présentation dans `Arcade.Runtime`. Générateurs dans `Arcade.Editor`. Respecter les asmdef et asmref. Utiliser quatre espaces, PascalCase pour les types et méthodes, camelCase pour les paramètres et champs privés.
- Centraliser les textes dans `Shared/Copy.cs` et les messages du réseau dans `Multiplayer/LanText.cs`. Garder les identifiants de machines stables. Éviter les allocations par image. Préférer des meshes groupés et des matériaux partagés. Préserver les pièces réutilisables du plateau.
- Ne pas modifier le YAML à la main. Utiliser les API Unity Editor et le menu **Tools > Arcade > Generate Arcade Room**. Vérifier le diff avant de reconstruire. Toute retouche manuelle dans `Generated` est susceptible d’être remplacée après confirmation.
- Versionner le code, la scène, les définitions, prefabs, meshes, matériaux et leurs `.meta`. Conserver les réglages et le verrou de paquets. Exclure les caches, journaux, exports et fichiers IDE. Préserver les modifications de l’utilisateur.
- `Arcade.AirHockey` contient le code du jeu. Garder la simulation en pas fixe, les sources de commandes interchangeables et la présentation séparée. Les modèles de la salle sont réutilisés par le générateur du jeu.
- La commande **Tools > Arcade > Generate Air Hockey** conserve `Settings.asset`. La reconstruction batch demande `-replaceHockey`. Ne pas modifier le contenu généré pour régler le gameplay.
- `Arcade.Basketball` utilise une scène PhysX locale à pas fixe et résout les tirs dans leur ordre de départ. Conserver les sauvegardes des autres jeux. **Tools > Arcade > Generate Basketball** conserve les réglages. Le remplacement batch exige `-replaceBasketball`.
- `Arcade.Pinball` sépare le solveur à pas fixe, les règles et le thème. Garder les identifiants des apparences, la clé de sauvegarde et le résultat unique par partie terminée. **Tools > Arcade > Generate Pinball** conserve les réglages et le thème. Le remplacement batch exige `-replacePinball`.

- Respecter le [protocole V4](Documentation/Multiplayer.md). Garder les dépendances NGO et Transport dans l’adaptateur `UnityLanLink`. Préserver l’autorité de l’hôte, les pas fixes à 120 Hz, les contrôles de version et les clés de sauvegarde. Incrémenter la version du protocole en cas de rupture de compatibilité. Ne pas ajouter de service cloud.

## Validation

- Rejouer les deux scénarios Mac du guide réseau à chaque modification du protocole. Vérifier les clés Bonjour du nouvel export iOS et séparer les résultats Mac des mesures sur téléphone.

- La scène de lancement est `Assets/Arcade/Generated/ArcadeRoom.unity`. Lancer les deux suites décrites dans le README. Les tests de génération utilisent un dossier éphémère, les tests PlayMode utilisent de vrais événements Input System simulés.
- Si l’éditeur verrouille le projet, copier `Assets`, `Packages` et `ProjectSettings` dans un dossier temporaire. Ne pas supprimer le verrou. L’option batch `-replaceArcade` est réservée à une reconstruction intentionnelle.
- Pour toute évolution visuelle, exécuter `Arcade.Editor.RoomPreview.Batch`, `Arcade.Editor.HockeyPreview.Batch`, `Arcade.Editor.PinballPreview.Batch` et `Arcade.Editor.BasketballPreview.Batch` (sans `-quit` pour ce dernier) avec rendu graphique et inspecter les PNG. Examiner les logs pour détecter les erreurs de shader même si Unity renvoie 0. Actualiser les aperçus documentaires si le rendu change.
- Vérifier les marges iOS, les gestes et le budget de 16,7 ms par image sur appareil dès que possible. Distinguer les tests réellement exécutés, les rendus simulés et les vérifications matérielles restantes dans le bilan.

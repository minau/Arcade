# Guide de travail · Arcade

Projet Unity mobile à la racine du dépôt. Lire [README.md](README.md), [ARCHITECTURE.md](ARCHITECTURE.md) et [ROADMAP.md](ROADMAP.md).

## Périmètre

- La V0 est validée sur iPhone. La V1 active uniquement Air Hockey, en solo et à deux sur un appareil. La salle validée conserve ses trois machines et sa direction artistique. Ne pas commencer la V2 Basketball avant validation explicite de la V1.
- Garder hors périmètre les autres jeux fonctionnels, machines supplémentaires, comptes, réseau, backend, tickets, boutique, achats, publicités, classements et tournois.
- Lire [le guide du jeu](Documentation/AirHockey.md). Conserver le projet Xcode V0, son Bundle Identifier et son équipe de signature. Utiliser un dossier d’export séparé. Aucun commit sans autorisation.
- N’ajouter aucun asset ou service payant. Documenter les droits si une ressource externe est introduite.

## Conventions

- Utiliser Unity **6000.7.1f1** tel que fixé dans `ProjectSettings/ProjectVersion.txt`, C#, URP et le nouvel Input System. Conserver la compatibilité iOS et Android.
- Placer le code sous `Assets/Arcade`. Règles et cycle de vie dans `Core` sans UnityEngine. Composants et présentation dans `Arcade.Runtime`. Générateurs dans `Arcade.Editor`. Respecter les asmdef et asmref. Utiliser quatre espaces, PascalCase pour les types et méthodes, camelCase pour les paramètres et champs privés.
- Centraliser les textes dans `Shared/Copy.cs`. Garder les identifiants de machines stables. Éviter les allocations par image. Préférer des meshes groupés et des matériaux partagés. Préserver les pièces réutilisables du plateau.
- Ne pas modifier le YAML à la main. Utiliser les API Unity Editor et le menu **Tools > Arcade > Generate Arcade Room**. Vérifier le diff avant de reconstruire. Toute retouche manuelle dans `Generated` est susceptible d’être remplacée après confirmation.
- Versionner le code, la scène, les définitions, prefabs, meshes, matériaux et leurs `.meta`. Conserver les réglages et le verrou de paquets. Exclure les caches, journaux, exports et fichiers IDE. Préserver les modifications de l’utilisateur.
- `Arcade.AirHockey` contient le code du jeu. Garder la simulation en pas fixe, les sources de commandes interchangeables et la présentation séparée. Les modèles de la salle sont réutilisés par le générateur du jeu.
- La commande **Tools > Arcade > Generate Air Hockey** conserve `Settings.asset`. La reconstruction batch demande `-replaceHockey`. Ne pas modifier le contenu généré pour régler le gameplay.

## Validation

- La scène de lancement est `Assets/Arcade/Generated/ArcadeRoom.unity`. Lancer les deux suites décrites dans le README. Les tests de génération utilisent un dossier éphémère, les tests PlayMode utilisent de vrais événements Input System simulés.
- Si l’éditeur verrouille le projet, copier `Assets`, `Packages` et `ProjectSettings` dans un dossier temporaire. Ne pas supprimer le verrou. L’option batch `-replaceArcade` est réservée à une reconstruction intentionnelle.
- Pour toute évolution visuelle, exécuter `Arcade.Editor.RoomPreview.Batch` et `Arcade.Editor.HockeyPreview.Batch` avec rendu graphique et inspecter les PNG. Examiner les logs pour détecter les erreurs de shader même si Unity renvoie 0. Actualiser les aperçus documentaires si le rendu change.
- Vérifier les marges iOS, les gestes et le budget de 16,7 ms par image sur appareil dès que possible. Distinguer les tests réellement exécutés, les rendus simulés et les vérifications matérielles restantes dans le bilan.

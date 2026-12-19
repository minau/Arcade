# Arcade · V5.3

**[Sausage Slide](Documentation/SausageSlide.md)** est le cinquième jeu. Piloter la luge de [Moka](Documentation/Moka.md), la mascotte d’Arcade, sur une montagne générée à chaque descente. Ce jeu solo reste accessible sans réseau.

[La borne](Documentation/Previews/SausageSlide.png) · [Menu](Documentation/Previews/Slide/Menu.png) · [Moka](Documentation/Previews/Moka/Smile.png) · [Biscuits](Documentation/Previews/Slide/Biscuits.png) · [Saut](Documentation/Previews/Slide/Jump.png) · [Essais V5.3](Documentation/SausageSlide-Tests-V5.3.md)

Jeu mobile 3D en portrait. L’Air Hockey, le Basketball, le Flipper **Neon Galaxy** et **Neon Reflex** se jouent en solo ou en duel sur deux appareils reliés au même réseau local. L’Air Hockey et le Basketball proposent aussi un mode à deux sur le même appareil.

[Salle](Documentation/Previews/Portrait.png) · [Fiche Air Hockey](Documentation/Previews/AirHockey.png) · [Menu](Documentation/Previews/AirHockey/Menu.png) · [Partie](Documentation/Previews/AirHockey/Playing.png) · [Deux joueurs](Documentation/Previews/AirHockey/Local.png) · [Statistiques](Documentation/Previews/AirHockey/Statistics.png)

[Fiche Basketball](Documentation/Previews/Basketball/Machine.png) · [Menu Basketball](Documentation/Previews/Basketball/Menu.png) · [Tir](Documentation/Previews/Basketball/Flight.png) · [Swish](Documentation/Previews/Basketball/Swish.png) · [Duel](Documentation/Previews/Basketball/Local.png)

[Fiche Flipper](Documentation/Previews/Pinball/Machine.png) · [Plateau](Documentation/Previews/Pinball/Table.png) · [Combo](Documentation/Previews/Pinball/Combo.png) · [Mission](Documentation/Previews/Pinball/Mission.png) · [Record](Documentation/Previews/Pinball/Record.png)

[Neon Reflex](Documentation/NeonReflex.md) · [Borne](Documentation/Previews/NeonReflex.png) · [Choix du mode](Documentation/Previews/Reflex/Menu.png) · [Survie sur tablette](Documentation/Previews/Reflex/Survival.png)

[Bilan V3.1](Documentation/Gameplay-V3.1.md) · [Vidéo Contre-la-montre](Documentation/Previews/Gameplay/Basketball.mp4) · [Vidéo Série infinie](Documentation/Previews/Gameplay/Streak.mp4) · [Vidéo Flipper](Documentation/Previews/Gameplay/Pinball.mp4)

Ces images proviennent de rendus Unity sur Mac avec le profil Mobile et des marges d’écran simulées.

## Lancer le projet

1. Installer **Unity 6000.7.1f1** dans Unity Hub. La révision utilisée est `d6f3d73be958`, inscrite dans `ProjectSettings/ProjectVersion.txt`.
2. Dans Hub, ajouter le dossier qui contient `Assets`, `Packages` et `ProjectSettings`. Laisser Unity importer le projet. Un premier téléchargement des paquets Unity peut être nécessaire sur un poste neuf.
3. Ouvrir [ArcadeRoom.unity](Assets/Arcade/Generated/ArcadeRoom.unity). Dans **Game**, choisir un rapport portrait, par exemple 390 × 844 ou 375 × 667, puis appuyer sur **Play**. La scène est déjà générée. Le HUD se construit à l’entrée en mode Play.

La salle est la première scène du build. La scène d’exemple d’origine reste disponible. Si Unity avait gardé cette dernière ouverte, sélectionner explicitement `ArcadeRoom`. Les trois jeux restent disponibles hors connexion. Seul le mode Wi-Fi utilise le réseau local. Aucun compte ni accès à Internet requis pour jouer.

## Jouer sur deux appareils

Installer la **V5.3 sur les deux appareils**. Le protocole 7 partage la salle à cinq bornes. Les quatre duels existants restent disponibles. Quitter la salle partagée pour lancer Sausage Slide. Les versions qui utilisent un protocole antérieur ne sont pas compatibles.

1. Dans la salle, ouvrir **Multijoueur**, choisir son pseudo puis **Héberger une salle**. Autoriser le réseau local.
2. Sur l’autre appareil, ouvrir **Multijoueur > Rejoindre une salle**. Entre iPhone et iPad, choisir la ligne **Proximité Apple** en laissant Wi-Fi et Bluetooth activés. La ligne IPv4 et la saisie manuelle restent disponibles quand le Wi-Fi autorise les échanges directs.
3. L’hôte choisit la machine puis **Inviter**. Au Basketball, choisir [Contre-la-montre ou Série infinie](Documentation/Previews/NetworkModes.png). Sur Neon Reflex, choisir **Contre-la-montre** ou **Survie**. L’invité accepte ou refuse.
4. À l’Air Hockey, chacun défend le bas de son écran. Au [Basketball](Documentation/Previews/Basketball/Duel.png) et au [Flipper](Documentation/Previews/Pinball/Duel.png), chacun joue en même temps sur son appareil et voit évoluer les deux scores. Le score le plus élevé gagne, avec égalité possible. Sur Neon Reflex les deux grilles suivent la même séquence. En Survie, le temps de jeu prime sur le score.
5. Les deux joueurs peuvent mettre en pause. **Rejouer** nécessite les deux votes. **Retour à la salle** ramène les deux joueurs dans la salle partagée. **Quitter** dans la salle coupe la liaison.

**Diagnostic réseau** permet de copier le journal local. Dans **Rejoindre une salle**, saisir l’IPv4 de l’hôte puis ouvrir le diagnostic et toucher **Tester UDP**. Ce test indépendant vérifie le chemin IPv4 vers l’hôte en attente. Voir le [bilan sur appareils physiques](Documentation/Multiplayer-V4.0.1.md).

[Menu Multijoueur](Documentation/Previews/Multiplayer.png) · [Guide réseau V5.0, tests sur Mac et vérifications sur deux iPhone](Documentation/Multiplayer.md)

## Jouer à l’Air Hockey sur un seul appareil

Depuis la salle, toucher la table puis **Jouer**. Choisir **Solo** et une difficulté ou **Deux joueurs**. Le premier à sept buts gagne. Le joueur cyan défend le bas. À deux, le joueur rose se place en face. Glisser sur sa moitié pour déplacer le maillet. Dans l’éditeur, cliquer et glisser avec la souris. **Pause** donne accès à la reprise, au redémarrage et à la sortie.

La [scène du jeu](Assets/Arcade/MiniGames/AirHockey/Generated/AirHockey.unity) s’ouvre aussi directement. Le [guide Air Hockey](Documentation/AirHockey.md) détaille les contrôles, l’équilibrage, les statistiques et les tests.

## Jouer au Basketball

Toucher la borne puis **Jouer**. Choisir **Solo** ou **Deux joueurs**, puis un défi. Faire glisser le doigt vers le panier depuis le bas de l’écran, puis relâcher. Utiliser le bouton gauche de la souris dans Unity. Le premier entraînement est libre. **Commencer** ouvre le défi choisi. **Comment jouer** permet de le refaire depuis le menu.

- **Contre-la-montre**. Marquer en 60 secondes sur un panier mobile. Plusieurs ballons peuvent être en vol. Un panier vaut 2 points, un Swish 3. La dernière tranche de dix secondes ajoute 1 point avant multiplication.
- **Série infinie**. Réussir un maximum de tirs de suite. Chaque panier vaut une unité. Le panier commence à bouger après dix réussites. La première erreur termine la manche.

À deux, se passer le téléphone entre les manches. Les deux défis ont chacun un record en solo et un record en duel.

La [scène Basketball](Assets/Arcade/MiniGames/Basketball/Generated/Basketball.unity) est prête. Le [guide Basketball](Documentation/Basketball.md) décrit les tirs, les contrôles, les réglages, les tests et la compilation.

## Jouer au Flipper

Dans la salle, toucher **Flipper** puis **Règles** ou **Jouer**. Maintenir à droite ou tirer le doigt vers le bas pour armer le lanceur. Relâcher pour lancer. En jeu, maintenir chaque moitié d’écran pour lever le batteur correspondant. Les deux fonctionnent ensemble. Sur Mac, utiliser **Espace**, les flèches gauche et droite, puis **Échap** pour la pause.

Éviter les couloirs signalés par des chevrons rouges de chaque côté des batteurs. Terminer une mission pour augmenter le multiplicateur et enchaîner les impacts pour un bonus de combo. La [scène Pinball](Assets/Arcade/MiniGames/Pinball/Generated/Pinball.unity) fonctionne aussi directement. Le [bilan V3](Documentation/Pinball.md) regroupe règles, réglages, captures, mesures et essais sur appareil à effectuer.

## Jouer à Neon Reflex

Choisir **Contre-la-montre** pour marquer en 30 secondes ou **Survie** pour tenir avec trois vies. Toucher la mire cyan (+100) et l’étoile dorée (+300) avant leur extinction. Éviter la croix rose. Le multiplicateur augmente tous les trois succès jusqu’à ×5. Une erreur ou une cible manquée casse la série. En Survie, elle coûte aussi une vie.

## Jouer à Sausage Slide

Toucher la nouvelle borne entre le Flipper et le panier de basket, puis **Jouer** et **Dévaler la piste**. Déplacer le doigt à gauche ou à droite pour doser la direction. Relâcher pour stabiliser la luge. Un geste suffit pour engager un virage, sans aucun changement de voie imposé. Sur ordinateur, glisser avec la souris ou utiliser les touches fléchées.

Démarrer à 65 km/h et prendre le premier virage avant la congère. Viser **chaque tremplin** pour franchir le [ravin](Documentation/Previews/Slide/Jump.png). Quand l’écharpe accroche le [télésiège](Documentation/Previews/Slide/Chairlift.png), viser l’anneau vert à gauche, [au centre](Documentation/Previews/Slide/CenterLane.png) ou à droite. Sur la piste, **glisser vers le bas** pour passer sous une [branche](Documentation/Previews/Slide/Branch.png). Au clavier, utiliser la flèche bas.

La mire rouge annonce une [boule de neige](Documentation/Previews/Slide/Snowball.png). Sur la piste, s’écarter ou se baisser. Sur le câble, choisir la voie libre entre les sapins et le tir. Sur un bord enneigé, relâcher la direction pendant le tête-à-queue et revenir vers le centre. Un bord jaune et noir signale un ravin.

Les biscuits invitent à faire des détours. Chaque os rapporte 100 points, une rangée complète de trois ou quatre ajoute 200 points. L’os turquoise augmente la vitesse pendant quatre secondes. Le violet double les points pendant six secondes. La pause permet de reprendre, de recommencer ou de retourner à la salle. Les [réglages et les règles de score](Documentation/SausageSlide.md) donnent le détail des bonus.

## Explorer

| Action | Téléphone | Éditeur |
| --- | --- | --- |
| Déplacer la vue | Glisser un doigt | Glisser avec le bouton gauche |
| Zoomer ou dézoomer | Écarter ou rapprocher deux doigts | Molette |
| Voir une machine | Toucher la machine | Cliquer dessus |
| Quitter la fiche | Retour | Retour ou Échap |
| Réinitialiser la vue | Recentrer | Recentrer ou Échap |

La fiche verrouille le cadrage. Les paramètres sont accessibles par la roue dentée. Les trois volumes s’appliquent en direct. **Terminé** enregistre les préférences locales. Le passage en arrière-plan et la fermeture déclenchent aussi une sauvegarde.

## Reconstruire la salle

Utiliser **Tools > Arcade > Generate Arcade Room** en dehors du mode Play. Le générateur demande confirmation avant de remplacer les fichiers existants, puis propose de sauvegarder les scènes ouvertes. Il recrée le contenu sous `Assets/Arcade/Generated`, place la salle en tête des scènes de build et règle l’orientation sur Portrait.

Conserver les modifications durables dans les sources du générateur ou dans des variantes hors de `Generated`. Une reconstruction confirmée peut remplacer une retouche effectuée directement sur une scène, une définition ou un prefab généré. Les identifiants des assets existants sont conservés par chemin. Les identifiants locaux des objets de scène peuvent évoluer.

## Reconstruire l’Air Hockey

La commande **Tools > Arcade > Generate Air Hockey** reconstruit uniquement la scène et les modèles jouables, active la fiche et inscrit la scène dans le build. Elle conserve le fichier de réglages `Assets/Arcade/MiniGames/AirHockey/Settings.asset`. Si les deux dossiers générés sont absents, générer la salle avant la table. Le projet livré contient déjà les six scènes Arcade.

## Reconstruire le Basketball

Hors du mode Play, utiliser **Tools > Arcade > Generate Basketball** pour reconstruire les meshes et la scène du jeu. La commande demande confirmation, conserve les [réglages](Assets/Arcade/MiniGames/Basketball/Settings.asset) et inscrit la scène une seule fois dans la liste de build. La génération de la salle fournit le modèle de ballon.

## Reconstruire le Flipper

**Tools > Arcade > Generate Pinball** actualise la scène, le fronton, les modèles et la fiche. Les [réglages](Assets/Arcade/MiniGames/Pinball/Settings.asset) et les références d’habillage existantes du [thème](Assets/Arcade/MiniGames/Pinball/NeonGalaxy.asset) sont conservés. Générer la salle en premier sur un projet dépourvu de fichiers générés.

## Reconstruire Neon Reflex

**Tools > Arcade > Generate Neon Reflex** actualise la borne dans la salle, la scène de jeu et la liste de build. Les [réglages](Assets/Arcade/MiniGames/NeonReflex/Settings.asset) sont conservés. Le [guide V4.2](Documentation/NeonReflex.md) présente les règles, les sauvegardes et les contrôles sur appareil.

## Reconstruire Sausage Slide

**Tools > Arcade > Generate Sausage Slide** reconstruit uniquement la borne et sa scène de jeu. Le prefab partagé de Moka et les [réglages de glisse](Assets/Arcade/MiniGames/SausageSlide/Settings.asset) existants sont conservés. Pour reconstruire le modèle lui-même, voir le [guide de la mascotte](Documentation/Moka.md).

## Vérifier

Dans **Window > General > Test Runner**, lancer `Arcade.Tests` en EditMode puis `Arcade.PlayTests` en PlayMode. Sauvegarder la scène active avant ces vérifications. Le test de génération crée un dossier temporaire unique et le supprime après usage. Les tests PlayMode chargent la scène de build et simulent les périphériques via l’Input System.

Pour exécuter les mêmes vérifications dans un terminal macOS, fermer l’éditeur pour ce dossier ou travailler dans une copie séparée, à la racine du projet. Les commandes de test doivent laisser le Test Runner décider du moment de la fermeture.

```sh
UNITY="/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity"
mkdir -p Logs
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode \
  -assemblyNames Arcade.Tests -testResults "$PWD/Logs/edit.xml" -logFile "$PWD/Logs/edit.log"
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -assemblyNames Arcade.PlayTests -testResults "$PWD/Logs/play.xml" -logFile "$PWD/Logs/play.log"
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.RoomPreview.Batch \
  -logFile "$PWD/Logs/preview.log" -quit
```

La commande de rendu nécessite un périphérique graphique et produit des PNG dans `Logs/Previews`. Le rendu de contrôle utilise un Canvas rattaché à la caméra pour inclure le HUD dans la texture. En jeu, le Canvas est en superposition. Vérifier également l’absence de `Shader error` dans le journal.

Pour reconstruire en batch, la commande suivante **autorise explicitement le remplacement** des fichiers générés. Lancer cette opération sur une copie de travail où les retouches ont été sauvegardées.

```sh
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.RoomGenerator.Batch \
  -replaceArcade -logFile "$PWD/Logs/generate.log" -quit
```

Sans `-replaceArcade`, la commande s’arrête si le dossier de sortie existe déjà.

## Compiler pour iOS

1. Ajouter **iOS Build Support** à cette version de Unity et installer Xcode avec le SDK iOS.
2. Dans **File > Build Profiles**, créer ou sélectionner un profil iOS, basculer dessus et vérifier que `ArcadeRoom` est cochée en première position. Garder Portrait, Metal et le niveau de qualité Mobile.
3. Vérifier que la liste inclut aussi `AirHockey`, `Basketball`, `Pinball`, `NeonReflex` et `SausageSlide`. Le projet Unity conserve `com.guillaumeminault.arcade`, la signature automatique de la V1 et iOS 16.0 minimum. Pour chaque export, utiliser un nouveau dossier sous `Builds`. L’export local de la V5.3 se trouve dans `Builds/iOS-V5.3/Unity-iPhone.xcodeproj`. Conserver les exports précédents.
4. Dans Xcode, sélectionner l’équipe de signature, choisir l’iPhone et lancer le projet. Le fichier `Assets/Plugins/iOS/ArcadeHaptics.mm` utilise UIKit.
5. Contrôler les marges autour de l’encoche et de l’indicateur d’accueil, les gestes rapides, les retours haptiques, la reprise après interruption et la restauration des volumes. Mesurer les temps CPU et GPU sur l’appareil avec le Profiler. L’objectif de 60 images/s correspond à environ 16,7 ms par image.

Pour Android, installer Android Build Support et ses outils, utiliser le profil Mobile et tester les vibrations sur appareil. Aucun service externe ne participe à la navigation.

Voir [la vision produit](Documentation/ProductVision.md), [l’architecture](ARCHITECTURE.md), [les conventions](AGENTS.md) et [la feuille de route](ROADMAP.md).

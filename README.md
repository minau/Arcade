# Arcade · V2

Jeu mobile 3D hors ligne en portrait. L’Air Hockey et le Basketball se jouent en solo ou à deux sur le même appareil. Le Flipper reste en démonstration.

[Salle](Documentation/Previews/Portrait.png) · [Fiche Air Hockey](Documentation/Previews/AirHockey.png) · [Menu](Documentation/Previews/AirHockey/Menu.png) · [Partie](Documentation/Previews/AirHockey/Playing.png) · [Deux joueurs](Documentation/Previews/AirHockey/Local.png) · [Statistiques](Documentation/Previews/AirHockey/Statistics.png)

[Fiche Basketball](Documentation/Previews/Basketball/Machine.png) · [Menu Basketball](Documentation/Previews/Basketball/Menu.png) · [Tir](Documentation/Previews/Basketball/Flight.png) · [Swish](Documentation/Previews/Basketball/Swish.png) · [Duel](Documentation/Previews/Basketball/Local.png)

Ces images proviennent de rendus Unity sur Mac avec le profil Mobile et des marges d’écran simulées.

## Lancer le projet

1. Installer **Unity 6000.7.1f1** dans Unity Hub. La révision utilisée est `d6f3d73be958`, inscrite dans `ProjectSettings/ProjectVersion.txt`.
2. Dans Hub, ajouter le dossier qui contient `Assets`, `Packages` et `ProjectSettings`. Laisser Unity importer le projet. Un premier téléchargement des paquets Unity peut être nécessaire sur un poste neuf.
3. Ouvrir [ArcadeRoom.unity](Assets/Arcade/Generated/ArcadeRoom.unity). Dans **Game**, choisir un rapport portrait, par exemple 390 × 844 ou 375 × 667, puis appuyer sur **Play**. La scène est déjà générée. Le HUD se construit à l’entrée en mode Play.

La salle est la première scène du build. La scène d’exemple d’origine reste disponible. Si Unity avait gardé cette dernière ouverte, sélectionner explicitement `ArcadeRoom`. L’application ne requiert ni compte, ni réseau, ni téléchargement d’assets.

## Jouer à l’Air Hockey

Depuis la salle, toucher la table puis **Jouer**. Choisir **Solo** et une difficulté ou **Deux joueurs**. Le premier à sept buts gagne. Le joueur cyan défend le bas. À deux, le joueur rose se place en face. Glisser sur sa moitié pour déplacer le maillet. Dans l’éditeur, cliquer et glisser avec la souris. **Pause** donne accès à la reprise, au redémarrage et à la sortie.

La [scène du jeu](Assets/Arcade/MiniGames/AirHockey/Generated/AirHockey.unity) s’ouvre aussi directement. Le [guide Air Hockey](Documentation/AirHockey.md) détaille les contrôles, l’équilibrage, les statistiques et les tests.

## Jouer au Basketball

Toucher la borne, choisir **Jouer**, un mode et une difficulté. Faire glisser le doigt vers le panier depuis le bas de l’écran, puis relâcher. Utiliser le bouton gauche de la souris dans Unity. Le premier entraînement est libre. **Commencer** le termine immédiatement et lance le décompte. **Comment jouer** permet de le refaire depuis le menu.

En solo, battre son record en 60 secondes. À deux, se passer le téléphone entre les manches. Les tirs sont comptés dans leur ordre de départ. Un tir réussi vaut 2 points, un Swish 3, avec un bonus de 1 point pendant les dix dernières secondes, avant application du multiplicateur.

La [scène Basketball](Assets/Arcade/MiniGames/Basketball/Generated/Basketball.unity) est prête. Le [guide Basketball](Documentation/Basketball.md) décrit les tirs, les contrôles, les réglages, les tests et la compilation.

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

La commande **Tools > Arcade > Generate Air Hockey** reconstruit uniquement la scène et les modèles jouables, active la fiche et inscrit la scène dans le build. Elle conserve le fichier de réglages `Assets/Arcade/MiniGames/AirHockey/Settings.asset`. Si les deux dossiers générés sont absents, générer la salle avant la table. Le projet livré contient déjà les trois scènes Arcade.

## Reconstruire le Basketball

Hors du mode Play, utiliser **Tools > Arcade > Generate Basketball** pour reconstruire les meshes et la scène du jeu. La commande demande confirmation, conserve les [réglages](Assets/Arcade/MiniGames/Basketball/Settings.asset) et inscrit la scène une seule fois dans la liste de build. La génération de la salle fournit le modèle de ballon.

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
3. Vérifier que la liste inclut aussi `AirHockey` et `Basketball`. Le projet Unity utilise désormais `com.guillaumeminault.arcade`, la signature automatique de la V1 et iOS 16.0 minimum. Pour chaque export, utiliser un nouveau dossier sous `Builds`. L’export local de la V2 se trouve dans `Builds/iOS-V2/Unity-iPhone.xcodeproj`.
4. Dans Xcode, sélectionner l’équipe de signature, choisir l’iPhone et lancer le projet. Le fichier `Assets/Plugins/iOS/ArcadeHaptics.mm` utilise UIKit.
5. Contrôler les marges autour de l’encoche et de l’indicateur d’accueil, les gestes rapides, les retours haptiques, la reprise après interruption et la restauration des volumes. Mesurer les temps CPU et GPU sur l’appareil avec le Profiler. L’objectif de 60 images/s correspond à environ 16,7 ms par image.

Pour Android, installer Android Build Support et ses outils, utiliser le profil Mobile et tester les vibrations sur appareil. Aucun service externe ne participe à la navigation.

Voir [l’architecture](ARCHITECTURE.md), [les conventions](AGENTS.md) et [la feuille de route](ROADMAP.md).

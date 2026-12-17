# Arcade · V0

Salle d’arcade 3D hors ligne pour écran portrait. On peut explorer la pièce, inspecter trois machines et régler le son et les vibrations. Les parties restent désactivées. La V1 attend la validation de cette salle.

[Vue générale](Documentation/Previews/Portrait.png) · [Air Hockey](Documentation/Previews/AirHockey.png) · [Basketball](Documentation/Previews/Basketball.png) · [Flipper](Documentation/Previews/Pinball.png) · [Paramètres](Documentation/Previews/Settings.png)

Ces images proviennent de rendus Unity sur Mac avec le profil Mobile et des marges d’écran simulées.

## Lancer le projet

1. Installer **Unity 6000.7.1f1** dans Unity Hub. La révision utilisée est `d6f3d73be958`, inscrite dans `ProjectSettings/ProjectVersion.txt`.
2. Dans Hub, ajouter le dossier qui contient `Assets`, `Packages` et `ProjectSettings`. Laisser Unity importer le projet. Un premier téléchargement des paquets Unity peut être nécessaire sur un poste neuf.
3. Ouvrir [ArcadeRoom.unity](Assets/Arcade/Generated/ArcadeRoom.unity). Dans **Game**, choisir un rapport portrait, par exemple 390 × 844 ou 375 × 667, puis appuyer sur **Play**. La scène est déjà générée. Le HUD se construit à l’entrée en mode Play.

La salle est la première scène du build. La scène d’exemple d’origine reste disponible. Si Unity avait gardé cette dernière ouverte, sélectionner explicitement `ArcadeRoom`. L’application ne requiert ni compte, ni réseau, ni téléchargement d’assets.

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

La dernière commande nécessite un périphérique graphique et produit des PNG dans `Logs/Previews`. Le rendu de contrôle utilise un Canvas rattaché à la caméra pour inclure le HUD dans la texture. En jeu, le Canvas est en superposition. Vérifier également l’absence de `Shader error` dans le journal.

Pour reconstruire en batch, la commande suivante **autorise explicitement le remplacement** des fichiers générés. Lancer cette opération sur une copie de travail où les retouches ont été sauvegardées.

```sh
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.RoomGenerator.Batch \
  -replaceArcade -logFile "$PWD/Logs/generate.log" -quit
```

Sans `-replaceArcade`, la commande s’arrête si le dossier de sortie existe déjà.

## Compiler pour iOS

1. Ajouter **iOS Build Support** à cette version de Unity et installer Xcode avec le SDK iOS.
2. Dans **File > Build Profiles**, créer ou sélectionner un profil iOS, basculer dessus et vérifier que `ArcadeRoom` est cochée en première position. Garder Portrait, Metal et le niveau de qualité Mobile.
3. Définir un identifiant d’application appartenant à l’équipe dans les Player Settings. Générer le projet Xcode dans `Builds/iOS`.
4. Dans Xcode, sélectionner l’équipe de signature, choisir l’iPhone et lancer le projet. Le fichier `Assets/Plugins/iOS/ArcadeHaptics.mm` utilise UIKit.
5. Contrôler les marges autour de l’encoche et de l’indicateur d’accueil, les gestes rapides, les retours haptiques, la reprise après interruption et la restauration des volumes. Mesurer les temps CPU et GPU sur l’appareil avec le Profiler. L’objectif de 60 images/s correspond à environ 16,7 ms par image.

Pour Android, installer Android Build Support et ses outils, utiliser le profil Mobile et tester les vibrations sur appareil. Aucun service externe ne participe à la navigation.

Voir [l’architecture](ARCHITECTURE.md), [les conventions](AGENTS.md) et [la feuille de route](ROADMAP.md).

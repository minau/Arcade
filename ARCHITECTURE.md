# Architecture de la V0

## Découpage

Les sources sont sous `Assets/Arcade`. La scène et les prefabs sont produits à l’édition. Le téléphone charge des meshes déjà construits.

| Assembly | Dossiers et responsabilités |
| --- | --- |
| `Arcade.Core` | `Core` contient la navigation, le contrat de jeu et les transitions de partie en C# sans référence à Unity. |
| `Arcade.Runtime` | `ArcadeRoom`, `Camera`, `Input`, `UI`, `Audio`, `Persistence` et `Shared` relient ce modèle à Unity, à l’Input System et à uGUI. |
| `Arcade.Editor` | `Editor` contient les opérations sur les assets, la géométrie, le décor et les rendus de contrôle. Les dossiers `MiniGames/*/Editor` y rattachent les trois constructeurs de modèles par `.asmref`. |
| `Arcade.Tests` | Les tests EditMode vérifient les règles, les limites, la sauvegarde et la construction répétée. |
| `Arcade.PlayTests` | Les tests PlayMode ouvrent la salle et envoient des événements de souris et d’écran tactile virtuels. |

Les modules de jeux contiennent uniquement la construction des modèles pour la V0. Leurs futures assemblies d’exécution pourront dépendre de `Arcade.Core` séparément. Le code de la salle ne dépend d’aucun jeu concret.

## De l’entrée à la fiche

1. Dans `RoomController.Awake`, la salle recense les `ArcadeMachine` actives, vérifie les identifiants avec `RoomNavigation`, charge les préférences et initialise caméra, sons et HUD.
2. `RoomInput` lit Enhanced Touch et la souris. Le début et la fin d’un appui sont vérifiés par raycast uGUI. Le seuil de glissement évolue avec la largeur de l’écran. Un déplacement au-delà du seuil, une annulation ou un second doigt invalident la sélection pour cette séquence.
3. Un tap produit un rayon depuis la caméra. Les colliders des machines sont les seules surfaces de sélection de la V0. `RoomNavigation` refuse les inconnues, les doublons et les changements derrière une modale.
4. La sélection active une couronne lumineuse et la fiche, émet un accord et envoie un retour haptique si autorisé. `RoomCamera` interpole le pivot, la rotation et la largeur du cadre. La position de caméra se déduit du pivot local transformé, de la rotation et d’une distance fixe. Une correction verticale réserve de la place à la fiche.
5. Le bouton de retour ferme d’abord les paramètres, sinon il efface la sélection et restaure le cadrage général. En vue libre, le déplacement est projeté sur le sol et borné dans les axes de la salle. Le pincement utilise le rapport entre deux distances successives.

## Présentation et ressources

- `Sculpt` combine boîtes chanfreinées, ellipsoïdes, profils cylindriques, anneaux et surfaces dessinées. Les parties mobiles ont des GameObjects distincts. Le décor fixe est regroupé par ensemble. La graine des motifs est constante.
- `Arcade/Enamel` reçoit une couleur par sommet. Les composantes UV0 contrôlent l’émission et sa phase. Une lumière directionnelle projette les ombres. Le profil URP ajoute un bloom à quatre itérations maximum. `Arcade/Veil` gère les transparences et les ombres de contact. `Arcade/Night` dessine le fond étoilé.
- `RoomHud` crée un Canvas uGUI en superposition, ancré sur `Screen.safeArea`. Les dessins vectoriels utilisent `ArcadeGraphic`. Les textes français sont centralisés dans `Shared/Copy.cs`. Les noms et descriptions sont copiés dans les définitions à la génération. Régénérer après modification de ces textes.
- `ArcadeAudio` synthétise une boucle et les accords au démarrage. Deux AudioSources séparent musique et effets. Le volume général multiplie chaque canal. `Haptics` appelle UIKit sur iOS et la vibration système sur Android. Le fichier natif se trouve sous `Assets/Plugins/iOS`.
- `Preferences` stocke localement un petit JSON versionné dans PlayerPrefs, sous `arcade.preferences.v0`. La clé des tests est distincte. La salle ne collecte aucune donnée de compte.
- La cible est fixée à 60 images/s. Le profil Mobile du projet, les matériaux partagés et les meshes précalculés limitent le travail par image. Vérifier le temps de rendu, le coût de la synthèse au démarrage, les allocations et la chauffe sur appareil.

## Ajouter une machine après la V0

1. Choisir un identifiant stable et unique. Ajouter le texte dans `Copy` et le modèle sous `MiniGames/<Jeu>/Editor`, avec une référence d’assembly vers `Arcade.Editor`.
2. Créer un constructeur de modèle dans une autre partie de `RoomGenerator`. Orienter l’avant vers -Z et poser les pieds à Y = 0. Employer `Part` pour séparer les éléments qui pourront bouger. Donner aux pièces et aux racines des noms non ambigus pour éviter des collisions de chemins.
3. Ajouter un appel à `Machine` dans `BuildScene`. Fournir identifiant, texte, couleur, fréquence, emplacement, taille du collider, pivot local, angles, largeur visible et constructeur. Ajouter des colliders ajustés pour les parties hautes. Le générateur crée la définition ScriptableObject, le prefab, son halo et l’instance de scène.
4. Régénérer et adapter les assertions qui fixent le catalogue V0 à trois machines. Vérifier les rayons de sélection, les marges, la visibilité des voisins et les formats portrait. La caméra, le HUD et les autres constructeurs n’ont pas à connaître le nouvel identifiant.

On peut aussi créer une définition avec **Create > Arcade > Machine** et placer un prefab avec `ArcadeMachine` dans une scène dérivée hors de `Generated`. La découverte s’effectue au démarrage.

## Brancher un jeu après validation

1. Créer `MiniGames/<Jeu>/Runtime` avec sa propre asmdef référençant `Arcade.Core`. Fournir une scène, une caméra et des actions d’entrée spécifiques. Conserver les règles indépendantes de la présentation.
2. Implémenter `IMiniGame`. À la création, `GameSession` appelle `Initialize`. `Start` conduit à la partie active, `Pause` et `Resume` alternent. `End` termine une partie active ou suspendue. `ReturnRequested` déclenche la fin si nécessaire, le nettoyage et le rappel de retour une seule fois.
3. Renseigner `MachineDefinition.gameScene` et `orientation` dans la source de génération, inscrire la scène au build et activer `available` lorsque le jeu est prêt. En V0 ces champs décrivent la destination future. Le bouton de lancement et le chargement de jeu restent à réaliser dans la première version jouable.
4. Le futur hôte devra désactiver les entrées de salle, gérer le changement de scène et d’orientation, transmettre les interruptions du système et restaurer la salle en portrait. Tester les retours en cours de partie, pendant la pause et après la fin.

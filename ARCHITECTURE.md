# Architecture d’Arcade

## Découpage

Les sources sont sous `Assets/Arcade`. La scène et les prefabs sont produits à l’édition. Le téléphone charge des meshes déjà construits.

| Assembly | Dossiers et responsabilités |
| --- | --- |
| `Arcade.Core` | `Core` contient la navigation, le contrat de jeu et les transitions de partie en C# sans référence à Unity. |
| `Arcade.Runtime` | `ArcadeRoom`, `Camera`, `Input`, `UI`, `Audio`, `Persistence`, `Multiplayer` et `Shared` relient ce modèle à Unity, à l’Input System et à uGUI. |
| `Arcade.AirHockey` | Les règles, le solveur, les commandes, les réglages et la présentation du jeu dépendent de Core et des services de Runtime. |
| `Arcade.Basketball` | Contrôles de lancer, règles de temps et de série, simulation PhysX locale, présentation et résultats du Basketball. Même dépendance vers Core et Runtime. |
| `Arcade.Pinball` | Plateau, commandes, simulation à pas fixe, score, présentation, thème et sauvegarde. Références vers Core et Runtime. |
| `Arcade.NeonReflex` | Commandes tactiles, plateau 3D, affichage, audio et arbitrage. Les règles déterministes et les statistiques de Neon Reflex résident dans Core. |
| `Arcade.SausageSlide` | Pilotage tactile, caméra, piste 3D recyclée, sons et écran de fin. `Core` contient le modèle de descente et la génération. La mascotte indépendante appartient à `Arcade.Runtime`. |
| `Arcade.Editor` | `Editor` contient les opérations sur les assets, la géométrie, le décor et les rendus de contrôle. Les dossiers `MiniGames/*/Editor` y rattachent les cinq constructeurs de modèles par `.asmref`. |
| `Arcade.Tests` | Les tests EditMode vérifient les règles, les limites, la sauvegarde et la construction répétée. |
| `Arcade.PlayTests` | Les tests PlayMode ouvrent la salle et envoient des événements de souris et d’écran tactile virtuels. |

La salle ne référence aucune assembly de jeu. Sa fiche lance la scène indiquée par `MachineDefinition.gameScene` uniquement lorsque la machine est disponible. La transition charge la scène en mode Single pendant un fondu. Le voile disparaît ensuite. Chaque scène possède un seul EventSystem, une caméra et un AudioListener. Les contrôles et les sons de la scène sortante sont libérés avec elle.

Les HUD dérivent de `ArcadeHud` et partagent la construction des panneaux, boutons, textes et icônes. Les préférences et statistiques passent par `LocalData` avec une clé distincte pour les préférences et pour chacun des jeux. Les sons du jeu utilisent le bus `ArcadeAudio` et les retours système de la salle.

## De l’entrée à la fiche

1. Dans `RoomController.Awake`, la salle recense les `ArcadeMachine` actives, vérifie les identifiants avec `RoomNavigation`, charge les préférences et initialise caméra, sons et HUD.
2. `RoomInput` lit Enhanced Touch et la souris. Le début et la fin d’un appui sont vérifiés par raycast uGUI. Le seuil de glissement évolue avec la largeur de l’écran. Un déplacement au-delà du seuil, une annulation ou un second doigt invalident la sélection pour cette séquence.
3. Un tap produit un rayon depuis la caméra. Les colliders des machines sont les seules surfaces de sélection de la salle. `RoomNavigation` refuse les inconnues, les doublons et les changements derrière une modale.
4. La sélection active une couronne lumineuse et la fiche, émet un accord et envoie un retour haptique si autorisé. `RoomCamera` interpole le pivot, la rotation et la largeur du cadre. La position de caméra se déduit du pivot local transformé, de la rotation et d’une distance fixe. Une correction verticale réserve de la place à la fiche.
5. Le bouton de retour ferme d’abord les règles ou les paramètres, sinon il efface la sélection et restaure le cadrage général. En vue libre, le déplacement est projeté sur le sol et borné dans les axes de la salle. Le pincement utilise le rapport entre deux distances successives.

## Présentation et ressources

- `Sculpt` combine boîtes chanfreinées, ellipsoïdes, profils cylindriques, anneaux et surfaces dessinées. Les parties mobiles ont des GameObjects distincts. Le décor fixe est regroupé par ensemble. La graine des motifs est constante.
- `Arcade/Enamel` reçoit une couleur par sommet. Les composantes UV0 contrôlent l’émission et sa phase. Une lumière directionnelle projette les ombres. Le profil URP ajoute un bloom à quatre itérations maximum. `Arcade/Veil` gère les transparences et les ombres de contact. `Arcade/Night` dessine le fond étoilé.
- `RoomHud` crée un Canvas uGUI en superposition, ancré sur `Screen.safeArea`. Les dessins vectoriels utilisent `ArcadeGraphic`. Les textes français sont centralisés dans `Shared/Copy.cs`. Les noms et descriptions sont copiés dans les définitions à la génération. Régénérer après modification de ces textes.
- `ArcadeAudio` synthétise une boucle et les accords au démarrage. Deux AudioSources séparent musique et effets. Le volume général multiplie chaque canal. `Haptics` appelle UIKit sur iOS et la vibration système sur Android. Le fichier natif se trouve sous `Assets/Plugins/iOS`.
- `Preferences` stocke localement un petit JSON versionné dans PlayerPrefs, sous `arcade.preferences.v0`. La clé des tests est distincte. La salle ne collecte aucune donnée de compte.
- La cible est fixée à 60 images/s. Le profil Mobile du projet, les matériaux partagés et les meshes précalculés limitent le travail par image. Vérifier le temps de rendu, le coût de la synthèse au démarrage, les allocations et la chauffe sur appareil.

Les champs facultatifs `rules` et `recordKey` de `MachineDefinition` permettent à la fiche d’afficher les règles et le record. La salle relit uniquement le champ commun `MachineRecord.bestScore` via `LocalData`. Les fiches existantes conservent leurs deux boutons.

## Ajouter une machine après validation

1. Choisir un identifiant stable et unique. Ajouter le texte dans `Copy` et le modèle sous `MiniGames/<Jeu>/Editor`, avec une référence d’assembly vers `Arcade.Editor`.
2. Créer un constructeur de modèle dans une autre partie de `RoomGenerator`. Orienter l’avant vers -Z et poser les pieds à Y = 0. Employer `Part` pour séparer les éléments qui pourront bouger. Donner aux pièces et aux racines des noms non ambigus pour éviter des collisions de chemins.
3. Ajouter un appel à `Machine` dans `BuildScene`. Fournir identifiant, texte, couleur, fréquence, emplacement, taille du collider, pivot local, angles, largeur visible et constructeur. Ajouter des colliders ajustés pour les parties hautes. Le générateur crée la définition ScriptableObject, le prefab, son halo et l’instance de scène.
4. Régénérer et adapter les assertions qui fixent le catalogue de la salle à cinq machines. Vérifier les rayons de sélection, les marges, la visibilité des voisins et les formats portrait. La caméra, le HUD et les autres constructeurs n’ont pas à connaître le nouvel identifiant.

On peut aussi créer une définition avec **Create > Arcade > Machine** et placer un prefab avec `ArcadeMachine` dans une scène dérivée hors de `Generated`. La découverte s’effectue au démarrage.

## Cycle d’une partie

Le menu d’Air Hockey possède une scène indépendante. `AirHockeyGameController` implémente `IMiniGame` et ouvre une nouvelle `GameSession` lors du choix d’un mode. Le contrat gère démarrage, pause, reprise, fin, nettoyage et retour. Les états de la manche, le temps et le score sont gérés par `AirHockeyRules`. Au dernier but, les statistiques sont enregistrées avant l’animation. Rejouer renouvelle la session et réutilise la table, le Canvas, les sons et les effets.

Les deux commandes passent par `IMalletSource`. La simulation plane isolée manipule des `Vector2` et émet des contacts. Les modèles 3D en reproduisent les positions. Les tests peuvent donc simuler des matchs complets sans rendu. Le [guide Air Hockey](Documentation/AirHockey.md) décrit les choix de physique et les limites.

## Salle Wi-Fi et duels réseau

`LanHub` conserve la connexion lors des changements de scène. `BonjourRooms` annonce ou découvre la salle. `LanSession` gère les rôles, la disponibilité, les invitations, les deux confirmations de chargement, l’heure commune, les votes et les retours. `ILanLink` sépare les messages de session du pilote NGO et Unity Transport. La salle de l’hôte utilise la scène locale de même révision, le pseudo de son propriétaire et la sélection de machine diffusée par l’hôte. La caméra reste locale.

Dans `Arcade.AirHockey`, l’hôte détient l’état du match et avance le solveur à 120 Hz. `HockeyStream` fournit le second `IMalletSource` à l’hôte. Chez l’invité, il rejoue les commandes en attente et interpole le palet et l’adversaire en coordonnées inversées. Pendant une coupure, une copie isolée de la table prédit les trajectoires visibles pendant au plus 330 ms. Cette copie ne déclenche aucun événement de jeu. Les instantanés visent 60 Hz. Les changements de phase, buts et résultats empruntent un canal fiable ordonné. Les compteurs Wi-Fi étendent la sauvegarde du hockey. Le [guide du multijoueur](Documentation/Multiplayer.md) décrit les messages, délais, diagnostics et essais.

### Descente solo et mascotte V5.3

[SlideCourse](Assets/Arcade/Core/SlideCourse.cs) construit les sections dans un anneau borné. [SlideRun](Assets/Arcade/Core/SlideRun.cs) avance la luge, les collisions, les sauts et le score à 120 Hz. Le contrôleur ne remplace jamais le modèle de descente lors d’une revanche. [SnowWorld](Assets/Arcade/MiniGames/SausageSlide/Runtime/SnowWorld.cs) recycle les meshes, les obstacles et les biscuits de chaque section, avec un changement d’origine tous les 256 mètres. Le modèle de [Moka](Documentation/Moka.md) est partagé par la borne et la scène de jeu. Il ne référence aucune classe de Sausage Slide.

Chaque section réserve six positions de biscuits. Le modèle garde le nombre de positions franchies et le nombre de biscuits ramassés. `SlideScore` accorde le bonus de rangée une seule fois et prévient le contrôleur pour le son, le compteur et la réaction de Moka. Les rangées décalées utilisent leur propre générateur pseudo-aléatoire. Le modèle vérifie les distances aux obstacles et aux bords avant de les retenir. Les pouvoirs sont chronométrés dans la simulation. Les zones de saut, les branches et les passages suspendus sont définis par les sections. [SnowCrossings](Assets/Arcade/MiniGames/SausageSlide/Runtime/SnowCrossings.cs) réutilise les objets des sections pour afficher le câble et ses supports, les sapins, les branches et le rebord des ravins.

Le modèle détermine les emplacements des sapins, le couloir libre, les tirs et le côté ouvert de la piste. La mire et la boule de neige suivent le même point de passage que la collision. Seul le modèle neutralise la commande lors d’un tête-à-queue. À la fin de la descente, le score est enregistré une fois et la simulation s’arrête. [SlideLossMotion](Assets/Arcade/MiniGames/SausageSlide/Runtime/SlideLossMotion.cs) anime la luge, Moka et la caméra avant le bilan.

La cinquième machine est visible dans la salle partagée. Seule sa sélection est répliquée. Les quatre jeux précédents conservent leurs duels, leurs identifiants et leurs clés de sauvegarde. Voir les [paramètres de glisse](Documentation/SausageSlide.md) et les [essais V5.0](Documentation/SausageSlide-Tests.md).

### Duels de score

Le protocole 7 identifie le duel dès l’invitation puis le conserve pour le chargement et les revanches. Le Basketball et le Flipper exécutent leur physique localement pour répondre immédiatement aux gestes. [ScoreDuel](Assets/Arcade/Multiplayer/ScoreDuel.cs) transmet les événements ordonnés de l’invité et leurs numéros de pas. L’hôte vérifie leur succession avec [BasketballJudge](Assets/Arcade/MiniGames/Basketball/Runtime/BasketballJudge.cs) ou [PinballJudge](Assets/Arcade/MiniGames/Pinball/Runtime/PinballJudge.cs) qui réutilisent les règles du jeu. Il diffuse les scores et confirme le résultat après les deux fins de partie. [DuelPanel](Assets/Arcade/UI/DuelPanel.cs) gère les contrôles communs, l’attente et le bilan de chaque défi. Les clés des statistiques hors connexion sont conservées.

[Neon Reflex](Documentation/NeonReflex.md) ajoute une séquence de cibles calculée en pas entiers à 120 Hz dans [ReflexRules](Assets/Arcade/Core/ReflexRules.cs). La graine vient de l’hôte à chaque chargement. Les réservations des cases dépendent uniquement de la séquence. [ReflexJudge](Assets/Arcade/MiniGames/NeonReflex/Runtime/ReflexJudge.cs) rejoue les indices touchés et déduit lui-même les expirations, les vies et le temps de survie. Le même comparateur classe les joueurs à l’écran et dans les statistiques.

### Correctif réseau iOS V4.0.1

`UnityLanLink` vérifie le socket réel de Transport et expose ses compteurs à `LanDiagnostics`. L’adaptateur `UdpProbe` teste indépendamment l’accès IPv4. La recherche d’une salle regroupe DNS-SD sur le Wi-Fi et le service local de proximité Apple. Sur iOS, `AppleNearby` pilote [ArcadeNearby.mm](Assets/Plugins/iOS/ArcadeNearby.mm) et Network.framework. Chaque extrémité de ce second chemin relaie sur sa propre boucle locale les datagrammes UDP du jeu, sans modifier le format NGO, la physique ni les sauvegardes. La liaison entre appareils passe par un service Bonjour IPv6 à proximité. Les [essais instrumentés](Documentation/Multiplayer-V4.0.1.md) distinguent les deux chemins.

## Basketball

`BasketballGameController` possède une session par défi solo ou duel local. L’entraînement, le changement de joueur et les revanches réinitialisent la simulation et les tirs en attente. L’enregistrement local intervient à la fin du défi entier. Le mode à deux utilise deux manches successives.

`BasketballThrow` convertit un geste normalisé en vitesse initiale. `BasketballPhysics` avance une scène PhysX locale à 120 Hz, sans modifier la gravité globale ni la fréquence des autres scènes. Le panier cinématique et ses détecteurs partagent le même repère. `BasketballRules` utilise une file bornée pour valider chaque tir une seule fois et appliquer les multiplicateurs dans l’ordre des lancers. Les corps, les modèles et les particules sont réutilisés. Le [guide Basketball](Documentation/Basketball.md) précise les conventions de score, de génération et de test.

En V3.1, `Challenge` détermine le mode et `Difficulty` reste un index interne de profil physique et de sauvegarde. Le Contre-la-montre conserve le profil mobile et le record `hard`. La Série infinie utilise le profil fixe proche, verrouille tout deuxième tir jusqu’à résolution et arrête la manche dès le premier échec. La phase de mouvement du panier s’intègre à pas fixe pour que la vitesse puisse changer sans déplacer brutalement l’arceau. Le bilan local enregistre les deux manches ensemble. Voir le [bilan V3.1](Documentation/Gameplay-V3.1.md).

## Flipper et résultat de partie

`PinballGameController` relie `GameSession` et les services de la scène. `PinballInput` associe chaque appui à son côté jusqu’au relâchement. `PinballPhysics` avance à 180 Hz avec des sous-pas qui tiennent compte de la rotation des batteurs. La longueur des batteurs et les contours des deux sorties latérales sont partagés avec le générateur. Les contacts alimentent `PinballRules` et `PinballScore`. Les règles ignorent le rendu, les préférences graphiques et la fréquence d’affichage.

`PinballLayout` fournit les coordonnées à la simulation et aux modèles 3D. `Settings.asset` pilote les règles. `NeonGalaxy.asset` relie les emplacements visuels à leurs identifiants, meshes, matériaux, animations et sons. Le générateur de salle reprend uniquement la géométrie et les matériaux d’un habillage extérieur alternatif. Le [guide Flipper](Documentation/Pinball.md) décrit les limites du modèle et la validation.

À la dernière perte, le jeu construit un [GameResult](Assets/Arcade/Core/GameResult.cs) immuable, met à jour `arcade.pinball.stats`, affiche le bilan et émet `Completed` une fois. Recommencer ou abandonner interrompt ce parcours sans créditer de partie. Les anciens jeux conservent leurs formats. La [vision produit](Documentation/ProductVision.md) réserve la décision de récompense à un futur service commun.

## Prochain jeu

Après validation explicite, créer une assembly sous `MiniGames/<Jeu>/Runtime` avec sa propre scène, ses entrées et son implémentation de `IMiniGame`. Garder les références vers Core et les services communs sans référencer un autre jeu. Renseigner la disponibilité et le chemin de scène au moment de la génération. Inscrire la scène dans la liste de build et vérifier les transitions. Les quatre scènes Arcade restent en portrait. Un jeu utilisant une autre orientation devra la gérer à son entrée et la restaurer à la sortie.

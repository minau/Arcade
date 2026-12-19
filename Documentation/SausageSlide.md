# Sausage Slide · Arcade V5.3

[La salle](Previews/Portrait.png) · [La borne et sa fiche](Previews/SausageSlide.png) · [Moka](Moka.md) · [Menu](Previews/Slide/Menu.png) · [Tutoriel](Previews/Slide/Tutorial.png) · [Essais V5.3](SausageSlide-Tests-V5.3.md) · [V5.2](SausageSlide-Tests-V5.2.md) · [V5.1](SausageSlide-Tests-V5.1.md) · [Mesures V5.0](SausageSlide-Tests.md)

## Pilotage

En solo, toucher la borne entre le Flipper et le panier. La fiche donne accès aux règles et aux records. Le premier départ attend un glissement latéral. Revenir au point de départ ou lever le doigt pour redresser la luge. Un geste plus ample donne davantage de direction. Les petites corrections aident à conserver la vitesse et à aligner les réceptions.

| Situation | Geste |
| --- | --- |
| [Descente](Previews/Slide/Run.png) | Regarder vers le prochain espace libre entre les obstacles. Les balises rouges délimitent la piste |
| [Biscuits](Previews/Slide/Biscuits.png) | Choisir entre viser la rangée et préparer le prochain virage. Les os sont décalés par rapport au passage principal. [Vue sur tablette](Previews/Slide/BiscuitsTablet.png) |
| [Premier enchaînement](Previews/Slide/Slalom.png) | Contourner la neige, changer de côté avant le sapin puis revenir vers le premier tremplin |
| [Virage](Previews/Slide/Curve.png) | Engager la direction progressivement et relâcher avant le point de sortie |
| [Tremplin](Previews/Slide/Ramp.png) | S’aligner sur la rampe orange. Le décollage est automatique. Rater la rampe entraîne une [chute dans le ravin](Previews/Slide/Ravine.png) |
| [Saut](Previews/Slide/Jump.png) | Limiter les corrections en vol et stabiliser la luge avant le contact |
| [Branche](Previews/Slide/Branch.png) | Glisser vers le bas quand les flèches rouges approchent pour [se baisser](Previews/Slide/Duck.png). Le mouvement latéral reste disponible |
| [Télésiège](Previews/Slide/Chairlift.png) | Un saut sur deux accroche le câble. Suivre les anneaux verts à gauche, [au centre](Previews/Slide/CenterLane.png) ou à droite. Les croix signalent les sapins. L’écharpe se libère ensuite automatiquement. [Vue tablette](Previews/Slide/ChairTablet.png) |
| [Boules de neige](Previews/Slide/Snowball.png) | Quitter la mire rouge. Sur la piste, on peut aussi se baisser. [Sur le câble](Previews/Slide/CableShot.png), il faut changer de voie |
| [Bord enneigé](Previews/Slide/Spin.png) | Relâcher la direction pendant le tête-à-queue puis corriger vers le centre. Insister vers l’extérieur peut terminer la descente |
| [Ravin latéral](Previews/Slide/CliffApproach.png) | Le message donne le côté du précipice. Rester à l’intérieur des bandes jaunes et noires. Les franchir provoque une [chute](Previews/Slide/CliffFall.png) |
| [Verglas](Previews/Slide/Ice.png) | Anticiper la perte d’adhérence sur les plaques bleues |
| [Section technique](Previews/Slide/Expert.png) | Privilégier une trajectoire propre avant de chercher les bonus |
| [Fin de descente](Previews/Slide/Finish.png) | Lire la cause, comparer les records et toucher **Repartir** sans recharger la scène |
| [Nouveau record](Previews/Slide/Record.png) | Moka ressort de la neige puis [fête la performance](Previews/Slide/Celebrate.png) |

Sur Mac, la souris et les flèches permettent de piloter. La flèche bas déclenche l’esquive. Échap ouvre ou ferme la [pause](Previews/Slide/Pause.png). Une interruption de l’application met la partie en pause. Le redémarrage depuis la pause abandonne la descente en cours.

## Paramètres d’équilibrage

Le [ScriptableObject Settings](../Assets/Arcade/MiniGames/SausageSlide/Settings.asset) conserve les [réglages](../Assets/Arcade/Core/SlideCourse.cs) entre les reconstructions. Mettre `fixedSeed` à zéro pour renouveler la piste à chaque départ, ou utiliser un entier fixe pour reproduire une section avec les mêmes commandes. Les captures utilisent la graine 457. Les distances sont exprimées en mètres, les vitesses en m/s, les durées en secondes. La progression suit l’axe longitudinal de la piste.

| Réglage | Valeur | Effet |
| --- | --- | --- |
| `initialSpeed`, `cruiseSpeed`, `maxSpeed` | 11, 25, 32 | La vitesse de référence atteint 25 à 570 m et 32 à 2 400 m. La pente et la glisse modulent le rythme |
| `openingBoost`, `firstTurn` | 7 et 2,35 | Vitesse supplémentaire au départ, dégressive jusqu’à 570 m, et décalage latéral des deux premiers passages |
| `biscuitPoints`, `fullRowBonus`, `pickupRadius` | 100, 200 et 0,66 | Points par biscuit, bonus de rangée et tolérance latérale au passage |
| `rowChance`, `powerChance` | 54 % et 18 % | Tirage sur les sections admissibles, puis probabilité d’un os spécial en fin de rangée. Le manque de place peut supprimer une rangée |
| `duckTime`, `swipeThreshold` | 0,88 et 7,5 % | Durée de la posture basse et part de la hauteur utile à parcourir vers le bas. Il faut ensuite 0,28 s avant une autre esquive |
| `boostTime`, `boostFactor`, `doubleTime` | 4, 1,20 et 6 | Durée du turbo, facteur sur la vitesse cible et durée du score doublé |
| `spinTime`, `spinRecovery` | 0,57 et 1,15 | Durée de la rotation sans direction puis délai pendant lequel un autre contact ne redéclenche pas la rotation |
| `shotWarning` | 1,36 | Durée indicative d’approche de la boule à l’allure de référence. Une vitesse plus élevée réduit le délai |
| `acceleration`, `steering`, `response` | 4,7, 11,6, 7,6 | Reprise de vitesse, vitesse latérale et rapidité de correction. La force latérale reste bornée |
| `deadZone`, `fullSteer` | 2,6 % et 21,5 % | Fractions de la largeur utile. Le point d’appui se déplace quand le geste sature pour faciliter le contre-braquage |
| `curveForce`, `iceGrip`, `airGrip` | 0,20, 0,36, 0,21 | Inertie de virage, adhérence relative sur glace et contrôle en vol |
| `easyWidth`, `expertWidth` | 8,6 et 4,9 | Demi-largeurs de base. Les passages étroits retirent 0,55 m, les sauts ajoutent 0,65 m |
| `easyGap`, `hardGap`, `minReaction` | 47, 35, 1,13 | Espacement et borne de planification à la vitesse prévue. La visibilité réelle varie avec le relief et la position |
| `safeRadius`, `edgeMargin` | 1,48 et 1,15 | Demi-largeur réservée autour du passage proposé et marge de sortie au-delà de la piste |
| `jumpSpeed`, `gravity`, `landingGripTime` | 12,5, 18,5, 0,32 | Impulsion modulée par la vitesse, gravité relative à la pente et récupération de l’adhérence |
| `graze`, `near` | 0,43 et 0,98 | Distance supplémentaire au noyau de collision pour un accrochage puis un frôlement récompensé |
| `comboWindow`, `driftTime`, `maxMultiplier` | 4,4, 0,38, 5 | Durée de la série, seuil de dérapage maîtrisé et plafond du multiplicateur |

La luge démarre à 18 m/s, soit 64,8 km/h. La première rangée commence à 5 m. Le sens du premier enchaînement varie selon la graine. Contourner la congère à 31 m, éviter le sapin et le tronc à 63 m, puis viser le tremplin à 98 m. Le ravin mesure 11 m de large dans le sens de la descente. La réception est dégagée. La première branche apparaît vers 185 m, le premier tir vers 230 m, le premier bord ouvert vers 275 m et le premier accès au télésiège vers 370 m. Le nombre maximal d’obstacles par rangée augmente à 350, 720 et 1 500 m. Les slaloms apparaissent après 470 m, la glace après 670 m et les passages étroits après 800 m. La difficulté géométrique atteint son maximum à 3 000 m. Après ce seuil, les combinaisons continuent de varier à vitesse plafonnée.

### Score et persistance

Les biscuits arrivent par rangées de trois ou quatre. Il faut passer au sol à moins de 0,66 m de leur centre. Chaque biscuit rapporte 100 points. Le dernier d’une [rangée complète](Previews/Slide/Pickup.png) affiche +300, dont 200 points de bonus. Une rangée de trois rapporte ainsi 500 points. Les biscuits ne dépendent pas du multiplicateur. Les manquer ne pénalise pas le pilotage.

Le dernier biscuit d’une rangée peut être un os spécial. L’os turquoise à éclair accélère la luge pendant 4 s. L’[os violet](Previews/Slide/Rare.png) [double les points](Previews/Slide/Double.png) pendant 6 s, y compris au moment du ramassage. Chaque pouvoir a son propre décompte et ramasser deux fois le même os relance sa durée. Les deux décomptes s’arrêtent en pause et repartent à zéro à la revanche.

Chaque mètre vaut 10 points. Le décollage vaut 100 points, le vol rapporte 160 points par seconde à la réception et une réception bien alignée ajoute 160 points. Un frôlement rapporte 180 points et un dérapage maîtrisé 90 points. Chaque troisième action consécutive augmente le multiplicateur des bonus jusqu’à ×5. Une faute ou l’expiration de la fenêtre casse la série. La distance conserve sa valeur de base.

Le centre d’un obstacle dur termine la descente. Pendant 1,06 s, la caméra suit [la chute dans le ravin](Previews/Slide/Fall.png) ou [le choc et le recul de la luge](Previews/Slide/Impact.png). Le score reste figé pendant cette séquence. Un accrochage, une sortie légère ou une congère ralentissent la luge et diminuent brièvement l’adhérence. La collision est évaluée au franchissement de la ligne de l’obstacle. Il faut être baissé au passage sous une branche. Les arbres du télésiège occupent chacun une voie. La limite entre la voie centrale et les voies latérales se trouve à 1,24 m de part et d’autre du milieu. Au sol, le tir atteint la luge à 1,17 m ou moins du centre si Moka reste debout.

La clé `arcade.slide.solo` contient le meilleur score, la plus longue distance, le meilleur combo, les parties, la distance cumulée, les sauts réussis, les biscuits ramassés, les rangées complètes et la progression du tutoriel. Les deux compteurs ajoutés en V5.1 démarrent à zéro dans les sauvegardes antérieures. `SlideStats.Add` accepte une seule fois une descente terminée. Les réglages de volume et les vibrations proviennent des préférences globales. La machine reste en solo.

## Architecture

- [SlideCourse](../Assets/Arcade/Core/SlideCourse.cs) entretient neuf sections. Des courbes d’Hermite partagent position et tangente aux raccords. Le générateur borne le déplacement latéral entre deux passages et place les obstacles de part et d’autre de l’espace réservé. Une section de réception sans obstacle suit chaque rampe.
- [SlideRun](../Assets/Arcade/Core/SlideRun.cs) applique à 120 Hz les forces latérales et longitudinales, la dérive, les contacts, le vol, la reprise d’adhérence et le score. [SlideInput](../Assets/Arcade/MiniGames/SausageSlide/Runtime/SlideInput.cs) suit le premier doigt actif. [SlideController](../Assets/Arcade/MiniGames/SausageSlide/Runtime/SlideController.cs) réutilise `GameSession`, `IMiniGame` et `LocalData`.
- [SnowWorld](../Assets/Arcade/MiniGames/SausageSlide/Runtime/SnowWorld.cs) recycle les meshes, les arbres, les balises, les obstacles et les [biscuits](../Assets/Arcade/MiniGames/SausageSlide/Editor/BiscuitMesh.cs). Les rangées évitent les obstacles, les tremplins, les réceptions et les câbles. Les [géométries du télésiège et des branches](../Assets/Arcade/MiniGames/SausageSlide/Editor/AlpineCrossings.cs) sont partagées entre sections. L’origine de rendu change tous les 256 m et les sections éloignées sont masquées. [SnowSpray](../Assets/Arcade/MiniGames/SausageSlide/Runtime/SnowSpray.cs) regroupe les traces, la neige et les projections dans un seul mesh dynamique.
- [SlideCamera](../Assets/Arcade/MiniGames/SausageSlide/Runtime/SlideCamera.cs) anticipe la direction sur 12 m et amortit la rotation, l’altitude et le champ de vision. Elle pilote le [prefab partagé de Moka](Moka.md). [SlideHud](../Assets/Arcade/MiniGames/SausageSlide/Runtime/SlideHud.cs) reprend les composants communs et espace les mises à jour numériques.
- [SlideAudio](../Assets/Arcade/MiniGames/SausageSlide/Runtime/SlideAudio.cs) synthétise au chargement une boucle mélodique, une couche rythmique, le vent, les patins, les appels et les sons de bonus. Les patins se taisent en vol. La hauteur et le niveau des couches répondent à la vitesse, au dérapage et à la surface.
- Les formes, les shaders, la musique et les sons sont produits dans le projet sans ressource tierce. Les ombres de contact et les couleurs par sommet limitent le travail d’éclairage sur mobile.

## Reconstruction

Utiliser **Tools > Arcade > Generate Sausage Slide** avec Unity 6000.7.1f1. La commande batch correspondante est `-executeMethod Arcade.Editor.RoomGenerator.SlideBatch -replaceSlide`. Elle conserve Settings, installe la borne dans la salle et ajoute une seule entrée de scène au build. Les retouches permanentes passent par les [sources de géométrie](../Assets/Arcade/MiniGames/SausageSlide/Editor/AlpineArt.cs) et le [générateur](../Assets/Arcade/MiniGames/SausageSlide/Editor/SlideScene.cs). Les vues fixes proviennent de `Arcade.Editor.SlidePreview.Batch`, `Arcade.Editor.RoomPreview.Batch` et `Arcade.Editor.MascotPreview.Batch` avec rendu graphique activé.

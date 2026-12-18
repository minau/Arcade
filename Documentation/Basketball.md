# Basketball · V3.1

## Jouer

Dans la salle, toucher la borne **Basketball** puis **Jouer**. Choisir **Solo** ou **Deux joueurs**, puis **Contre-la-montre** ou **Série infinie**. On peut aussi ouvrir directement [Basketball.unity](../Assets/Arcade/MiniGames/Basketball/Generated/Basketball.unity).

1. Poser le doigt près du ballon, dans le bas de l’écran. Dans l’éditeur, maintenir le bouton gauche de la souris.
2. Glisser vers le haut et relâcher. Pour commencer, essayer un geste vertical sur environ un tiers de l’écran en un cinquième de seconde.
3. Allonger ou accélérer le geste pour utiliser le panneau. Décaler la fin du geste vers la gauche ou la droite pour viser. Lorsque l’arceau bouge, anticiper la position du panier à la retombée.
4. Dès que le ballon suivant remonte au centre, on peut tirer à nouveau. Si toute la réserve est en jeu, attendre qu’un ballon revienne.

Le premier entraînement est libre. **Commencer** le passe immédiatement et désactive la présentation automatique aux parties suivantes. **Comment jouer** dans le menu permet de refaire des essais sur le panier mobile. Les tirs d’entraînement ne comptent jamais dans les statistiques. **Pause** ou Échap donne accès à la reprise, aux effets réduits, au redémarrage et à la sortie. L’abandon et le redémarrage demandent confirmation. Une interruption système met la manche en pause et la reprise est manuelle.

## Aperçus

| Étape | Captures |
| --- | --- |
| Salle et menu | [Fiche](Previews/Basketball/Machine.png) · [Menu](Previews/Basketball/Menu.png) · [Menu compact](Previews/Basketball/MenuCompact.png) · [Défis](Previews/Basketball/Modes.png) |
| Début | [Entraînement](Previews/Basketball/Tutorial.png) · [Décompte](Previews/Basketball/Countdown.png) |
| Jeu | [Partie](Previews/Basketball/Playing.png) · [Écran court](Previews/Basketball/Compact.png) · [Lancer](Previews/Basketball/Flight.png) · [Panier mobile](Previews/Basketball/Moving.png) · [Pause](Previews/Basketball/Pause.png) |
| Score | [Panier](Previews/Basketball/Basket.png) · [Swish](Previews/Basketball/Swish.png) · [Combo](Previews/Basketball/Combo.png) · [Bonus](Previews/Basketball/Bonus.png) |
| Série infinie | [Départ](Previews/Basketball/Endless.png) · [Dix paniers](Previews/Basketball/Tier.png) · [Premier raté](Previews/Basketball/EndlessResults.png) |
| Fin | [Solo](Previews/Basketball/Results.png) · [Changement de joueur](Previews/Basketball/Pass.png) · [Duel](Previews/Basketball/Local.png) · [Statistiques](Previews/Basketball/Statistics.png) |

Les rendus ont été réalisés sur Mac dans Unity, en profil Mobile avec des zones sûres simulées. Les scores proviennent de manches jouées en PlayMode avec des gestes programmés et des statistiques en mémoire. Aucune écriture de ces résultats dans la sauvegarde du joueur.

## Règles

Les deux défis se jouent seul ou à deux. En duel local, le premier joueur termine sa manche, consulte son résultat et passe le téléphone. Chacun commence avec la réserve complète et le même mouvement initial de l’arceau. Le meilleur score ou la plus longue série gagne. À égalité, le résultat est un match nul. **Rejouer** conserve le défi et le nombre de joueurs.

Dans le jeu, le bandeau indique le score ou la série, le record et la pause. Le chrono est réservé au défi chronométré. Les gains sont affichés pendant 0,38 s à côté du panier sous forme de nombres précédés d’un signe plus. Le son, les lumières et les vibrations accompagnent toujours les réussites.

### Contre-la-montre

Après une seconde de préparation dans le bandeau, marquer le plus de points possible en 60 secondes sur le panier mobile de l’ancien profil Difficile. Les tirs en rafale restent possibles.

| Action | Points |
| --- | ---: |
| Panier avec contact sur le panneau ou l’arceau | 2 |
| Swish, sans aucun de ces deux contacts depuis le départ du tir | 3 |
| Panier pendant les 10 dernières secondes, y compris au buzzer | +1 avant multiplication |
| Premier ou deuxième panier consécutif | ×1 |
| Troisième ou quatrième | ×2 |
| Cinquième et suivants | ×3 |

Un Swish sur le cinquième panier de suite dans les dix dernières secondes vaut donc **12 points**. Un tir manqué remet la série à zéro. Le multiplicateur s’applique au panier qui atteint le seuil.

Le résultat d’un tir est mémorisé au franchissement, avec son bonus temporel. Une file bornée applique ces résultats dans l’ordre des lancers. L’affichage des points peut attendre la résolution d’un tir précédent. Le filet et le son du passage réagissent immédiatement. Chaque tir possède un identifiant unique dans la session de la scène, y compris après un changement de joueur ou une revanche.

À zéro, tout nouveau lancer est refusé. Les tirs en attente disposent au maximum de 3 secondes supplémentaires et restent soumis à leur propre délai de résolution de 3,6 secondes depuis le départ. La manche finit dès que la file est vide. Un tir encore indécis à la limite est classé manqué.

### Série infinie

Le premier échec termine la manche, y compris si un tir reste indécis au-delà de son délai de résolution. Il n’y a aucune limite de durée de partie. Un panier vaut toujours une réussite, même sur un Swish. Dès que le ballon franchit les deux plans de validation, le lancer suivant est disponible si le panier n’est pas en train de changer de vitesse. Le retour physique du ballon peut continuer en parallèle.

L’arceau reste fixe de 0 à 9 paniers. À 10, 20, 30, 40, 50, 60 puis 70, sa vitesse angulaire passe respectivement à 0,55, 0,83, 1,11, 1,39, 1,67, 1,95 et 2,23 rad/s. Au-delà, la vitesse reste plafonnée. Le changement se fait par interpolation sur 0,20 s entre deux tirs. La phase est continue. La distance, le rayon et la sensibilité restent identiques du premier au dernier tir.

[Voir les deux vidéos et les mesures de la V3.1](Gameplay-V3.1.md)

## Architecture

Le module [MiniGames/Basketball](../Assets/Arcade/MiniGames/Basketball) référence `Arcade.Core`, `Arcade.Runtime`, uGUI et l’Input System. La salle utilise le chemin de scène de la définition de la borne et le fondu partagé. La V3 active également le [Flipper](Pinball.md) dans la salle.

| Élément | Rôle |
| --- | --- |
| `BasketballGameController` | Implémente `IMiniGame`, ouvre une `GameSession` par défi, gère les interruptions, la transition entre joueurs et la sortie. |
| `BasketballRules` | Gère les états Loading, Ready, Practice, Countdown, Playing, Paused, Finishing et MatchFinished, le temps, les résultats ordonnés et les combos. |
| `BasketballThrow` | Suit un contact ou la souris et transforme le geste en vitesse initiale. |
| `BasketballPhysics`, `BasketballBall` | Gèrent la scène physique 3D locale, les contacts de chaque ballon et la réserve. |
| `ScoreDetector` | Contrôle les franchissements descendants dans le repère du panier. |
| `BasketballView`, `BasketballUI` | Cadrage en perspective, modèles, afficheur, animation du filet, particules, menus et HUD dérivé de `ArcadeHud`. |
| `BasketballAudio` | Synthétise douze sons originaux à l’entrée et passe par `ArcadeAudio` pour les sons et les vibrations. |
| `BasketballStatistics` | Sépare les défis et les formats solo ou duel, puis enregistre les parties complètes avec `LocalData`. |

La caméra reste fixe pendant les tirs. Le générateur reprend le mesh de ballon du prefab de la salle et construit la rampe, la cage, le panneau, l’arceau, les filets et les chiffres de l’afficheur. Les chiffres utilisent les glyphes existants. La scène partage les shaders de la salle. Les meshes, les corps physiques, les boutons et les 56 particules sont réutilisés. Les références aux événements, les sons et la scène physique sont libérés à la sortie.

## Lancer et physique

Le point initial, le point final et la longueur du trajet sont exprimés relativement à la zone sûre. La vitesse vient des horodatages du périphérique. Les petits déplacements parasites sont filtrés et la contribution des détours à la longueur est bornée. Le contrôle utilise les proportions de l’écran, indépendamment du nombre d’images échantillonnées.

La hauteur de glissement et la vitesse produisent un signal de puissance, transformé par une courbe réglable. Le déplacement horizontal agit sur la composante latérale. La durée de vol de référence varie légèrement avec le rapport entre vitesse et longueur du geste. L’angle et la vitesse initiale sont calculés avant le lâcher. Le contrôle ne vise jamais la future position du panier mobile. Aucun tirage aléatoire ni correction de visée en vol.

Unity PhysX gère les trajectoires et les rebonds. Une scène locale simulée à pas fixe isole les corps du reste de l’application. Chaque ballon possède un Rigidbody, un SphereCollider, une rotation arrière et la détection continue dynamique. La gravité est appliquée comme accélération locale. Le panneau et les 32 capsules tangentes de l’arceau suivent le même corps cinématique. Leurs dimensions sont partagées avec le générateur du rendu. Le mouvement latéral suit une sinusoïde réinitialisée au début de chaque manche.

Pour valider un panier, le centre doit arriver d’au-dessus, traverser le plan de l’arceau en descendant à l’intérieur de l’ouverture utile puis franchir un second plan 5,5 cm plus bas. Les intersections sont interpolées entre deux positions successives relatives à l’arceau. Le test tient donc compte de son mouvement, même lorsque les deux seuils sont franchis dans un même pas. Seuls les contacts avec l’arceau ou le panneau invalident le Swish. Le filet est animé et dissipe de l’énergie seulement après validation du panier.

Après un rebond sur la rampe, un tir non validé est classé manqué. Le ballon poursuit son mouvement vers le bas de la machine. La réserve récupère le corps à l’entrée du bac avant, puis replace le modèle dans la file. Un ballon immobilisé peut recevoir une impulsion après résolution du tir. Un second garde-fou récupère les corps hors limites ou coincés très longtemps au fond de la rampe.

## Équilibrage

Sélectionner [Settings.asset](../Assets/Arcade/MiniGames/Basketball/Settings.asset) dans l’inspecteur. Effectuer les changements hors du mode Play puis recharger la scène. Régénérer après modification de la géométrie de l’arceau, du filet ou du rayon du ballon.

| Profil | Distance | Rayon de l’arceau | Sensibilité relative | Déplacement |
| --- | ---: | ---: | ---: | --- |
| Série infinie | 2,16 m | 0,347 m | 0,69 | Fixe puis ±0,39 m |
| Contre-la-montre | 2,50 m | 0,297 m | 1,04 | ±0,43 m à 1,45 rad/s |

| Champs | Valeurs initiales et conséquences |
| --- | --- |
| `duration`, `countdown`, `finalWindow`, `resolution`, `shotLimit` | 60, 1, 10, 3 et 3,6 s. Contrôlent les phases de jeu et les limites des tirs. |
| `firstSpeed`, `speedStep`, `maxSpeed`, `transitionTime`, `endlessTravel` | Départ à 0,55 rad/s, pas de 0,28, plafond à 2,23, transition de 0,20 s, amplitude de 0,39 m. |
| `basket`, `swish`, `bonus` | 2, 3 et 1 point. Les seuils 3 et 5 et facteurs 2 et 3 sont modifiables. |
| `balls`, `activeLimit`, `reload` | 5 ballons, 5 en mouvement, 0,24 s pour armer le suivant. Une durée plus courte favorise le jeu en rafale. |
| `neutralSwipe`, `neutralSpeed`, `speedWeight` | 0,34 hauteur, 1,7 hauteur/s et 32 % de vitesse. Diminuer le dernier réglage si de petites différences de rythme pèsent trop. |
| `startZone`, `startWidth`, `minSwipe`, `gestureWindow` | 41 % inférieurs, 40 % de chaque côté du centre, montée minimale de 6,2 %, durée plafonnée à 0,85 s. |
| `response`, `minPower`, `maxPower` | Courbe adoucie autour du geste médian, puissance relative de 0,67 à 1,31. |
| `horizontal`, `vertical`, `flightTime` | 2, 1 et 0,935 s. Régler la dispersion horizontale, la sensibilité à la puissance et la hauteur d’arc. |
| `radius`, `mass`, `rimTube` | Rayon de 0,157 m, masse de 0,59 kg et rayon du tube de 0,023 m. |
| `gravity`, `frequency`, `speedLimit`, `backspin` | 9,81 m/s², 120 Hz, 10 m/s et 6 rad/s. Le pas fixe est indépendant des 60 images/s visées. |
| `friction`, `damping` | 0,22 et 0,018. Modulent le roulement et la perte de vitesse. |
| `rimBounce`, `boardBounce`, `floorBounce`, `wallBounce` | 0,59, 0,67, 0,46 et 0,46. PhysX retient le maximum avec le coefficient du ballon à 0,32. |
| `effects`, `hapticStrength`, `hapticCooldown` | Intensité visuelle 1, force haptique 0,72, intervalle minimal 0,13 s. Le bouton du menu Pause permet aussi de réduire les effets. |

## Sauvegarde

La clé `arcade.basketball.stats` contient un JSON versionné avec les résultats solo, les duels, l’état de l’entraînement et l’option d’effets réduits. Chaque mode mesure les tirs, paniers, Swish, réussite globale, meilleure précision, meilleure série, records et moyennes par défi. Le champ `hard` conserve le record du Contre-la-montre. Les champs `easy` et `normal` restent dans le JSON. Un nouveau champ `endless` stocke les séries. La moyenne en duel est calculée par manche. Un duel complet compte pour une partie et deux manches. Le premier score reste en mémoire jusqu’à la fin du deuxième tour. Un abandon écarte les résultats des deux joueurs.

Les préférences `arcade.preferences.v0` et les statistiques `arcade.airhockey.stats` conservent leurs clés et leurs formats. Conserver les anciens champs ou migrer explicitement les données en cas de changement de type. Aucun compte, réseau ou stockage distant.

## Génération et vérifications

Les scènes et les assets sont livrés. **Tools > Arcade > Generate Basketball** demande confirmation avant de remplacer les modèles sous `Generated`, la scène et la disponibilité de la fiche. Le générateur garde les réglages existants et les GUID des assets. Si tous les dossiers générés manquent, reconstruire d’abord la salle.

Dans une copie de travail, utiliser la variable `UNITY` du [README](../README.md). La première commande autorise explicitement le remplacement. La deuxième ouvre le mode Play et ferme elle-même Unity une fois les captures terminées.

```sh
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.RoomGenerator.BasketballBatch \
  -replaceBasketball -logFile "$PWD/Logs/basketball-generate.log" -quit
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.BasketballPreview.Batch \
  -logFile "$PWD/Logs/basketball-preview.log"
```

La commande de rendu écrit dans `Logs/Previews/Basketball`. Utiliser aussi `Arcade.Editor.RoomPreview.Batch` pour la fiche et `Arcade.Editor.HockeyPreview.Batch` pour la référence V1. Inspecter les images et les journaux avant de recopier les PNG dans la documentation.

Exécuter les deux suites Unity du README. Les tests EditMode contrôlent le calcul du geste, les règles, les franchissements, la sauvegarde et la déclaration des scènes. Les tests PlayMode utilisent de vrais corps PhysX, des entrées virtuelles, les transitions, les interruptions, les deux manches locales et les revanches. Le test de charge envoie 1 000 tirs par ancien profil physique avec une graine fixe et alterne gestes proches du centre et gestes extrêmes. Il vérifie les limites, le nombre de tirs résolus et le retour des ballons.

### Mesures de la V2

Avec Unity 6000.7.1f1, 35 tests EditMode et 17 tests PlayMode ont réussi, dont les 32 contrôles des versions précédentes. Les 108 matchs Air Hockey simulés se sont terminés. La régénération du module a conservé les 47 fichiers `.meta` à l’identique.

| Difficulté | Tirs | Paniers | Taux | Dont Swish | Manqués | Dégagements |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Facile | 1 000 | 898 | 89,8 % | 640 | 102 | 0 |
| Normal | 1 000 | 688 | 68,8 % | 192 | 312 | 1 |
| Difficile | 1 000 | 215 | 21,5 % | 49 | 785 | 2 |
| Total | 3 000 | 1 801 | 60,0 % | 881 | 1 199 | 3 |

Tous les tirs ont obtenu un résultat et les 3 000 ballons sont revenus dans la réserve. Le test a observé jusqu’à cinq ballons actifs sans dépassement des limites contrôlées. Les trois dégagements sont intervenus sur des corps restés presque immobiles. Le premier réglage réagissait aussi à certains roulements lents. La condition combine maintenant vitesse et déplacement, et un tir doit être résolu avant toute impulsion de dégagement.

Quatre gestes sur cinq dans cette série sont proches du centre. Le programme ne cherche pas à anticiper le mouvement latéral. Les résultats servent de point de comparaison avec les mêmes gestes après une modification. La physique de contact peut produire de petites variations selon le matériel.

Le contrôle de six revanches vérifie le nombre de modèles, de sources audio et la réutilisation de la réserve. Une mesure de mémoire et de fluidité sur une longue session reste à effectuer sur appareil.

### Builds vérifiés

Le build macOS Apple Silicon est fourni localement dans `Builds/Arcade-V2-macOS-arm64.zip`. La signature locale a été vérifiée sur l’application extraite. Pour le reconstruire, sélectionner macOS et l’architecture Apple Silicon dans Build Profiles, conserver les mêmes scènes et choisir un nouveau dossier de sortie.

L’export iOS a compilé dans Xcode en Debug pour une destination iOS générique, sans signature. Le binaire conserve l’identifiant de la V1 et iOS 16.0 minimum. Xcode signale notamment des API Unity dépréciées, une cible iOS 11 pour certains objets intermédiaires IL2CPP et l’absence de l’icône App Store 1024 × 1024 nécessaire à une distribution. Les symboles natifs n’ont pas été envoyés à Unity Cloud. Les journaux, les rapports XML et la synthèse Xcode se trouvent localement dans `Logs/ArcadeV2`. Les builds et les journaux sont exclus de Git.

## Installation et validation iPhone

Ouvrir `Builds/iOS-V3.1/Unity-iPhone.xcodeproj`. Dans **Unity-iPhone**, vérifier la signature automatique avec la même équipe, sélectionner l’iPhone puis lancer **Run** par-dessus l’application existante. Conserver la version précédente installée jusqu’à la mise à jour pour garder les données locales.

Pour réexporter, utiliser Unity 6000.7.1f1 avec le module iOS et le profil iOS, Metal et IL2CPP. Garder la salle en première scène, puis les trois jeux dans la liste de build. L’identifiant `com.guillaumeminault.arcade`, l’équipe et la signature automatique sont inscrits dans les réglages Unity. Le minimum reste iOS 16.0. Exporter dans un nouveau dossier distinct de ceux des versions précédentes.

Les mesures sur iPhone restent à réaliser. Contrôler la restauration des réglages et des statistiques V1, la précision des gestes courts et longs, le rythme de retour, les tirs avec le panneau, la difficulté du panier mobile et le passage du téléphone. Tester la pause au changement d’application, les vibrations et le son hors mode silencieux. Examiner les marges, le coût CPU et GPU, les allocations et la chauffe en visant 16,7 ms par image. Les simulations servent à détecter les régressions et n’estiment pas le taux de réussite d’un joueur humain.

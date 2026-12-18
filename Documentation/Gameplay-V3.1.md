# Arcade V3.1 · Gameplay et sensations de jeu

Cette version se concentre sur le [Basketball](Basketball.md) et le [Flipper](Pinball.md). La salle et l’Air Hockey gardent leurs fichiers et leur comportement de la V3. Les paramètres de signature et les clés de sauvegarde sont conservés. Le périmètre de la V4 reste inchangé.

## Rendus et vidéos

| Défis de Basketball | Gain au panier | Début du mouvement | Sorties du Flipper |
| --- | --- | --- | --- |
| ![Choix du défi](Previews/Basketball/Modes.png) | ![Gain numérique](Previews/Basketball/Combo.png) | ![Dix réussites](Previews/Basketball/Tier.png) | ![Batteurs et sorties](Previews/Pinball/Playing.png) |

Les vidéos montrent de vraies simulations Unity avec des commandes programmées. Elles sont muettes et encodées en H.264, 540 × 1 170 à 30 images/s. La fréquence de la vidéo est indépendante de la cible d’affichage de l’application.

- [Contre-la-montre, 11 s](Previews/Gameplay/Basketball.mp4) montre la visée sur arceau mobile et les gains près du filet.
- [Série infinie, 12 s](Previews/Gameplay/Streak.mp4) montre le passage à dix paniers, la mise en mouvement et la fin au premier échec.
- [Neon Galaxy, 15 s](Previews/Gameplay/Pinball.mp4) montre le lancement, la trajectoire et les interventions des batteurs.

Pour reproduire les prises, ajouter `-gameplayVideo` aux commandes de rendu de chaque jeu. Les images successives apparaissent sous `Logs/Previews/Basketball/Frames`, `Logs/Previews/Basketball/Streak` et `Logs/Previews/Pinball/Frames`. Utiliser un dossier de prévisualisation vide si la durée de la séquence change.

## Basketball

| Paramètre | Contre-la-montre | Série infinie |
| --- | --- | --- |
| Objectif | Marquer en 60 secondes | Enchaîner les paniers jusqu’au premier échec |
| Profil de départ | Ancien Difficile | Ancien Facile |
| Préparation | 1 s dans le HUD, contre 3 s auparavant | Immédiate |
| Tirs | Jusqu’à 5 ballons, réarmement en 0,24 s | Un seul tir en attente. Lancer suivant possible dès la réussite hors changement de vitesse |
| Score | 2 ou 3 points, multiplicateurs et bonus final conservés | +1 à chaque réussite |
| Panier | ±0,43 m en continu à 1,45 rad/s | Fixe puis ±0,39 m. Premier mouvement à 10 paniers |
| Record | Les records de l’ancien profil mobile sont repris | Nouveau compteur indépendant |

Le panier accélère en Série infinie tous les dix paniers. Les [réglages](../Assets/Arcade/MiniGames/Basketball/Settings.asset) fixent la première vitesse à 0,55 rad/s, l’incrément à 0,28 et la limite à 2,23 à partir de 70 paniers. Une transition de 0,20 s entre deux tirs préserve la continuité de la trajectoire. Les paramètres de lancer restent identiques. Chaque joueur d’un duel local repart du même état.

L’affichage en jeu se limite au score ou à la série, au record, au temps si nécessaire et à la pause. La valeur réellement attribuée apparaît pendant 0,38 s à côté du panier. Le son, les vibrations et l’éclairage accompagnent toujours les paniers. Les statistiques solo et locales gardent les anciens compteurs, y compris les résultats Facile et Normal.

## Flipper

Les valeurs de vitesse utilisent les unités de plateau par seconde. La gravité effective est la projection de la gravité configurée sur le plan. Les [réglages](../Assets/Arcade/MiniGames/Pinball/Settings.asset) pilotent les forces et les délais. [PinballLayout](../Assets/Arcade/MiniGames/Pinball/Runtime/PinballLayout.cs) définit la géométrie commune aux contacts et aux modèles.

| Paramètre | V3 | V3.1 |
| --- | ---: | ---: |
| Vitesse moyenne mesurée | 9,8288 | 6,4670 (−34,2 %) |
| Vitesse de lancement | 18,5 à 24 | 14,7 à 18,6 |
| Plafond de vitesse | 25 | 20 |
| Pente | 7° | 6° |
| Gravité du modèle | 94 | 63 |
| Accélération sur le plan | 11,46 | 6,59 |
| Résistance au roulement | 0,078 | 0,087 |
| Friction tangentielle au contact | 0,021 | 0,038 |
| Restitution de base acier / caoutchouc | 0,79 / 0,83 | 0,75 / 0,78 |
| Impulsion des bumpers / slingshots | 11,60 / 9,65 | 8,60 / 7,24 |
| Longueur axe à pointe | 1,34 | 1,11 (−17,2 %) |
| Ouverture centrale au repos, bords arrondis déduits | 0,655 | 1,072 |
| Coefficient de frappe | 0,91 | 0,81 |
| Montée / retour du batteur | 66 / 108 ms | 66 / 108 ms |
| Retour de la bille suivante | 1,05 s | 0,62 s |

La restitution des rails et des renvois diminue jusqu’à 0,08 de plus sur un choc rapide. Le pas fixe de 180 Hz, les sous-pas adaptatifs et la durée de frappe restent inchangés. La retenue d’une bille pendant quatre secondes suivie d’un relâchement est testée. Les sorties physiques derrière les batteurs sont signalées par des chevrons rouges. L’accès dépend des rebonds et de la géométrie des protections. Les trois billes, la protection de début de bille, les missions, les combos et les multiplicateurs restent actifs.

### Comparaison des parties simulées

Les deux séries utilisent les mêmes 360 graines, la même cadence de commande à 60 Hz et la même stratégie. Un quart des parties se déroule sans intervention des batteurs. Les autres réagissent à la position de la bille avec des appuis parfois manqués. Les trajectoires différentes produisent des commandes différentes. La moyenne est calculée sur la norme de la vitesse à chaque pas de bille active. Le délai de service et la pause en sont exclus.

| Indicateur | V3 | V3.1 |
| --- | ---: | ---: |
| Parties terminées | 360/360 | 360/360 |
| Lancements | 1 159 | 1 113 |
| Sauvetages au lancement | 79 | 33 |
| Pertes centrales | 1 080 | 981 |
| Pertes latérales gauche / droite | 0 / 0 | 55 / 44 |
| Temps actif moyen par partie | 111,2 s | 52,5 s |
| Missions accomplies | 8 677 | 1 460 |
| Impulsions de déblocage | 11 | 1 |
| Remises en circulation forcées | 0 | 0 |
| Positions ou vitesses hors limites | 0 | 0 |

Les sorties latérales représentent **9,2 % des pertes**. Le premier tracé en provoquait près de 50 %. Le réglage final favorise le retour vers les batteurs. Les parties du contrôleur simulé ont nettement raccourci et il réussit moins de missions. C’est le principal point d’équilibrage à surveiller avec des joueurs sur iPhone. Les statistiques de simulation ne prédisent pas la durée d’une partie humaine.

## Validation

Les tests ont été exécutés avec Unity 6000.7.1f1 sur Mac dans une copie isolée du projet. Les résultats XML, le relevé de référence V3 et les journaux de contrôle sont disponibles localement sous `Logs/ArcadeV3.1`.

| Vérification | Résultat |
| --- | --- |
| EditMode | 54 réussites sur 54 |
| PlayMode | 22 réussites sur 22 |
| Air Hockey | 108 matchs simulés. Les tests de contrôles, de navigation et de revanches passent. |
| Basketball | 3 000 tirs sur les trois profils historiques. Tous résolus et revenus, aucun pas invalide. Les deux nouveaux parcours solo et duel sont également couverts. |
| Flipper | 360 parties complètes, aucun score incohérent, 3 405 082 pas de simulation. Les trois cadences de contrôle de 30, 60 et 120 images/s concordent sur le scénario testé. |

Les tests supplémentaires portent sur le verrouillage du deuxième tir, la fin sur échec ou expiration du tir, la progression jusqu’au plafond, les anciens records, le passage de téléphone après dix réussites en Série infinie, chaque sortie latérale et la retenue sur batteur. Les tests des anciens menus ont été adaptés aux deux défis. Les tests de l’Air Hockey sont inchangés.

Le diagnostic du Flipper avec le profil Mobile sur Apple M1 Pro donne 2,82 ms en moyenne sur 60 rendus Metal à 900 × 1 950 après huit images de chauffe. La mesure comprend l’avancement du jeu, le Canvas, la caméra et une relecture synchronisée d’un pixel. L’essai porte sur le rendu hors écran sur Mac. Les 60 images/s sur iPhone restent un objectif.

## Compilation iOS

Unity a exporté les cinq scènes du projet dans `Builds/iOS-V3.1` avec zéro erreur et un avertissement concernant l’envoi des symboles natifs à Unity Cloud. Les fichiers de la salle générée, du contrôleur de salle et de l’Air Hockey ont été comparés à la V3 et sont identiques. Les 29 captures des deux jeux ont été vérifiées par comparaison avec les fichiers produits par Unity.

Xcode 27.3 et le SDK iOS 27.3 ont compilé **Unity-iPhone** pour une destination iOS générique, en Debug, sans signature pour le contrôle. Le binaire arm64 confirme iOS 16.0 minimum, le portrait et `com.guillaumeminault.arcade`. L’export livré conserve la même équipe et la signature automatique. Ses 3 915 fichiers sont identiques à ceux de la copie compilée. Les anciens exports restent disponibles.

Xcode avertit que certains objets intermédiaires IL2CPP ciblent encore iOS 11, que des API Unity sont dépréciées et que des scripts de génération ne déclarent pas leurs sorties. L’icône App Store 1 024 × 1 024 reste à fournir avant distribution. Le détail figure dans `Logs/ArcadeV3.1/xcode-summary.txt`. Aucune installation ni mesure matérielle sur iPhone n’a été réalisée.

## Essais sur iPhone

1. Relever les records et volumes de l’installation actuelle. Ouvrir `Builds/iOS-V3.1/Unity-iPhone.xcodeproj`, sélectionner la cible **Unity-iPhone**, conserver la signature automatique avec la même équipe, choisir l’appareil et lancer **Run** sans désinstaller l’application.
2. Contrôler les statistiques existantes. Vérifier la reprise du record Difficile en Contre-la-montre, les records indépendants en Série infinie et les données de l’Air Hockey.
3. Enchaîner les tirs sur le panier mobile et marquer dans les dix dernières secondes. Vérifier que les gains restent lisibles sans cacher la balle. Essayer de lancer deux ballons en Série infinie et contrôler la transition à 10 et 20 paniers, puis le premier raté.
4. Essayer les deux modes en duel, rejouer, interrompre une partie et revenir dans la salle. Vérifier la remise à zéro du panier et la conservation des résultats après relance.
5. Sur le Flipper, comparer les lancers courts et longs, retenir la bille, essayer un tir fort et vérifier le suivi des deux pouces. Sur plusieurs parties, relever les pertes centrales et latérales et la facilité à terminer les missions.
6. Mesurer la latence tactile, la mémoire, la chauffe et le budget CPU et GPU de 16,7 ms par image sur appareil. Vérifier les marges, le mode silencieux, les vibrations et la reprise après interruption.

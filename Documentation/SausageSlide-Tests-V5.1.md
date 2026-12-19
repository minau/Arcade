# Sausage Slide · Essais V5.1

[Aperçu du départ](Previews/Slide-V5.1/Biscuits.png) · [Le premier virage](Previews/Slide-V5.1/Slalom.png) · [Récompense](Previews/Slide-V5.1/Pickup.png) · [Moka](Previews/Moka/Smile.png) · [Réglages](SausageSlide.md)

## Dix premières secondes

Le pilote automatique vise le prochain passage libre avec une correction liée à la vitesse latérale. Les temps sont mesurés dans le modèle à 120 Hz, à partir de la mise en mouvement. Les deux parcours présentent des virages opposés.

| Graine | Congère à 31 m | Sapin à 63 m | Décollage | Distance à 10 s | Biscuits | Rangées complètes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 457 | 2,35 s | 4,83 s | 7,38 s | 136 m | 9 | 1 |
| 208 | 2,48 s | 5,08 s | 7,77 s | 130 m | 9 | 1 |

Sur les deux parcours, garder la luge tout droit mène au sapin. Le pilote termine les dix premières secondes avec un saut réussi. Le ressenti au doigt reste à vérifier.

## Contrôles Unity

Les deux suites complètes ont été exécutées sous Unity 6000.7.1f1 sur Mac dans une copie du projet. Les rapports XML et les journaux locaux se trouvent dans `Logs/ArcadeV5.1`.

| Suite | Résultat | Contrôles |
| --- | ---: | --- |
| [EditMode](../Assets/Arcade/Tests/SlideTests.cs) | 111/111 | Les deux départs, 500 points pour trois biscuits, bonus unique, rangée incomplète, combo, sauvegarde V5.0, remise à zéro, génération des biscuits, autres jeux et réseau |
| [PlayMode](../Assets/Arcade/Tests/PlayMode/SlideFlowTests.cs) | 29/29 | Navigation, tutoriel et gestes simulés, pause, revanche, retour en salle, commandes identiques à deux cadences et autres jeux |

Les contrôles de placement sur 140 sections vérifient l’espacement, les limites de piste, le dégagement près des obstacles et l’absence de biscuits dans les réceptions. Un autre test de géométrie a couvert 9 810 m avec 37 tremplins et un intervalle minimum planifié de 1,13 s. L’essai d’endurance a atteint 10 814 m avec 41 sauts.

À commandes identiques, la graine 257 donne les mêmes positions à 1 mm près, le même score et le même nombre de biscuits à 30 et 60 images/s simulées. Ce contrôle vérifie la simulation. Les [mesures de performances V5.0](SausageSlide-Tests.md) restent propres à cette version.

Un essai distinct, avec un pilote qui vise les biscuits toutes les 100 ms, a obtenu les 16 biscuits des quatre rangées sur chaque départ. Le build iOS 5.1 a compilé sous Unity et Xcode. L’export reste disponible sous `Builds/iOS-V5.1`.

## Essai à la main

1. Vérifier les records existants et l’affichage du sourire de Moka. Démarrer en suivant les trois premiers biscuits. Le dernier doit afficher +300, bonus compris.
2. Changer de côté après la congère en suivant les biscuits, puis rejoindre la rampe ou la contourner. Vérifier la lisibilité des obstacles derrière la rangée sur téléphone et tablette.
3. Laisser passer un biscuit. Les gains déjà acquis restent au score. Vérifier la réaction des oreilles et de la queue au prochain ramassage, les notes et les vibrations selon les réglages.
4. Terminer et relancer. Le compteur de la descente doit revenir à zéro. Vérifier les cumuls après fermeture et réouverture de l’application.

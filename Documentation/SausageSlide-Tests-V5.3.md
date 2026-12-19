# Sausage Slide · Essais V5.3

[Tir sur la piste](Previews/Slide/Snowball.png) · [Tir sur le câble](Previews/Slide/CableShot.png) · [Voie centrale](Previews/Slide/CenterLane.png) · [Vue tablette](Previews/Slide/CenterTablet.png) · [Réglages](SausageSlide.md)

## Contrôles Unity

Les deux suites ont été exécutées sous Unity 6000.7.1f1 sur Mac dans une copie de travail. Les journaux et les rapports XML se trouvent dans `Logs/ArcadeV5.3`.

| Suite | Résultat | Ce qui a été vérifié |
| --- | ---: | --- |
| [EditMode](../Assets/Arcade/Tests/SlideTests.cs) | 125/125 | Tirs, trois couloirs sur le câble, ravins à gauche et à droite, commande bloquée pendant la rotation, reprise, génération, score, autres jeux et réseau |
| [PlayMode](../Assets/Arcade/Tests/PlayMode/SlideFlowTests.cs) | 29/29 | Pilotage tactile simulé, animation après le choc, résultat unique, trois revanches, déroulement à 30 et 60 images/s simulées, autres machines |

Une dernière retouche du marquage latéral a été suivie d’un nouveau rendu et d’une nouvelle exécution des deux tests PlayMode de Sausage Slide. Les deux ont réussi. Les aperçus sont des rendus Unity aux formats téléphone et tablette.

## Observations

- Sur la graine 457, le premier tir passe vers 230 m, le premier bord ouvert se trouve à droite et la rampe du télésiège est à environ 369 m. Sur la graine 208, le côté du premier précipice est inversé.
- Le test de géométrie a contrôlé 10 485 m et 31 tremplins. Le pilote automatique a parcouru 11 134 m avec 33 réceptions. Ces essais vérifient les trajectoires contrôlées et les collisions.
- La caméra suit [la chute latérale](Previews/Slide/CliffFall.png), [la chute après une rampe manquée](Previews/Slide/Fall.png) ou [le choc](Previews/Slide/Impact.png) pendant 1,06 seconde. Les statistiques sont comptées dès la fin de la simulation.

## Livraison iOS

Unity et Xcode ont compilé la V5.3 pour appareil. L’export séparé se trouve dans `Builds/iOS-V5.3/Unity-iPhone.xcodeproj`. La signature de développement et l’identifiant `com.guillaumeminault.arcade` ont été vérifiés. Les services Bonjour, le minimum iOS 16 et les clés de sauvegarde sont conservés. Le code de mesure automatique est exclu de l’application livrée.

Unity a signalé que les symboles natifs ne seraient pas transférés au cloud. Xcode a émis des avertissements de compatibilité libc++, de symboles et d’API obsolètes dans le code généré. L’icône App Store de 1 024 pixels reste à fournir avant publication.

La mise à jour sans désinstallation a réussi sur l’iPhone 12. La version installée et le processus après lancement ont été contrôlés. L’iPad était indisponible. Le ressenti au doigt et les performances réelles de la V5.3 restent à évaluer.

## Essai à la main

1. Rejoindre un bord enneigé et relâcher le doigt. Après le [tête-à-queue](Previews/Slide/Spin.png), tester la reprise de direction. Refaire le geste sur le côté signalé d’un [ravin](Previews/Slide/CliffApproach.png) pour vérifier la différence.
2. Sur la piste, quitter la mire rouge ou se baisser. Sous le télésiège, viser les anneaux verts et essayer la voie centrale. Vérifier la lisibilité du tir et du câble pendant le changement de voie.
3. Rater un saut puis percuter un sapin lors de la revanche. Vérifier le cadrage de chaque animation, le retour au bilan, le compteur de parties et la conservation des records.
4. Évaluer les gestes, le son et les vibrations, puis mesurer le temps par image sur les appareils.

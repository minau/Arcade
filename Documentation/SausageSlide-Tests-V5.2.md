# Sausage Slide · Essais V5.2

[Départ](Previews/Slide-V5.2/Biscuits.png) · [Ravin](Previews/Slide-V5.2/Jump.png) · [Branche](Previews/Slide-V5.2/Branch.png) · [Télésiège](Previews/Slide-V5.2/Chairlift.png) · [Double score](Previews/Slide-V5.2/Double.png) · [Réglages](SausageSlide.md)

## Contrôles automatisés

Unity 6000.7.1f1 sur Mac a exécuté les deux suites dans une copie de travail. Les rapports XML et les journaux locaux sont dans `Logs/ArcadeV5.2`.

| Suite | Résultat | Contrôles |
| --- | ---: | --- |
| [EditMode](../Assets/Arcade/Tests/SlideTests.cs) | 117/117 | Génération, couloirs, décollage et chute, turbo au-dessus du ravin, branche manquée, accrochage puis trois esquives ou collision, atterrissage, rareté et expiration des pouvoirs, statistiques et autres jeux |
| [PlayMode](../Assets/Arcade/Tests/PlayMode/SlideFlowTests.cs) | 29/29 | Glissement vers le bas simulé avec Input System, pilotage, pause, interruption, revanche, nombre d’os et score à 30 et 60 images/s simulées, navigation et autres machines |

Les aperçus proviennent du rendu Unity avec des cadrages téléphone et tablette. Les tests à deux cadences comparent le déroulement de la partie. Ils ne mesurent pas la fréquence d’affichage sur appareil.

## Rythme du départ

Le pilote automatique fait un détour pour la première rangée, revient vers le passage libre et se baisse à l’approche d’une branche. Les durées partent de la mise en mouvement.

| Graine | Congère | Sapin et tronc | Premier décollage | Distance à 10 s | Os à 10 s |
| --- | ---: | ---: | ---: | ---: | ---: |
| 457 | 1,73 s | 3,56 s | 5,47 s | 187 m | 3 |
| 208 | 1,79 s | 3,68 s | 5,66 s | 182 m | 3 |

Le pilote qui vise seulement les passages réservés ne ramasse aucun des trois premiers biscuits sur ces deux départs. Le départ est plus rapide et les rangées moins fréquentes que dans les [essais V5.1](SausageSlide-Tests-V5.1.md).

## Parcours et bonus

Sur les 240 sections testées avec la graine 257, le générateur a placé 30 rangées, soit 98 biscuits dont 2 turbos et 4 doubles scores. Ces nombres varient selon le parcours. Le test de géométrie a contrôlé 10 526 m, 31 tremplins et un intervalle planifié minimal de 1,13 s à l’allure de référence. Une descente automatisée a parcouru 11 116 m avec 33 réceptions.

## Livraison iOS

L’export `Builds/iOS-V5.2/Unity-iPhone.xcodeproj` et la compilation Xcode Debug pour appareil ont réussi. La vérification de signature a confirmé le profil de développement existant, l’identifiant `com.guillaumeminault.arcade` et la version 5.2. Le minimum iOS 16 et les deux services Bonjour sont conservés. Les sources du projet et celles testées correspondent. Le code de mesure automatique est exclu de l’application livrée.

Unity a signalé que les symboles natifs ne seraient pas envoyés au cloud. Xcode signale des avertissements de compatibilité libc++, des API obsolètes dans le code généré et l’icône App Store de 1 024 pixels à fournir avant publication.

L’iPhone 12 a reçu la mise à jour sans désinstallation. Le lancement, la version installée et la présence du processus après démarrage ont été vérifiés. L’iPad était indisponible. Aucune mesure de fluidité sur appareil ni partie au doigt n’a été réalisée pour la V5.2.

## Validation au doigt

- Essayer le détour vers les biscuits puis revenir vers la première congère. Comparer les deux sens de virage.
- Manquer volontairement le tremplin puis le viser à la revanche. Contrôler la lisibilité de l’autre rive et la transition vers la réception.
- Glisser vers le bas en continuant à tourner, puis vérifier le passage sous la branche. Sur le câble, suivre les trois indications latérales et vérifier le retour sur la piste.
- Vérifier le rythme sous turbo et la lisibilité du compte à rebours. Tester une pause pendant un pouvoir puis relancer une partie et contrôler les records.
- Mesurer la fluidité sur téléphone et tablette en particulier lors des passages suspendus. Les [mesures V5.0](SausageSlide-Tests.md) restent propres à cette version.

# Sausage Slide · Essais V5.0

## 1. Fonctionnement

Les suites de Unity 6000.7.1f1 ont été exécutées dans une copie de travail, avec les mêmes sources, scènes et configurations de jeu que le projet livré. Les archives locales des rapports et des journaux sont dans `Logs/ArcadeV5.0`.

| Suite | Résultat | Couverture |
| --- | --- | --- |
| EditMode, `Arcade.Tests` | 106/106 | [Courbes, couloirs libres, contacts, sauts, vitesse, scores](../Assets/Arcade/Tests/SlideTests.cs), génération des cinq bornes, sauvegardes, règles des jeux et réseau |
| PlayMode, `Arcade.PlayTests` | 29/29 | [Navigation et pilotage](../Assets/Arcade/Tests/PlayMode/SlideFlowTests.cs), événements tactiles simulés, pause, interruption simulée, redémarrage, trois revanches, retrait de l’écharpe, essais des autres jeux |
| Build Mac de développement | Réussi | Tests de la salle partagée dans deux processus |
| Export Unity pour iOS | Réussi | Metal, IL2CPP, scènes et services Bonjour. Unity a signalé que les symboles natifs ne seraient pas transférés au cloud |

La compilation Xcode Debug pour appareil iOS a réussi. Le projet livré dans `Builds/iOS-V5.0/Unity-iPhone.xcodeproj` conserve iOS 16 minimum, la signature automatique, l’identifiant `com.guillaumeminault.arcade`, la description réseau et les deux services Bonjour. Le numéro de version affiché est 5.0. La signature de l’application a été vérifiée. Le journal Xcode contient des avertissements de compatibilité libc++ pour la chaîne IL2CPP et des API dépréciées dans les sources générées par Unity. Xcode signale aussi l’absence d’icône App Store de 1 024 × 1 024 pixels. Elle reste à fournir avant une publication en boutique.

La séquence de commande à 30 et 60 images/s a donné la même distance, la même position latérale et le même score sur la graine 257. Les contrôles de génération ont parcouru 9 864 m sur la graine 878. Les limites se raccordent en position, direction et pente. Les 37 tremplins rencontrés étaient suivis d’une zone sans obstacle. L’intervalle minimum planifié a été de 1,130 s. Ce contrôle vérifie les contraintes sur le parcours testé. Il ne prouve pas qu’un joueur voit chaque obstacle pendant cette durée sur toutes les graines.

## 2. Équilibrage

Le pilote automatique vise le prochain passage réservé et tient compte de la vitesse latérale. Pour comparer les inerties, il corrige sa commande toutes les 100, 400 ou 650 ms. Quatre graines de 452 à 455 ont été testées par réglage avec un plafond de cinq minutes par essai. Les deux cadences les plus rapides ont atteint ce plafond avec les trois réglages. La correction toutes les 650 ms permet de mieux les distinguer.

| Réponse latérale | Durée moyenne à 650 ms | Distance maximale à 650 ms |
| --- | ---: | ---: |
| 5,2 | 102,5 s | 3 534 m |
| **7,6** | **87,9 s** | **2 433 m** |
| 11 | 53,1 s | 1 535 m |

Le réglage intermédiaire favorise les corrections plus rapides que 5,2 tout en réduisant les dépassements de trajectoire constatés avec le pilote lent à 11. Ce pilote lit la géométrie à l’avance et ne simule ni la perception ni le temps de décision humain. La durée visée de 45 s à 3 min reste à confirmer avec des joueurs.

Le test d’endurance sur la graine 457 a exécuté 44 000 pas, soit environ 367 secondes simulées. Il a parcouru 10 772 m, réussi 39 sauts et obtenu 139 823 points. La vitesse est restée plafonnée et le même ensemble de neuf sections a été recyclé. Il s’agit du modèle de jeu sans coût de rendu.

## 3. Lisibilité et sensations

Les rendus ont été calculés par Unity, avec marges iOS simulées. Le premier cadrage coupait le museau dans le menu et cachait l’entrée des tremplins. Le menu recule sur les formats étroits, la caméra de course place Moka plus bas et les indicateurs du tutoriel restent au-dessus de la trajectoire. Les variations bleutées de la neige, les ombres de contact et les chevrons des rampes renforcent la lecture du terrain. Le cadrage du résultat a aussi été reculé sur tablette.

- [Téléphone compact](Previews/Slide/Compact.png), [menu tablette](Previews/Slide/TabletMenu.png), [descente tablette](Previews/Slide/Tablet.png), [résultat tablette](Previews/Slide/TabletResult.png)
- [Menu](Previews/Slide/Menu.png), [tremplin](Previews/Slide/Ramp.png), [virage](Previews/Slide/Curve.png), [saut](Previews/Slide/Jump.png), [passage difficile](Previews/Slide/Expert.png), [résultat](Previews/Slide/Finish.png)
- [Studio de Moka](Moka.md) et [guide de jeu](SausageSlide.md)

Les aperçus fixes de la salle, de l’Air Hockey, du Basketball et du Flipper ont aussi été recalculés et inspectés. Les journaux ne signalent aucune erreur de compilation des shaders du projet.

## 4. Mesures physiques et régressions

### iPhone 12

Test exécuté sur iPhone 12 physique, GPU Apple A14, à 1 170 × 2 532. La [sonde](../Assets/Arcade/Validation/SlideCheck.cs) est activée dans un build iOS de mesure temporaire. Elle remplace la lecture tactile par un pilote déterministe. La scène, le rendu, les effets et l’audio sont actifs. Aucun score n’est sauvegardé. Après 90 images d’échauffement par section, la sonde relève 900 intervalles d’image. Une avance accélérée du modèle permet d’atteindre la portion difficile entre les deux séries. Le journal court est enregistré dans `Logs/ArcadeV5.0/iPhone12.txt`.

| Section et distance finale | Images/s | Médiane | 95e centile | Intervalles > 22 ms | Mémoire allouée par Unity en fin de fenêtre |
| --- | ---: | ---: | ---: | ---: | ---: |
| Début, 212 m | 59,84 | 16,71 ms | 17,11 ms | 0/900 | 79,9 Mio |
| Technique, 3 552 m | 59,84 | 16,72 ms | 17,19 ms | 0/900 | 80,0 Mio |

Les variations de mémoire allouée rapportées par Unity sont de −45 Kio et +20 Kio. Aucune collecte de génération 0 n’a été observée sur ces fenêtres. Le marqueur final `SLIDE CHECK OK` a été obtenu avant la fermeture de la console par son délai de 58 secondes. Ces intervalles mesurent la cadence du moteur. Ils ne séparent pas CPU et GPU et ne permettent pas de conclure sur la chauffe ou l’autonomie à long terme. La mesure précède le dernier ajustement de cadrage sur l’écran de résultat. La version de livraison exclut la sonde.

### Installation finale

L’application signée V5.0 a été installée par mise à jour sur l’iPhone 12, sans désinstallation. Le lancement et la présence du processus de cette version après le démarrage ont été confirmés. Les mesures de cadence ci-dessus proviennent de l’exécutable instrumenté précédent.

L’iPad Air 11 pouces M4 appairé est resté indisponible. La tentative de connexion directe a renvoyé l’erreur CoreDevice 1011. Aucune installation ni mesure physique sur iPad. Les vues tablette sont des rendus Unity à 1 024 × 1 366 avec marges simulées.

### Duels de régression

Les deux processus sur le même Mac ont utilisé l’adresse IPv4 annoncée par Bonjour. Les suites Air Hockey normale et dégradée ont chacune terminé deux duels, une revanche et un contrôle d’interruption. Le scénario Basketball et Flipper a terminé cinq matchs, celui de Neon Reflex trois. Tous les processus ont renvoyé le code 0. Le réseau dégradé utilise le simulateur du transport. Aucun test entre deux appareils physiques n’est déduit de ces résultats.

### Validation humaine restante

Vérifier sur plusieurs vraies descentes la précision du geste, les changements d’adhérence, la visibilité en sortie de virage, le confort des sauts, le volume, les vibrations et l’envie de rejouer. Comparer les distances et les causes de défaite entre joueurs débutants et habitués. Essayer également le retour après un appel et vérifier les scores antérieurs des quatre autres jeux. Le plaisir ressenti par rapport au Basketball reste une appréciation humaine.

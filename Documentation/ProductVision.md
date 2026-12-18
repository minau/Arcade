# La salle personnelle d’Arcade

Arcade doit permettre à chaque joueur de construire sa propre salle, d’y retrouver ses jeux favoris et, à terme, d’inviter d’autres joueurs à découvrir ses collections. La [feuille de route](../ROADMAP.md) distingue les versions livrées des évolutions prévues.

## Liberté de jouer

- Tous les mini-jeux restent gratuits, accessibles sans limite et rejouables immédiatement.
- Aucune énergie, vie payante ou attente entre deux parties. Les trois billes du [Flipper](Pinball.md) font partie des règles d’une partie.
- Aucun avantage compétitif payant. Les performances dépendent des mêmes règles pour tous.
- Aucune publicité imposée, y compris au lancement, entre deux parties ou au retour à la salle.

## Progression et collections

Les joueurs gagneront des **tickets** en jouant et pourront les dépenser en objets cosmétiques. Une seconde monnaie premium, provisoirement appelée **Gold**, donnera accès à certains objets exclusifs.

La personnalisation couvrira les murs, les sols, les plafonds, les éclairages, les meubles, les décorations et les machines. Chaque mini-jeu aura aussi ses propres apparences. Des collections thématiques complètes pourront associer le décor de la salle, l’habillage extérieur d’une machine et des éléments de jeu assortis. À terme, les joueurs pourront visiter les salles des autres joueurs et montrer leurs collections.

Les publicités récompensées resteront facultatives. Le joueur pourra notamment choisir de doubler ses tickets après une partie. Les achats intégrés permettront d’acquérir des monnaies ou des collections premium. Le refus d’une offre laissera intact l’accès au jeu, à la récompense de base et au bouton de revanche.

## Décisions d’architecture en V3

| Domaine | Choix actuel | Évolution envisagée |
| --- | --- | --- |
| Résultat | Le Flipper publie un [résultat immuable](../Assets/Arcade/Core/GameResult.cs) identifié par partie terminée. Les points restent propres au jeu. | Un service commun déterminera les récompenses de tous les jeux et utilisera l’identifiant pour éviter un double crédit. |
| Présentation | La fiche et le bilan fonctionnent hors ligne. Le bilan expose son panneau à la présentation. | Un gain et une action facultative pourront s’afficher lorsque les services correspondants fonctionneront. |
| Apparences | Le [thème Neon Galaxy](../Assets/Arcade/MiniGames/Pinball/NeonGalaxy.asset) associe des identifiants stables aux éléments visuels et sonores. | Un même emplacement pourra afficher un autre élément de collection. La masse, les dimensions utiles, les collisions, les forces, la difficulté, les chances de réussite et le score resteront indépendants de l’apparence. |

La V3 se limite au jeu local, à ses statistiques et à ces points d’intégration. Les monnaies, les récompenses, l’inventaire commercial, la boutique, les SDK publicitaires et d’achat, les comptes et les visites restent à développer ultérieurement.

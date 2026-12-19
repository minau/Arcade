namespace Arcade.Shared
{
    public static class Copy
    {
        public const string Title = "ARCADE";
        public const string Prizes = "PRIZES";
        public const string Select = "Touchez une machine";
        public const string Center = "Recentrer";
        public const string Back = "Retour";
        public const string Settings = "Paramètres";
        public const string Master = "Volume général";
        public const string Music = "Musique";
        public const string Effects = "Effets sonores";
        public const string Haptics = "Vibrations";
        public const string Done = "Terminé";
        public const string Soon = "Bientôt disponible";
        public const string Play = "Jouer";
        public const string HockeyTitle = "AIR HOCKEY";
        public const string Solo = "Solo", Local = "Deux joueurs", Stats = "Statistiques";
        public const string Easy = "Facile", Normal = "Normal", Hard = "Difficile", Level = "DIFFICULTÉ";
        public const string Pause = "Pause", Resume = "Reprendre", Restart = "Recommencer";
        public const string Leave = "Retour à la salle", Abandon = "Abandonner ?", Cancel = "Annuler";
        public const string LostProgress = "La partie en cours ne sera pas comptabilisée.";
        public const string Victory = "Victoire !", Defeat = "Défaite", Replay = "Rejouer";
        public const string Winner = "Joueur {0} vainqueur", Record = "Nouveau record de vitesse !";
        public const string Goal = "BUT !", Serve = "À vous !", ServeAI = "Engagement IA";
        public const string Player = "Joueur {0}", ServePlayer = "Service J{0}", You = "Vous", Bot = "IA";
        public const string FirstTo = "Premier à {0} buts", Time = "Durée  {0}";
        public const string Games = "Parties terminées", SoloGames = "Parties solo", WinLoss = "Victoires / défaites";
        public const string WinRate = "Taux de victoire", Goals = "Buts marqués / encaissés";
        public const string WinByMode = "Victoires par difficulté", Series = "Meilleure série", Fastest = "Victoire la plus rapide";
        public const string LocalGames = "Parties à deux", LocalGoals = "Buts J1 / J2";
        public const string Slide = "Sausage Slide", SlideTitle = "SAUSAGE SLIDE";
        public const string SlideInfo = "Pilotez la luge de Moka et dévalez la montagne.";
        public const string SlideRules = "Glissez pour tourner. Glissez vers le bas sous les branches. Esquivez les boules de neige.\n\n" +
            "Visez les tremplins et évitez les bords rayés. Sur le câble, passez dans les anneaux verts à gauche, au centre ou à droite.\n\n" +
            "Os +{0} pts. Rangée +{1}. Turquoise pour le turbo, violet pour doubler les points.";
        public const string CliffLeft = "Ravin à gauche", CliffRight = "Ravin à droite";
        public const string SwingCenter = "Passez au centre", ShotAlert = "Boule de neige !", Wobble = "Perte d’équilibre !";
        public const string DuckNow = "Glissez vers le bas !", AimRamp = "Visez le tremplin !", HookRamp = "Tremplin  ·  Télésiège";
        public const string SwingLeft = "Esquivez à gauche", SwingRight = "Esquivez à droite";
        public const string TurboTime = "Turbo  {0} s", DoubleTime = "Score ×2  {0} s";
        public const string SlideBiscuits = "Biscuits", SlideRows = "Rangées complètes", SlideFeast = "Série complète !";
        public const string SlideGuide = "Glissez à gauche ou à droite", SlideRelease = "Relâchez pour redresser la luge";
        public const string SlideGo = "En piste !", SlidePlay = "Dévaler la piste", SlideRecords = "{0:N0} m   ·   {1:N0} pts";
        public const string SlideDistance = "Distance", SlideFar = "Meilleure distance", SlideTotal = "Distance totale";
        public const string SlideJumps = "Sauts réussis", SlideChain = "Meilleur combo", SlideHigh = "Meilleur score";
        public const string SlidePoints = "{0:N0} pts", Meters = "{0:N0} m", SlideSpeed = "{0} km/h";
        public const string SlideRetry = "Repartir", SlideMenu = "Menu", SlideBonus = "{0}   +{1:N0}", SlideIce = "Verglas";
        public static readonly string[] SlideAction = { "Décollage", "Réception parfaite", "En vol", "Dérapage", "De justesse", "Ça glisse !", "Plouf !" };
        public static readonly string[] SlideFinish = { "", "Un sapin sur la piste !", "Rocher en vue !", "Un tronc en travers !", "La barrière !", "Hors piste !", "Dans le ravin !", "Branche trop basse !", "Un sapin sur le câble !", "Boule de neige !", "Au bord du précipice !" };
        public const string Reflex = "Neon Reflex", Survival = "Survie", ReflexTitle = "NEON REFLEX";
        public const string ReflexInfo = "Touchez les cibles cyan et dorées. Évitez les pièges roses.";
        public const string ReflexLife = "{0} vies", ReflexOver = "Fin de partie", ReflexHits = "Cibles touchées";
        public const string ReflexGuide = "Touchez la mire cyan (+{0}) ou l’étoile dorée (+{1}) avant leur extinction. Évitez les croix roses.\n\n" +
            "Le bonus monte tous les {2} succès, jusqu’à ×{3}. Une erreur ou une cible manquée casse la série.\n\n" +
            "Contre-la-montre · Visez le meilleur score en {4} secondes.\n\n" +
            "Survie · {5} vies. Une cible manquée, un piège ou une touche éteinte coûte une vie. En duel, la durée prime sur le score.";
        public const string LastLife = "1 vie", ReflexRecords = "Records   {0} pts    ·    {1}";
        public const string Avoid = "À éviter", ReflexSeconds = "{0} s", Gain = "+{0}";
        public static string ReflexTime(int ticks) => (ticks / (double)Core.ReflexRules.Hz).ToString("0.000") + " s";
        public const string Hockey = "Air Hockey";
        public const string Hoops = "Basketball";
        public const string TimeTrial = "Contre-la-montre", Endless = "Série infinie", Mode = "Mode";
        public const string HoopChallenge = "Deux défis au panier", ChooseMode = "Choisis ton défi";
        public const string TrialInfo = "{0} s pour marquer sur panier mobile";
        public const string Tiers = "Paliers franchis";
        public const string EndlessInfo = "Sans chrono · Un raté et la série s’arrête";
        public const string BasketballTitle = "BASKETBALL", Challenge = "{0} secondes pour marquer";
        public const string Practice = "Entraînement", Start = "Commencer", Tutorial = "Comment jouer";
        public const string Swipe = "Glissez vers le panier, puis relâchez", Free = "Tirs libres · sans chrono";
        public const string Short = "Panier fixe, plus large et plus proche";
        public const string Standard = "Panier fixe à distance standard", Moving = "Panier mobile, précision accrue";
        public const string RecordPoints = "Record  {0}", NewHigh = "Nouveau record !", Score = "Score";
        public const string Clock = "Temps", High = "Record", Streak = "Série", Best = "Meilleure série";
        public const string Shots = "Tirs", Baskets = "Paniers", Swishes = "Swish", Accuracy = "Réussite";
        public const string Swish = "SWISH !", Combo = "COMBO", Ending = "Derniers tirs", RoundOver = "Temps écoulé";
        public const string Basket = "PANIER !", PlayerShort = "J{0}", Bonus = "+{0} par panier", Empty = "Retour des ballons…";
        public const string Equal = "Match nul", Pass = "Passez le téléphone au joueur 2", Next = "Prêt pour le deuxième tour";
        public const string FullFx = "Effets complets", LowFx = "Effets réduits", Round = "Manche de {0} s";
        public const string TopAccuracy = "Meilleure réussite", Records = "Records et moyennes", Average = "Moyenne";
        public const string Target = "À battre", Versus = "À tour de rôle", Total = "Toutes les parties";
        public const string Pinball = "Flipper";
        public const string HockeyInfo = "Défendez votre but et envoyez le palet dans le camp adverse.";
        public const string HoopsInfo = "Enchaînez les paniers avant la fin du chrono.";
        public const string PinballInfo = "Neon Galaxy · Visez les étoiles et allumez les trois missions.";
        public const string Galaxy = "NEON GALAXY", Rules = "Règles";
        public const string PinRules = "Maintenez à droite pour armer le lanceur. Relâchez pour tirer.\n\nTouchez chaque moitié de l’écran pour lever le batteur correspondant. Les deux fonctionnent ensemble.\n\nAllumez trois bumpers, trois couleurs de cibles ou trois couloirs différents pour gagner un multiplicateur.\n\nEnchaînez les impacts pour les combos. Une protection peut sauver chaque bille une fois au départ.";
        public const string Orbs = "Billes", Pops = "Bumpers", Targets = "Cibles", Lanes = "Couloirs";
        public const string Pull = "Maintenir pour tirer", Release = "Relâchez pour tirer";
        public const string Saved = "Bille sauvée !", Shield = "Protection", LostBall = "Bille perdue";
        public const string NextBall = "Bille suivante", MissionWon = "{0} · Mission réussie !", Final = "Partie terminée", Duration = "Durée";
        public const string Missions = "Missions", BestCombo = "Meilleur combo", Hits = "Impacts";
        public const string Quiet = "Batteurs discrets", Loud = "Batteurs sonores";
        public const string LeftBat = "Gauche", RightBat = "Droite";
    }
}

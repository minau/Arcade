using System;

namespace Arcade.Core
{
    // Immutable end-of-match snapshot. Points always belong to the game that issued them.
    public sealed class GameResult
    {
        public readonly Guid MatchId;
        public readonly string GameId;
        public readonly int Score, Missions, BestCombo, Hits;
        public readonly float Seconds;
        public readonly bool NewRecord, Completed;

        public GameResult(Guid matchId, string gameId, int score, float seconds, bool newRecord,
            int missions, int bestCombo, int hits, bool completed)
        {
            MatchId = matchId;
            GameId = gameId;
            Score = score;
            Seconds = seconds;
            NewRecord = newRecord;
            Missions = missions;
            BestCombo = bestCombo;
            Hits = hits;
            Completed = completed;
        }
    }
}

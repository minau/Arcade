using System;
using Arcade.Core;
using Arcade.Persistence;

namespace Arcade.Pinball
{
    [Serializable]
    public sealed class PinballStatistics : MachineRecord
    {
        public const string Key = "arcade.pinball.stats";
        public int version = 1, games, missions, hits, bestCombo;
        public long points;
        public float seconds;
        public string lastMatch;
        public bool reducedEffects, quietBats;

        public static PinballStatistics Load(string key = Key)
        {
            var s = LocalData.Load<PinballStatistics>(key);
            s.bestScore = Math.Max(0, s.bestScore);
            s.games = Math.Max(0, s.games);
            s.hits = Math.Max(0, s.hits);
            s.missions = Math.Max(0, s.missions);
            s.bestCombo = Math.Max(0, s.bestCombo);
            s.points = Math.Max(0, s.points);
            if (!(s.seconds >= 0) || float.IsInfinity(s.seconds)) s.seconds = 0;
            return s;
        }

        public void Save(string key)
        {
            if (key != null && version <= 1) LocalData.Save(key, this);
        }

        public bool Record(GameResult result, string key = Key)
        {
            if (result == null || !result.Completed || result.GameId != "Pinball") return false;
            string id = result.MatchId.ToString("N");
            if (lastMatch == id) return false;
            lastMatch = id;
            games++;
            seconds += result.Seconds;
            missions += result.Missions;
            hits += result.Hits;
            points += result.Score;
            bestCombo = Math.Max(bestCombo, result.BestCombo);
            bestScore = Math.Max(bestScore, result.Score);
            Save(key);
            return true;
        }
    }
}

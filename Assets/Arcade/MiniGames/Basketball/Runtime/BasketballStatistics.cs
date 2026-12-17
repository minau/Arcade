using System;
using Arcade.Persistence;

namespace Arcade.Basketball
{
    [Serializable]
    public sealed class BasketballStatistics
    {
        public const string Key = "arcade.basketball.stats";
        public int version = 1;
        public bool trained, reduced;
        public Totals solo = new(), local = new();

        [Serializable]
        public sealed class LevelStats
        {
            public int best, points, rounds;
            public float Average => rounds == 0 ? 0 : (float)points / rounds;
        }

        [Serializable]
        public sealed class Totals
        {
            public int games, shots, baskets, swishes, best;
            public float topAccuracy;
            public float Accuracy => shots == 0 ? 0 : 100f * baskets / shots;
            public LevelStats easy = new(), normal = new(), hard = new();
            public LevelStats For(Difficulty d) => d == Difficulty.Easy ? easy : d == Difficulty.Hard ? hard : normal;
            public bool Add(Difficulty d, RoundResult r)
            {
                var level = For(d);
                bool record = r.points > level.best;
                level.best = Math.Max(level.best, r.points);
                level.rounds++;
                level.points += r.points;
                shots += r.shots;
                baskets += r.baskets;
                swishes += r.swishes;
                best = Math.Max(best, r.best);
                topAccuracy = Math.Max(topAccuracy, r.Accuracy);
                return record;
            }
        }

        public bool Record(Difficulty d, RoundResult result, RoundResult? first, string key)
        {
            var bucket = first.HasValue ? local : solo;
            bucket.games++;
            bool record = first.HasValue && bucket.Add(d, first.Value);
            record |= bucket.Add(d, result);
            Save(key);
            return record;
        }

        public void Save(string key)
        {
            if (!string.IsNullOrEmpty(key)) LocalData.Save(key, this);
        }
    }
}

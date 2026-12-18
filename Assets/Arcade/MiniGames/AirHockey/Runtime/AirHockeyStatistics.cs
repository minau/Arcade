using System;
using Arcade.Persistence;

namespace Arcade.AirHockey
{
    [Serializable]
    public sealed class AirHockeyStatistics
    {
        public const string Key = "arcade.airhockey.stats";
        public int version = 1;
        public int soloWins, soloLosses, scored, conceded, easyWins, normalWins, hardWins, streak, bestStreak;
        public int localGames, localLower, localUpper;
        public float fastest;
        public int lanWins, lanLosses, lanScored, lanConceded;
        public int LanGames => lanWins + lanLosses;
        public float LanRate => LanGames == 0 ? 0 : 100f * lanWins / LanGames;
        [NonSerialized] AirHockeyRules last;
        public int SoloGames => soloWins + soloLosses;
        public int Total => SoloGames + localGames;
        public float Rate => SoloGames == 0 ? 0 : 100f * soloWins / SoloGames;
        public static AirHockeyStatistics Load(string key = Key) => LocalData.Load<AirHockeyStatistics>(key);

        public bool Record(AirHockeyRules match, Mode mode, string key = Key)
        {
            if (match == last || !match.Decided) return false;
            last = match;
            bool record = false;
            if (mode == Mode.Network)
            {
                if (match.State != MatchState.MatchFinished) { last = null; return false; }
                if (match.Winner == Side.Lower) lanWins++; else lanLosses++;
                lanScored += match.Lower;
                lanConceded += match.Upper;
            }
            else if (mode == Mode.Local)
            {
                localGames++;
                localLower += match.Lower;
                localUpper += match.Upper;
            }
            else
            {
                scored += match.Lower;
                conceded += match.Upper;
                if (match.Winner == Side.Lower)
                {
                    soloWins++;
                    bestStreak = Math.Max(bestStreak, ++streak);
                    if (mode == Mode.Easy) easyWins++;
                    else if (mode == Mode.Normal) normalWins++;
                    else hardWins++;
                    if (fastest <= 0 || match.Duration < fastest)
                    {
                        fastest = match.Duration;
                        record = true;
                    }
                }
                else
                {
                    soloLosses++;
                    streak = 0;
                }
            }
            if (key != null) LocalData.Save(key, this);
            return record;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>What the Ballon d'Or voters look at for one season.</summary>
    public struct AwardInputs
    {
        public int overall, reputation, appearances, goals, assists;
        public float averageRating;
        public bool eliteLeague, wonLeague, wonChampionsLeague;
        public bool wonWorldCup, wonContinental;   // last summer
    }

    /// <summary>End-of-season individual awards. Other players' stats aren't simulated, so these are chances
    /// based on how your season compares with what usually wins.</summary>
    public static class SeasonAwards
    {
        public const string BallonDor = "Ballon d'Or";
        public const string GoldenBoot = "Golden Boot";
        const float EliteLeagueStrength = 74f;   // average club strength of the big-five top flights (75.7+); the rest are 69 or lower

        /// <summary>League top scorer: about 0.6 goals a round is the usual winning tally (23 in a 38-game season).</summary>
        public static double GoldenBootChance(int leagueGoals, int rounds)
        {
            if (rounds <= 0) return 0;
            double par = rounds * 0.6;
            return Math.Max(0, Math.Min(1, (leagueGoals - (par - 3)) / 8.0));
        }

        public static double BallonDorChance(AwardInputs a)
        {
            if (!a.eliteLeague || a.appearances < 25 || a.overall < 84) return 0;
            double score = (a.averageRating - 7.0) * 2
                           + (a.goals + 0.6 * a.assists) / 30.0
                           + a.reputation / 200.0
                           + (a.wonLeague ? 0.25 : 0)
                           + (a.wonChampionsLeague ? 0.5 : 0)
                           + (a.wonWorldCup ? 0.6 : a.wonContinental ? 0.3 : 0)
                           + (a.overall - 84) * 0.06;
            return Math.Max(0, Math.Min(0.9, (score - 2.6) / 1.2));
        }

        /// <summary>A top division whose clubs average big-five strength. Read from the data, so new leagues sort themselves.</summary>
        public static bool IsEliteLeague(GameDatabase db, string leagueId)
        {
            var file = db.LeagueFile(leagueId);
            if (file == null || file.league.tier != 1 || file.clubs.Count == 0) return false;
            var clubs = file.clubs;
            if (file.decades != null && file.decades.Count > 0 && db.EraYear > 0)
            {
                var ids = new HashSet<string>(db.MembersAt(leagueId, db.EraYear));   // an era league: the clubs in it this year
                clubs = clubs.FindAll(c => ids.Contains(c.id));
                if (clubs.Count == 0) return false;
            }
            return clubs.Average(c => c.strength) >= EliteLeagueStrength;
        }
    }
}

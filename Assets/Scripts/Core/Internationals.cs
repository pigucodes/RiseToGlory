using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>National teams are teams to the match engine, with ids "nat:" + flag code (e.g. "nat:gb-eng").</summary>
    public static class NationTeams
    {
        public const string Prefix = "nat:";
        public static string Id(string code) => Prefix + code;
        public static bool IsNation(string teamId) => teamId != null && teamId.StartsWith(Prefix, StringComparison.Ordinal);
        public static string Code(string teamId) => IsNation(teamId) ? teamId.Substring(Prefix.Length) : null;
    }

    /// <summary>The player's international career: national team, call-ups, international weeks and tournaments.</summary>
    public partial class Career
    {
        /// <summary>Caps and goals so far (saves from before international football start at zero).</summary>
        InternationalState Intl => S.international ?? (S.international = new InternationalState());

        /// <summary>The player's national team id, or null if their nation isn't in the data.</summary>
        public string MyNationTeam
        {
            get
            {
                var n = Db.NationByName(S.player.nation);
                return n == null ? null : NationTeams.Id(n.code);
            }
        }

        public NationData NationOf(string teamId) => Db.Nation(NationTeams.Code(teamId));

        /// <summary>Plays an international for the player's nation. The other side's id is whichever isn't the player's.</summary>
        public MatchReport PlayInternational(string homeId, string awayId, string competition, double prestige)
        {
            var report = new MatchReport { valid = true, round = S.week, competition = competition, international = true };
            weightMultiplier = prestige;
            string mine = MyNationTeam ?? homeId;
            PlayOwnMatch(homeId, awayId, report, out _, out _, mine);
            weightMultiplier = 1.0;
            return report;
        }

        /// <summary>Starts the current season again from week 1 with the player's current club and status.</summary>
        public void RestartSeason() => SetupSeason();
    }
}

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
                if (IsManager) return string.IsNullOrEmpty(S.manager.nationJob) ? null : S.manager.nationJob;
                var n = Db.NationByName(S.player.nation);
                return n == null || !n.ExistsIn(S.seasonYear) ? null : NationTeams.Id(n.code);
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

        // ------------------------------------------------------------------ call-ups

        /// <summary>The overall the national coach wants: the nation's strength minus 6 (at least 58), 2 more when out of form.</summary>
        public int CallUpThreshold
        {
            get
            {
                var n = NationOf(MyNationTeam);
                if (n == null) return int.MaxValue;
                return Math.Max(58, n.strength - 6) + (S.player.form < 6.0f ? 2 : 0);
            }
        }

        /// <summary>Would the national coach pick you right now?</summary>
        public bool CalledUp => IsManager ? MyNationTeam != null && S.status != CareerStatus.Retired :
            MyNationTeam != null && S.status != CareerStatus.Retired && S.player.age >= 17 &&
            S.player.injuryWeeks == 0 && Overall >= CallUpThreshold;

        /// <summary>"Called up", "Needs about 80" or "No national team data".</summary>
        public string InternationalStatus
        {
            get
            {
                if (MyNationTeam == null) return "No national team data";
                if (CalledUp) return "Called up";
                if (S.player.injuryWeeks > 0 && Overall >= CallUpThreshold) return "Injured";
                if (S.player.age < 17) return "Too young for the senior team";
                return $"Needs about {CallUpThreshold}";
            }
        }

        /// <summary>An international break arrives: if you're called up, draw the opponent and name the match (true);
        /// if not, say so in the news (false, and the week is skipped).</summary>
        bool ArriveAtInternationalBreak(CalendarSlot slot)
        {
            var mine = MyNationTeam;
            var nation = NationOf(mine);
            if (nation == null) return false;
            if (!CalledUp)
            {
                AddNews(S.player.injuryWeeks > 0
                    ? $"Injured, so you miss {nation.name}'s international games."
                    : $"Not called up by {nation.name} this time (needs about {CallUpThreshold}).");
                return false;
            }
            var rivals = Db.NationList.Where(n => n.code != nation.code && n.confederation == nation.confederation).ToList();
            if (rivals.Count == 0) rivals = Db.NationList.Where(n => n.code != nation.code).ToList();
            if (rivals.Count == 0) return false;
            var opp = NationTeams.Id(rivals[rng.Range(0, rivals.Count)].code);
            int breakNo = S.calendar.Take(S.week).Count(s => s.international);
            bool home = breakNo % 2 == 0;
            slot.intlHome = home ? mine : opp;
            slot.intlAway = home ? opp : mine;
            slot.intlName = MatchNameFor(nation);
            return true;
        }

        /// <summary>"<Tournament> qualifier" when your confederation has a tournament in the next two summers, else a friendly.</summary>
        string MatchNameFor(NationData nation)
        {
            for (int y = S.seasonYear + 1; y <= S.seasonYear + 2; y++)
            {
                var t = Db.TournamentsInSummer(y).FirstOrDefault(d => d.confederations.Contains(nation.confederation));
                if (t != null) return $"{t.name} qualifier";
            }
            return "International friendly";
        }

        /// <summary>Starts the current season again from week 1 with the player's current club and status.</summary>
        public void RestartSeason() => SetupSeason();
    }
}

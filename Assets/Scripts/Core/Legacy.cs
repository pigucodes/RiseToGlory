using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>A career's totals as the legacy rating sees them: senior club football, caps and major honours.
    /// Real greats are scored from the same numbers (legends.json), so the comparison is like for like.</summary>
    public class LegacyInputs
    {
        public string position;   // GK, DEF, MID or FWD
        public int apps, goals, caps, intlGoals;
        public int leagueTitles, domesticCups, championsLeagues, otherContinental;
        public int worldCups, continentalTitles, ballonDors, goldenBoots;
    }

    /// <summary>Where a career sits among the greats.</summary>
    public class LegacyStanding
    {
        public int rating;
        public int rank;              // 1 = above every legend
        public int of;                // number of legends
        public LegendData above;      // the closest legend rated higher (null if you top the list)
        public LegendData below;      // the closest legend rated the same or lower (null if you're bottom)
        public LegendData mostLike;   // same position group, closest rating
    }

    public static class Legacy
    {
        const double Scale = 150.0;   // points for a rating of about 63; the greats score 300-700

        public static string Group(Position p)
        {
            switch (p)
            {
                case Position.GK: return "GK";
                case Position.CB:
                case Position.LB:
                case Position.RB: return "DEF";
                case Position.CDM:
                case Position.CM:
                case Position.CAM: return "MID";
                default: return "FWD";
            }
        }

        /// <summary>Legacy points. Goals are worth more the further back you play; keepers and defenders earn more per game.</summary>
        public static double Points(LegacyInputs a)
        {
            double perApp, perGoal;
            switch (a.position)
            {
                case "GK": perApp = 0.12; perGoal = 0.0; break;
                case "DEF": perApp = 0.12; perGoal = 0.40; break;
                case "MID": perApp = 0.10; perGoal = 0.18; break;
                default: perApp = 0.08; perGoal = 0.12; break;
            }
            return a.apps * perApp + a.goals * perGoal
                   + a.caps * 0.15 + a.intlGoals * perGoal * 1.5
                   + a.leagueTitles * 8 + a.domesticCups * 3
                   + a.championsLeagues * 15 + a.otherContinental * 5
                   + a.worldCups * 30 + a.continentalTitles * 15
                   + a.ballonDors * 25 + a.goldenBoots * 4;
        }

        /// <summary>1-99: a solid pro career lands in the 40s, club legends in the 60s and 70s, the very best in the 90s.</summary>
        public static int Rating(LegacyInputs a) => Math.Max(1, Math.Min(99, (int)Math.Round(99 * (1 - Math.Exp(-Points(a) / Scale)))));

        public static string Title(int rating)
        {
            if (rating >= 93) return "Greatest of all time";
            if (rating >= 85) return "All-time great";
            if (rating >= 75) return "World-class legend";
            if (rating >= 63) return "Club legend";
            if (rating >= 50) return "Fine career";
            if (rating >= 35) return "Solid professional";
            if (rating >= 20) return "Journeyman";
            return "Just getting started";
        }

        public static LegacyInputs Of(LegendData l) => new LegacyInputs
        {
            position = l.position, apps = l.apps, goals = l.goals, caps = l.caps, intlGoals = l.intlGoals,
            leagueTitles = l.leagueTitles, domesticCups = l.domesticCups, championsLeagues = l.championsLeagues,
            otherContinental = l.otherContinental, worldCups = l.worldCups, continentalTitles = l.continentalTitles,
            ballonDors = l.ballonDors, goldenBoots = l.goldenBoots,
        };
    }

    /// <summary>One club in the player's career: every season there, academy included.</summary>
    public class ClubSpell
    {
        public string clubId;
        public int firstYear, lastYear, seasons, apps, goals, assists;
        public bool youth;   // only academy football there
    }

    public partial class Career
    {
        /// <summary>Is the current season's club football still being played (so not yet in the history)?</summary>
        bool SeasonOpen =>
            S.phase != Phase.SeasonReview && S.phase != Phase.Retired && !(S.tournament != null && S.tournament.active);

        public LegacyInputs LegacyInputs()
        {
            var senior = S.history.Where(h => !h.youth).ToList();
            var a = new LegacyInputs
            {
                position = Legacy.Group(S.player.position),
                apps = senior.Sum(h => h.appearances),
                goals = senior.Sum(h => h.goals),
                caps = S.international?.caps ?? 0,
                intlGoals = S.international?.goals ?? 0,
            };
            if (SeasonOpen && S.status == CareerStatus.Professional)
            {
                a.apps += S.season.appearances;
                a.goals += S.season.goals;
            }
            foreach (var t in S.trophies)
            {
                switch (t.kind)
                {
                    case "league": a.leagueTitles++; break;
                    case "cup": a.domesticCups++; break;
                    case "continental": if (t.icon == "UCL") a.championsLeagues++; else a.otherContinental++; break;
                    case "international": if (t.icon == "WorldCup") a.worldCups++; else a.continentalTitles++; break;
                    case "award": if (t.icon == "BallonDor") a.ballonDors++; else if (t.icon == "GoldenBoot") a.goldenBoots++; break;
                }
            }
            return a;
        }

        public int LegacyRating => Legacy.Rating(LegacyInputs());

        public LegacyStanding LegacyStanding()
        {
            int mine = LegacyRating;
            var rated = Db.Legends.Select(l => new KeyValuePair<LegendData, int>(l, Legacy.Rating(Legacy.Of(l)))).ToList();
            var group = Legacy.Group(S.player.position);
            return new LegacyStanding
            {
                rating = mine,
                of = rated.Count,
                rank = 1 + rated.Count(x => x.Value > mine),
                above = rated.Where(x => x.Value > mine).OrderBy(x => x.Value).Select(x => x.Key).FirstOrDefault(),
                below = rated.Where(x => x.Value <= mine).OrderByDescending(x => x.Value).Select(x => x.Key).FirstOrDefault(),
                mostLike = rated.Where(x => x.Key.position == group).OrderBy(x => Math.Abs(x.Value - mine)).Select(x => x.Key).FirstOrDefault(),
            };
        }

        /// <summary>The player's clubs in order, with seasons and stats (the current season included while it's being played).</summary>
        public List<ClubSpell> ClubSpells()
        {
            var spells = new List<ClubSpell>();
            void Add(string clubId, int year, int apps, int goals, int assists, bool youth)
            {
                var s = spells.Find(x => x.clubId == clubId);
                if (s == null) spells.Add(s = new ClubSpell { clubId = clubId, firstYear = year, youth = true });
                s.lastYear = year;
                s.seasons++;
                s.apps += apps;
                s.goals += goals;
                s.assists += assists;
                s.youth &= youth;
            }
            foreach (var h in S.history) Add(h.clubId, h.seasonYear, h.appearances, h.goals, h.assists, h.youth);
            if (SeasonOpen) Add(S.clubId, S.seasonYear, S.season.appearances, S.season.goals, S.season.assists, S.status == CareerStatus.Academy);
            return spells;
        }

        // ------------------------------------------------------------------ milestones

        static readonly int[] AppMarks = { 1, 100, 250, 500, 750 };
        static readonly int[] GoalMarks = { 1, 50, 100, 200, 300, 400, 500 };
        static readonly int[] CapMarks = { 1, 25, 50, 100, 150 };
        static readonly int[] IntlGoalMarks = { 1, 10, 25, 50 };

        List<Milestone> Milestones => S.milestones ?? (S.milestones = new List<Milestone>());

        /// <summary>Records a milestone once, with a news line.</summary>
        void Milestone(string key, string text)
        {
            if (Milestones.Any(m => m.key == key)) return;
            Milestones.Add(new Milestone { key = key, text = text, seasonYear = S.seasonYear, age = S.player.age });
            AddNews("Milestone: " + text);
        }

        /// <summary>After each match: club and international landmarks, and hat-tricks.</summary>
        void CheckMilestones(MatchReport m)
        {
            var a = LegacyInputs();
            string club = ClubName(S.clubId);
            foreach (int n in AppMarks)
                if (a.apps >= n) Milestone($"apps:{n}", n == 1 ? $"Professional debut for {club}." : $"{n} senior club appearances.");
            foreach (int n in GoalMarks)
                if (a.goals >= n) Milestone($"goals:{n}", n == 1 ? $"First professional goal, for {club}." : $"{n} senior club goals.");
            string nation = S.player.nation;
            foreach (int n in CapMarks)
                if (a.caps >= n) Milestone($"caps:{n}", n == 1 ? $"International debut for {nation}." : $"{n} caps for {nation}.");
            foreach (int n in IntlGoalMarks)
                if (a.intlGoals >= n) Milestone($"intlgoals:{n}", n == 1 ? $"First goal for {nation}." : $"{n} goals for {nation}.");

            bool senior = m.international || S.status == CareerStatus.Professional;
            if (senior && m.goals >= 3)
            {
                S.hatTricks++;
                Milestone("hattrick:first", $"First senior hat-trick, against {TeamName(m.playerIsHome ? m.awayId : m.homeId)}.");
            }
        }
    }
}

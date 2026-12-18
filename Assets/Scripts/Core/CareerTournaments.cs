using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>Summer international tournaments: qualification, groups, knockouts, one match a week for the player.</summary>
    public partial class Career
    {
        /// <summary>At the end of the season review: draws this summer's tournament for the player's confederation.
        /// True if the player is in the squad (the tournament now runs week by week); otherwise it's simulated at once.</summary>
        bool TryStartSummerTournament()
        {
            var nation = NationOf(MyNationTeam);
            if (nation == null || S.status == CareerStatus.Retired) return false;
            int summer = S.seasonYear + 1;
            var def = Db.TournamentsInSummer(summer).FirstOrDefault(t => t.confederations.Contains(nation.confederation));
            if (def == null) return false;

            var entrants = Qualify(def);
            var tour = Draw(def, summer, entrants);
            tour.playerTeam = MyNationTeam;
            S.tournament = tour;
            bool qualified = entrants.Contains(tour.playerTeam);
            string host = def.HostOf(summer);
            string where = string.IsNullOrEmpty(host) ? "" : $" in {host}";

            if (qualified && CalledUp)
            {
                tour.active = true;
                tour.playerIn = true;
                S.phase = Phase.Match;
                AddNews($"{nation.name} name you in their squad for the {summer} {def.name}{where}.");
                return true;
            }
            AddNews(qualified
                ? $"You miss out on {nation.name}'s {def.name} squad."
                : $"{nation.name} failed to qualify for the {summer} {def.name}.");
            FinishTournament(tour);
            return false;
        }

        /// <summary>The strongest `teams` nations (with some luck, sd 3), per confederation when the tournament has slots.</summary>
        List<string> Qualify(TournamentDef def)
        {
            var quotas = def.slots.Count > 0
                ? def.slots.Select(s => new KeyValuePair<string, int>(s.confederation, s.count)).ToList()
                : new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(null, def.teams) };
            var picked = new List<string>();
            foreach (var q in quotas)
            {
                var pool = Db.NationList
                    .Where(n => n.ExistsIn(S.seasonYear + 1))   // the summer after this season
                    .Where(n => q.Key == null ? def.confederations.Contains(n.confederation) : n.confederation == q.Key)
                    .Select(n => new KeyValuePair<NationData, double>(n, n.strength + rng.Normal() * 3.0))
                    .ToList();
                pool.Sort((a, b) => b.Value.CompareTo(a.Value));
                picked.AddRange(pool.Take(q.Value).Select(x => NationTeams.Id(x.Key.code)));
            }
            return picked;
        }

        /// <summary>Groups drawn from pots of strength, each a single round robin.</summary>
        TournamentRun Draw(TournamentDef def, int summer, List<string> entrants)
        {
            var tour = new TournamentRun { id = def.id, name = def.name, trophy = def.trophy, year = summer, prestige = def.prestige, matchday = 1 };
            int size = Math.Max(2, def.groupSize);
            int groups = Math.Max(1, entrants.Count / size);
            for (int g = 0; g < groups; g++) tour.groups.Add(new TournamentGroup { name = "Group " + (char)('A' + g) });
            var seeded = entrants.OrderByDescending(TeamLevel).ToList();
            for (int pot = 0; pot * groups < seeded.Count; pot++)
            {
                var teams = seeded.Skip(pot * groups).Take(groups).ToList();
                rng.Shuffle(teams);
                for (int g = 0; g < teams.Count; g++) tour.groups[g].table.Add(new TableRow { clubId = teams[g] });
            }
            foreach (var g in tour.groups)
            {
                var teams = g.table.Select(r => r.clubId).ToList();
                if (teams.Count % 2 == 1) teams.Add(null);
                int n = teams.Count;
                for (int r = 0; r < n - 1; r++)
                {
                    for (int i = 0; i < n / 2; i++)
                    {
                        string a = teams[i], b = teams[n - 1 - i];
                        if (a != null && b != null) g.fixtures.Add(new Fixture { round = r, home = (r + i) % 2 == 0 ? a : b, away = (r + i) % 2 == 0 ? b : a });
                    }
                    var last = teams[n - 1];
                    teams.RemoveAt(n - 1);
                    teams.Insert(1, last);
                }
                tour.groupMatchdays = Math.Max(tour.groupMatchdays, n - 1);
            }
            tour.stage = StageName(tour);
            return tour;
        }

        /// <summary>One tournament week: the player's nation plays its match, everyone else's is simulated.</summary>
        void PlayTournamentWeek()
        {
            var tour = S.tournament;
            var p = S.player;
            var report = PlayMatchday(tour, true) ?? new MatchReport
            {
                valid = true, competition = tour.name, cupRound = tour.stage, international = true,
                selection = Selection.NoFixture, summary = "No match for your nation this week.",
            };
            S.lastMatch = report;
            p.fitness = Clamp(p.fitness + 12, 0, 100);
            if (p.injuryWeeks > 0) p.injuryWeeks--;

            if (!string.IsNullOrEmpty(tour.winner) || !StillIn(tour))
            {
                FinishTournament(tour);
                BeginNextSeason();
                S.lastMatch = report;   // the new season clears it; keep the game that ended the tournament for the ticker
            }
            else S.phase = Phase.Match;
        }

        static bool StillIn(TournamentRun tour) =>
            tour.matchday <= tour.groupMatchdays || tour.knockout.Contains(tour.playerTeam);

        /// <summary>Plays out whatever is left, then trophies, reputation and news.</summary>
        void FinishTournament(TournamentRun tour)
        {
            int guard = 0;
            while (string.IsNullOrEmpty(tour.winner) && guard++ < 20) PlayMatchday(tour, false);
            tour.active = false;

            var nation = NationOf(tour.playerTeam);
            bool won = tour.winner == tour.playerTeam;
            if (won && tour.playerIn)
            {
                AwardTrophy(tour.name, "international", tour.trophy);
                S.trophies[S.trophies.Count - 1].clubId = tour.playerTeam;
                int rep = tour.id == "world-cup" ? 8 : 5;
                S.player.reputation = Clamp(S.player.reputation + rep, 0, 100);
                AddNews($"{nation?.name} win the {tour.year} {tour.name}! You're a champion with your country.");
                return;
            }
            if (nation != null && !string.IsNullOrEmpty(tour.exitStage))
                AddNews(tour.exitStage == "Final"
                    ? $"{nation.name} lost the final of the {tour.name}."
                    : $"{nation.name} went out in the {ExitPhrase(tour.exitStage)} of the {tour.name}.");
            AddNews($"{ClubName(tour.winner)} won the {tour.year} {tour.name}.");
        }

        static string ExitPhrase(string stage)
        {
            switch (stage)
            {
                case "Group stage": return "group stage";
                case "Quarter-final": return "quarter-finals";
                case "Semi-final": return "semi-finals";
                default: return stage.Replace("Round", "round");
            }
        }

        /// <summary>Plays one matchday of the tournament. Returns the player's match report, or null.</summary>
        MatchReport PlayMatchday(TournamentRun tour, bool withPlayer)
        {
            neutralVenue = true;
            try { return PlayMatchdayAtNeutralVenue(tour, withPlayer); }
            finally { neutralVenue = false; }
        }

        MatchReport PlayMatchdayAtNeutralVenue(TournamentRun tour, bool withPlayer)
        {
            MatchReport report = null;
            string stage = tour.stage;
            if (tour.matchday <= tour.groupMatchdays)
            {
                int round = tour.matchday - 1;
                foreach (var g in tour.groups)
                {
                    foreach (var f in g.fixtures.Where(f => f.round == round && !f.played))
                    {
                        if (withPlayer && tour.playerIn && (f.home == tour.playerTeam || f.away == tour.playerTeam))
                        {
                            report = PlayInternational(f.home, f.away, tour.name, tour.prestige);
                            f.homeGoals = report.homeGoals;
                            f.awayGoals = report.awayGoals;
                        }
                        else SimScore(TeamLevel(f.home), TeamLevel(f.away), out f.homeGoals, out f.awayGoals);
                        f.played = true;
                        AddGroupResult(g, f);
                    }
                }
                tour.matchday++;
                if (tour.matchday > tour.groupMatchdays)
                {
                    tour.knockout = KnockoutDraw(tour);
                    if (!tour.knockout.Contains(tour.playerTeam) && string.IsNullOrEmpty(tour.exitStage) && InGroups(tour)) tour.exitStage = "Group stage";
                    if (tour.knockout.Count == 1) tour.winner = tour.knockout[0];
                }
            }
            else
            {
                var through = new List<string>();
                for (int i = 0; i + 1 < tour.knockout.Count; i += 2)
                {
                    string h = tour.knockout[i], a = tour.knockout[i + 1];
                    bool mine = h == tour.playerTeam || a == tour.playerTeam;
                    MatchReport r = null;
                    int hg, ag;
                    if (withPlayer && tour.playerIn && mine)
                    {
                        r = report = PlayInternational(h, a, tour.name, tour.prestige);
                        hg = r.homeGoals;
                        ag = r.awayGoals;
                    }
                    else SimScore(TeamLevel(h), TeamLevel(a), out hg, out ag);

                    string w;
                    if (hg != ag) w = hg > ag ? h : a;
                    else
                    {
                        double homeWins = Math.Max(0.2, Math.Min(0.8, 0.5 + (TeamLevel(h) - TeamLevel(a)) * 0.02));
                        w = rng.Chance(homeWins) ? h : a;
                        if (r != null)
                        {
                            r.penalties = true;
                            r.penaltiesWon = w == tour.playerTeam;
                            string pens = r.penaltiesWon ? "Through on penalties!" : "Out on penalties.";
                            r.feed.Add(pens);
                            r.summary = $"{r.summary} {pens}".Trim();
                        }
                    }
                    if (mine && w != tour.playerTeam && string.IsNullOrEmpty(tour.exitStage)) tour.exitStage = stage;
                    through.Add(w);
                }
                tour.knockout = through;
                tour.matchday++;
                if (through.Count == 1) tour.winner = through[0];
            }
            if (report != null) report.cupRound = stage;
            tour.stage = StageName(tour);
            return report;
        }

        /// <summary>A score at a neutral venue, as every tournament game is.</summary>
        public void NeutralScore(float a, float b, out int ag, out int bg)
        {
            neutralVenue = true;
            try { SimScore(a, b, out ag, out bg); }
            finally { neutralVenue = false; }
        }

        static bool InGroups(TournamentRun tour) => tour.groups.Any(g => g.table.Any(r => r.clubId == tour.playerTeam));

        static void AddGroupResult(TournamentGroup g, Fixture f)
        {
            var h = g.table.Find(r => r.clubId == f.home);
            var a = g.table.Find(r => r.clubId == f.away);
            if (h == null || a == null) return;
            h.played++; a.played++;
            h.goalsFor += f.homeGoals; h.goalsAgainst += f.awayGoals;
            a.goalsFor += f.awayGoals; a.goalsAgainst += f.homeGoals;
            if (f.homeGoals > f.awayGoals) { h.won++; a.lost++; h.points += 3; }
            else if (f.homeGoals < f.awayGoals) { a.won++; h.lost++; a.points += 3; }
            else { h.drawn++; a.drawn++; h.points++; a.points++; }
        }

        /// <summary>A group table in finishing order: points, goal difference, goals scored, then strength.</summary>
        public List<TableRow> GroupStandings(TournamentGroup g)
        {
            var rows = new List<TableRow>(g.table);
            rows.Sort(CompareRows);
            return rows;
        }

        int CompareRows(TableRow x, TableRow y)
        {
            int c = y.points.CompareTo(x.points);
            if (c == 0) c = y.GoalDifference.CompareTo(x.GoalDifference);
            if (c == 0) c = y.goalsFor.CompareTo(x.goalsFor);
            if (c == 0) c = TeamLevel(y.clubId).CompareTo(TeamLevel(x.clubId));
            return c;
        }

        /// <summary>Group winners, then runners-up, then the best third-placed teams; seeded so 1 meets n, 2 meets n-1.</summary>
        List<string> KnockoutDraw(TournamentRun tour)
        {
            var def = Db.Tournaments.Find(t => t.id == tour.id);
            int advance = def?.advancePerGroup ?? 2, thirds = def?.bestThirds ?? 0;
            var standings = tour.groups.Select(GroupStandings).ToList();
            var seeds = new List<string>();
            for (int place = 0; place < advance; place++)
            {
                var tier = standings.Where(s => s.Count > place).Select(s => s[place]).ToList();
                tier.Sort(CompareRows);
                seeds.AddRange(tier.Select(r => r.clubId));
            }
            var third = standings.Where(s => s.Count > advance).Select(s => s[advance]).ToList();
            third.Sort(CompareRows);
            seeds.AddRange(third.Take(thirds).Select(r => r.clubId));

            int size = 1;
            while (size * 2 <= seeds.Count) size *= 2;   // the data keeps this a power of two; trim if it isn't
            var order = new List<int> { 0 };
            while (order.Count < size)
            {
                int m = order.Count * 2;
                var next = new List<int>();
                foreach (var s in order) { next.Add(s); next.Add(m - 1 - s); }
                order = next;
            }
            return order.Select(i => seeds[i]).ToList();
        }

        static string StageName(TournamentRun tour)
        {
            if (tour.matchday <= tour.groupMatchdays) return $"Group stage, matchday {tour.matchday}";
            switch (tour.knockout.Count)
            {
                case 0:
                case 1: return "Final";
                case 2: return "Final";
                case 4: return "Semi-final";
                case 8: return "Quarter-final";
                default: return $"Round of {tour.knockout.Count}";
            }
        }

        /// <summary>The player's nation's match on the tournament's next matchday.</summary>
        public bool PlayerTournamentFixture(TournamentRun tour, out string home, out string away)
        {
            home = away = null;
            if (tour.matchday <= tour.groupMatchdays)
            {
                var f = tour.groups.SelectMany(g => g.fixtures)
                    .FirstOrDefault(x => x.round == tour.matchday - 1 && (x.home == tour.playerTeam || x.away == tour.playerTeam));
                if (f == null) return false;
                home = f.home;
                away = f.away;
                return true;
            }
            int i = tour.knockout.IndexOf(tour.playerTeam);
            if (i < 0) return false;
            int j = i % 2 == 0 ? i + 1 : i - 1;
            if (j >= tour.knockout.Count) return false;
            home = tour.knockout[Math.Min(i, j)];
            away = tour.knockout[Math.Max(i, j)];
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>Manager mode: everything a manager career keeps beyond the shared season (leagues, cups, tables).</summary>
    [Serializable]
    public class ManagerState
    {
        public bool unemployed;               // sacked mid-season or at the summer with no job taken yet
        public int reputation = 30;           // 0-100: which clubs and nations will hire you
        public long budget;                   // £ to spend on transfer fees
        public int wageBudget;                // £ a week the board allows for the whole squad
        public string formation = "4-3-3";
        public string mentality = "Balanced";
        public List<string> lineup = new List<string>();   // the eleven you picked (empty or stale: best eleven)
        public bool autoPick = true;          // pick the best eleven every week
        public int confidence = 60;           // the board, 0-100
        public int target = 10;               // the position the board expects
        public string nationJob = "";         // "nat:<code>" while you also manage a national team
        public string prep = "";              // this week's preparation focus
        public int played, won, drawn, lost;  // in the current job
        public int jobStartYear;
        public int sackings;
        public List<ManagerSpell> spells = new List<ManagerSpell>();
        public List<string> dealLog = new List<string>();  // "2027/28: signed X from Y for £Zm"
        public List<IncomingBid> bids = new List<IncomingBid>();
        public List<string> sold = new List<string>();     // players sold this window (can't be bought straight back)
        public List<string> openings = new List<string>(); // jobs open now: club ids and "nat:<code>"
        public List<string> applied = new List<string>();  // jobs you've applied for since the openings were refreshed
        public string agreedClubId = "";                   // a club you've agreed to join in the summer
    }

    [Serializable]
    public class ManagerSpell
    {
        public string clubId;
        public int fromYear, toYear;
        public int played, won, drawn, lost;
        public string ending;   // "Sacked", "Moved on", "Retired"
    }

    [Serializable]
    public class IncomingBid
    {
        public string playerId;
        public string clubId;
        public long fee;
    }

    public class TransferResult
    {
        public bool done;
        public string message;
        public long counterFee;   // the fee they'd accept, when they turn a bid down
    }

    public partial class Career
    {
        public ManagerState M => S.manager;
        public bool IsManager => S.managerMode;

        public static readonly string[] Formations = { "4-3-3", "4-4-2", "4-2-3-1", "3-5-2", "5-3-2", "4-1-4-1" };
        public static readonly string[] Mentalities = { "Defensive", "Balanced", "Attacking" };

        static readonly Dictionary<string, Position[]> Shapes = new Dictionary<string, Position[]>
        {
            { "4-3-3", new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.RB, Position.CDM, Position.CM, Position.CM, Position.LW, Position.ST, Position.RW } },
            { "4-4-2", new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.RB, Position.LW, Position.CM, Position.CM, Position.RW, Position.ST, Position.ST } },
            { "4-2-3-1", new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.RB, Position.CDM, Position.CDM, Position.LW, Position.CAM, Position.RW, Position.ST } },
            { "3-5-2", new[] { Position.GK, Position.CB, Position.CB, Position.CB, Position.LW, Position.CDM, Position.CM, Position.CAM, Position.RW, Position.ST, Position.ST } },
            { "5-3-2", new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.CB, Position.RB, Position.CM, Position.CDM, Position.CM, Position.ST, Position.ST } },
            { "4-1-4-1", new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.RB, Position.CDM, Position.LW, Position.CM, Position.CM, Position.RW, Position.ST } },
        };

        public static Position[] Shape(string formation) => Shapes.TryGetValue(formation ?? "", out var s) ? s : Shapes["4-3-3"];

        // ------------------------------------------------------------------ starting a manager career

        /// <summary>A new manager career at any club in the game.</summary>
        public static Career StartManager(GameDatabase db, string name, string nation, int age, string clubId, int seasonYear, uint seed)
        {
            var stub = RollPlayer(name, nation, Position.CM, 17, seed);
            stub.age = age;
            var s = new CareerState
            {
                rng = Rng.Seeded(seed ^ 0x5bd1e995u),
                player = stub,
                status = CareerStatus.Professional,
                seasonYear = seasonYear,
                clubId = clubId,
                academyLeagueId = db.Era == null ? db.InitialLeagueOf(clubId) : db.LeagueAt(clubId, seasonYear),
                eraId = db.Era?.id ?? "",
                snapshot = db.SnapshotOf(seasonYear),
                managerMode = true,
                manager = new ManagerState { jobStartYear = seasonYear },
            };
            db.ApplyEraYear(seasonYear);
            foreach (var l in db.Leagues)
                s.leagues.Add(new LeagueMembership { leagueId = l.league.id, clubIds = db.MembersAt(l.league.id, seasonYear) });
            s.contract = new Contract { clubId = clubId, kind = "Manager", role = "Manager", wage = 0, endYear = seasonYear + 2 };

            var career = new Career(db, s);
            var club = db.Club(clubId);
            s.manager.reputation = Clamp((club?.reputation ?? 40) - 12, 5, 80);
            career.SetupSeason();
            career.NewJobTerms(clubId, true);
            career.AddNews($"{name} is the new manager of {club?.name ?? clubId}.");
            return career;
        }

        /// <summary>Budget, wages, expectations and a contract at a new (or the same) club.</summary>
        void NewJobTerms(string clubId, bool fresh)
        {
            var club = Db.Club(clubId);
            M.budget = TransferBudget(club);
            int bill = WageBill(clubId);
            M.wageBudget = Math.Max(bill + 5000, (int)(bill * 1.2));
            M.target = ExpectedPosition(clubId);
            if (fresh) { M.confidence = 60; M.played = M.won = M.drawn = M.lost = 0; M.jobStartYear = S.seasonYear; }
            M.lineup.Clear();
            S.contract = new Contract { clubId = clubId, kind = "Manager", role = "Manager", wage = ManagerWage(club), endYear = S.seasonYear + 2 };
        }

        long TransferBudget(ClubData club)
        {
            if (club == null) return 0;
            double m = Math.Pow(2, (club.reputation - 40) / 7.0) * 1_000_000;
            if (Db.Era != null) m *= EraMoneyScale();
            return (long)(Math.Round(m / 100_000) * 100_000);
        }

        int ManagerWage(ClubData club) => club == null ? 0 : ScaleWage((int)(Math.Pow(2, (club.reputation - 30) / 9.0) * 2000));

        double EraMoneyScale() => Math.Max(0.02, ScaleWage(100000) / 100000.0);

        /// <summary>Where the board expect you to finish: the club's rank by squad strength in its league.</summary>
        public int ExpectedPosition(string clubId)
        {
            var m = MembershipOfClub(clubId);
            if (m == null) return 1;
            var order = m.clubIds.OrderByDescending(TeamLevel).ToList();
            return Math.Max(1, order.IndexOf(clubId) + 1);
        }

        public int WageBill(string clubId) => People == null ? 0 : People.Squad(clubId).Sum(p => p.wage);

        public string BoardExpectation
        {
            get
            {
                int n = Membership(S.competitionKey)?.clubIds.Count ?? 20;
                if (M.target <= 1) return "Win the league";
                if (M.target <= 4) return "Finish in the top four";
                if (M.target <= Math.Max(6, n / 3)) return "Challenge for Europe";
                if (M.target <= n / 2) return "A top-half finish";
                if (M.target <= n - 4) return "Mid-table";
                return "Avoid relegation";
            }
        }

        // ------------------------------------------------------------------ picking the team

        static int Fit(Position player, Position slot)
        {
            if (player == slot) return 0;
            bool gkP = player == Position.GK, gkS = slot == Position.GK;
            if (gkP != gkS) return gkS ? -40 : -30;
            int Line(Position p) => p == Position.CB || p == Position.LB || p == Position.RB ? 0
                : p == Position.CDM || p == Position.CM || p == Position.CAM ? 1 : 2;
            bool near = (player == Position.LB && slot == Position.RB) || (player == Position.RB && slot == Position.LB)
                || (player == Position.LW && slot == Position.RW) || (player == Position.RW && slot == Position.LW)
                || (player == Position.CDM && (slot == Position.CM || slot == Position.CB)) || (player == Position.CM && (slot == Position.CDM || slot == Position.CAM))
                || (player == Position.CAM && (slot == Position.CM || slot == Position.ST || slot == Position.LW || slot == Position.RW))
                || ((player == Position.LW || player == Position.RW) && (slot == Position.ST || slot == Position.CAM))
                || (player == Position.ST && (slot == Position.CAM || slot == Position.LW || slot == Position.RW));
            if (near) return -3;
            return Line(player) == Line(slot) ? -6 : -12;
        }

        /// <summary>Players who can play this week for a side: your club's fit squad, or a nation's best.</summary>
        public List<SquadPlayer> Available(string sideId)
        {
            if (People == null) return new List<SquadPlayer>();
            if (NationTeams.IsNation(sideId))
            {
                var nation = NationOf(sideId)?.name;
                return People.players.Where(p => p.nation == nation && p.injury == 0 && !string.IsNullOrEmpty(p.clubId)).OrderByDescending(p => p.ovr).Take(26).ToList();
            }
            return People.Squad(sideId).Where(p => p.injury == 0).ToList();
        }

        /// <summary>The eleven in formation order, each with the slot they fill and their rating there. Takes the
        /// picked players if they're all fit, otherwise (or with auto-pick on) the best available.</summary>
        public List<KeyValuePair<Position, SquadPlayer>> StartingEleven(string sideId = null)
        {
            sideId ??= S.clubId;
            var shape = Shape(M?.formation);
            var pool = Available(sideId);
            bool mine = sideId == S.clubId && M != null;
            if (mine && !M.autoPick && M.lineup.Count > 0)
            {
                // your picks (the fit ones), with any gaps filled by the best of the rest
                var chosen = M.lineup.Select(id => pool.FirstOrDefault(p => p.id == id)).Where(p => p != null).Take(11).ToList();
                var rest = pool.Where(p => !chosen.Contains(p)).ToList();
                if (chosen.Count < 11) chosen.AddRange(BestFor(shape, rest).Take(11 - chosen.Count));
                return Assign(shape, chosen);
            }
            return Assign(shape, BestFor(shape, pool));
        }

        static List<SquadPlayer> BestFor(Position[] shape, List<SquadPlayer> pool)
        {
            var left = new List<SquadPlayer>(pool);
            var picked = new List<SquadPlayer>();
            // the hardest slots first: keeper, then the rest in order
            foreach (var slot in shape.OrderBy(s => s == Position.GK ? 0 : 1))
            {
                var best = left.OrderByDescending(p => p.ovr + Fit(p.Position, slot)).FirstOrDefault();
                if (best == null) break;
                picked.Add(best);
                left.Remove(best);
            }
            return picked;
        }

        /// <summary>Give each chosen player the slot that suits them best (greedy, keeper first).</summary>
        static List<KeyValuePair<Position, SquadPlayer>> Assign(Position[] shape, List<SquadPlayer> players)
        {
            var left = new List<SquadPlayer>(players);
            var result = new List<KeyValuePair<Position, SquadPlayer>>();
            foreach (var slot in shape.OrderBy(s => s == Position.GK ? 0 : 1).ThenBy(s => (int)s))
            {
                var best = left.OrderByDescending(p => p.ovr + Fit(p.Position, slot)).FirstOrDefault();
                result.Add(new KeyValuePair<Position, SquadPlayer>(slot, best));
                if (best != null) left.Remove(best);
            }
            return result.OrderBy(kv => Array.IndexOf(shape, kv.Key)).ToList();
        }

        public static int RatingIn(SquadPlayer p, Position slot) => p == null ? 30 : Math.Max(20, p.ovr + Fit(p.Position, slot));

        /// <summary>Your side's level this week: the eleven's average rating in their slots, plus preparation.</summary>
        public float ManagedLevel(string sideId)
        {
            var xi = StartingEleven(sideId);
            if (xi.Count == 0) return TeamLevel(sideId);
            float lvl = (float)xi.Average(kv => RatingIn(kv.Value, kv.Key));
            if (M.prep == "tactics") lvl += 1.0f;
            return lvl;
        }

        // ------------------------------------------------------------------ the week

        public List<TrainingOption> ManagerOptions() => new List<TrainingOption>
        {
            new TrainingOption { id = "tactics", name = "Tactical work", description = "Drill the shape for this opponent. A little sharper on matchday." },
            new TrainingOption { id = "fitness", name = "Fitness and recovery", description = "Fewer knocks this week." },
            new TrainingOption { id = "youth", name = "Work with the youngsters", description = "Under-21s in the squad improve a little faster." },
        };

        void ManagerPrepare(string optionId)
        {
            M.prep = optionId ?? "tactics";
            if (M.prep == "youth" && People != null)
                foreach (var p in People.Squad(S.clubId).Where(p => p.AgeIn(S.seasonYear) <= 21 && p.ovr < p.pot))
                    if (rng.Chance(0.12)) p.ovr++;
            S.lastTraining = new TrainingReport { valid = true, focus = ManagerOptions().FirstOrDefault(o => o.id == M.prep)?.name ?? "" };
            S.phase = Phase.Match;
        }

        /// <summary>Plays a match your side is in: your picked eleven, tactics and luck against their squad.</summary>
        void PlayManagerMatch(string homeId, string awayId, MatchReport report, out int homeGoals, out int awayGoals, string mySide)
        {
            bool home = homeId == mySide;
            string oppId = home ? awayId : homeId;
            report.homeId = homeId;
            report.awayId = awayId;
            report.playerIsHome = home;
            report.selection = Selection.Starter;

            if (M.unemployed && !NationTeams.IsNation(mySide))
            {
                SimScore(TeamLevel(homeId), TeamLevel(awayId), out homeGoals, out awayGoals);
                report.homeGoals = homeGoals; report.awayGoals = awayGoals;
                report.selection = Selection.NoFixture;
                report.summary = "Out of work, you watch from the stands.";
                return;
            }

            var xi = StartingEleven(mySide);
            float mine = ManagedLevel(mySide);
            float theirs = TeamLevel(oppId);
            if (NationTeams.IsNation(oppId) && People != null)
            {
                // the other nation fields its own best players
                var oxi = Assign(Shape("4-3-3"), BestFor(Shape("4-3-3"), Available(oppId)));
                if (oxi.Count(kv => kv.Value != null) >= 11) theirs = (float)oxi.Average(kv => RatingIn(kv.Value, kv.Key));
            }

            double attack = 1, concede = 1;
            if (M.mentality == "Attacking") { attack = 1.16; concede = 1.18; }
            else if (M.mentality == "Defensive") { attack = 0.8; concede = 0.76; }
            double homeBase = neutralVenue ? 1.26 : 1.40, awayBase = neutralVenue ? 1.26 : 1.12;
            double myBase = home ? homeBase : awayBase, oppBase = home ? awayBase : homeBase;
            double lm = Math.Max(0.15, Math.Min(4.5, myBase * Math.Exp((mine - theirs) / 11.0) * attack));
            double lo = Math.Max(0.15, Math.Min(4.5, oppBase * Math.Exp((theirs - mine) / 11.0) * concede));
            int forGoals = rng.Poisson(lm), against = rng.Poisson(lo);
            homeGoals = home ? forGoals : against;
            awayGoals = home ? against : forGoals;
            report.homeGoals = homeGoals;
            report.awayGoals = awayGoals;

            // Scorers and the feed
            var xiPlayers = xi.Select(kv => kv.Value).Where(p => p != null).ToList();
            var oppPlayers = People == null ? new List<SquadPlayer>()
                : NationTeams.IsNation(oppId) ? Available(oppId) : People.Squad(oppId).Where(p => p.injury == 0).ToList();
            var moments = new List<(int minute, bool us, string who)>();
            for (int i = 0; i < forGoals; i++)
            {
                var who = Core.People.Scorer(xiPlayers, rng);
                if (who != null && !NationTeams.IsNation(mySide)) { who.goals++; }
                moments.Add((rng.Range(1, 91), true, who?.Surname));
            }
            for (int i = 0; i < against; i++)
                moments.Add((rng.Range(1, 91), false, Core.People.Scorer(oppPlayers, rng)?.Surname));
            moments.Sort((a, b) => a.minute.CompareTo(b.minute));

            string us = TeamName(mySide), them = TeamName(oppId);
            report.feed.Add($"Kick-off. {M.formation}, {M.mentality.ToLowerInvariant()}.");
            report.ticks.Add(new TickEvent { minute = 0, kind = TickKind.KickOff, text = $"Kick-off. {us} line up {M.formation}, {M.mentality.ToLowerInvariant()}." });
            int h = 0, a = 0;
            bool half = false;
            foreach (var mo in moments)
            {
                if (!half && mo.minute > 45) { half = true; report.ticks.Add(new TickEvent { minute = 45, kind = TickKind.HalfTime, text = "Half-time.", home = h, away = a }); }
                bool homeScored = mo.us == home;
                if (homeScored) h++; else a++;
                string team = mo.us ? us : them;
                string text = mo.who == null ? $"GOAL! {team} score." : string.Format(Pick(GoalLines), team, mo.who);
                report.feed.Add($"{mo.minute}'  {text}  ({h}-{a})");
                report.ticks.Add(new TickEvent { minute = mo.minute, kind = TickKind.Goal, forUs = mo.us, text = text, home = h, away = a });
            }
            if (!half) report.ticks.Add(new TickEvent { minute = 45, kind = TickKind.HalfTime, text = "Half-time.", home = h, away = a });
            report.ticks.Add(new TickEvent { minute = 90, kind = TickKind.FullTime, text = $"Full time: {TeamName(homeId)} {homeGoals}-{awayGoals} {TeamName(awayId)}", home = h, away = a });
            report.feed.Add($"Full time: {TeamName(homeId)} {homeGoals}-{awayGoals} {TeamName(awayId)}");
            report.minutes = 90;

            // Apps, knocks, the record and the board
            if (!NationTeams.IsNation(mySide))
            {
                foreach (var p in xiPlayers) p.apps++;
                double knock = M.prep == "fitness" ? 0.012 : 0.025;
                foreach (var p in xiPlayers)
                    if (rng.Chance(knock))
                    {
                        p.injury = rng.Range(1, 7);
                        AddNews($"{p.name} picks up an injury against {them}: out for {p.injury} week{(p.injury == 1 ? "" : "s")}.");
                    }
                M.played++;
                if (forGoals > against) M.won++; else if (forGoals == against) M.drawn++; else M.lost++;
                double expected = Math.Max(0.3, Math.Min(2.6, 1.35 + (mine - theirs + (home ? 2 : -2)) * 0.12));
                int pts = forGoals > against ? 3 : forGoals == against ? 1 : 0;
                double weight = report.cup ? 0.6 : 1.0;
                M.confidence = Clamp(M.confidence + (int)Math.Round((pts - expected) * 3 * weight), 0, 100);
            }
            report.summary = forGoals > against ? $"{us} win {forGoals}-{against}." : forGoals == against ? $"{us} draw {forGoals}-{against}." : $"{us} lose {forGoals}-{against}.";
            M.prep = "";
        }

        static readonly string[] GoalLines =
        {
            "GOAL! {0} score. {1} drives it low into the corner.",
            "GOAL! {0} score from a corner. {1} bundles it in at the back post.",
            "GOAL! {0} score. {1} rises highest and heads it in.",
            "GOAL! {0} score on the counter-attack. {1} finishes it off.",
            "GOAL! {0} score from the penalty spot. {1} sends the keeper the wrong way.",
            "GOAL! {0} score. {1} curls it into the top corner.",
            "GOAL! {0} score. {1} taps in at the far post.",
        };

        string Pick(string[] lines) => lines[rng.Range(0, lines.Length)];

        /// <summary>After each week: knocks heal, and a board that has lost faith sacks you mid-season.</summary>
        void ManagerEndOfWeek()
        {
            if (People != null)
                foreach (var p in People.Squad(S.clubId)) if (p.injury > 0) p.injury--;
            int leagueGames = S.table.FirstOrDefault(r => r.clubId == S.clubId)?.played ?? 0;
            if (!M.unemployed && leagueGames >= 10 && M.confidence < 12)
            {
                AddNews($"Sacked! {ClubName(S.clubId)}'s board have lost faith and dismiss {S.player.name}.");
                EndSpell("Sacked");
                M.unemployed = true;
                M.sackings++;
                M.reputation = Clamp(M.reputation - 6, 0, 100);
            }
            if (S.week > 0 && S.week % 4 == 0) RefreshOpenings(false);
        }

        void EndSpell(string ending)
        {
            M.spells.Add(new ManagerSpell { clubId = S.clubId, fromYear = M.jobStartYear, toYear = S.seasonYear, played = M.played, won = M.won, drawn = M.drawn, lost = M.lost, ending = ending });
            M.played = M.won = M.drawn = M.lost = 0;
        }

        // ------------------------------------------------------------------ transfers

        /// <summary>The summer (season review, the first four weeks) and January (three weeks around halfway).</summary>
        public bool TransferWindowOpen
        {
            get
            {
                if (M == null || M.unemployed) return false;
                if (S.phase == Phase.SeasonReview) return true;
                int mid = S.rounds / 2;
                return S.week < 4 || (S.week >= mid - 1 && S.week <= mid + 1);
            }
        }

        public string WindowName => S.phase == Phase.SeasonReview || S.week < 4 ? "Summer window" : "January window";

        /// <summary>A world player (from a club outside the game's leagues), if not already in this career's world.</summary>
        IEnumerable<SquadPlayer> WorldPlayers() => Db.Squads == null ? Enumerable.Empty<SquadPlayer>()
            : Db.Squads.WorldByClub.Values.SelectMany(l => l).Where(p => People.Find(p.id) == null && !M.sold.Contains(p.id));

        /// <summary>Players you could try to sign. scope: "leagues" (the game's clubs), "abroad", "free".</summary>
        public List<SquadPlayer> TransferTargets(string scope, Position? pos, int minOvr, long maxFee, int take = 80)
        {
            if (People == null) return new List<SquadPlayer>();
            IEnumerable<SquadPlayer> src = scope == "free" ? People.FreeAgents
                : scope == "abroad" ? WorldPlayers()
                : People.players.Where(p => !string.IsNullOrEmpty(p.clubId) && p.clubId != S.clubId && !p.clubId.StartsWith("W"));
            return src.Where(p => (pos == null || p.Position == pos) && p.ovr >= minOvr && !M.sold.Contains(p.id) && AskingFee(p) <= maxFee)
                      .OrderByDescending(p => p.ovr).ThenBy(p => AskingFee(p)).Take(take).ToList();
        }

        public string ClubOf(SquadPlayer p)
        {
            if (string.IsNullOrEmpty(p.clubId)) return "Free agent";
            if (p.clubId.StartsWith("W") && Db.Squads != null && Db.Squads.WorldClubs.TryGetValue(p.clubId, out var w)) return $"{w.name} ({w.country})";
            return ClubName(p.clubId);
        }

        /// <summary>What the selling club wants: the player's value, more for a key man, less near the end of his contract.</summary>
        public long AskingFee(SquadPlayer p)
        {
            if (string.IsNullOrEmpty(p.clubId)) return 0;
            int age = p.AgeIn(S.seasonYear);
            double v = Math.Max(10, p.value > 0 ? p.value : Core.People.ValueFor(p.ovr, age, p.pot)) * 1000.0;
            if (Db.Era != null) v *= EraMoneyScale();
            bool key = People != null && !p.clubId.StartsWith("W") && People.Squad(p.clubId).OrderByDescending(x => x.ovr).Take(11).Contains(p);
            if (key) v *= 1.3;
            if (p.contractEnd > 0 && p.contractEnd <= S.seasonYear) v *= 0.6;
            if (p.clubId.StartsWith("W")) v *= 1.1;
            return (long)(Math.Round(v / 50_000) * 50_000);
        }

        /// <summary>A fee or budget as shown: today's money in the present, the era's own money in Classics.</summary>
        public string Money(long v) => FormatMoney((long)(v * FeeScale));
        /// <summary>A weekly wage as shown, in the era's money.</summary>
        public string WageText(long v) => "£" + ((long)Math.Round(v * WageScale)).ToString("N0");

        public int WageDemand(SquadPlayer p) => (int)(Core.People.WageFor(p.ovr, Club?.reputation ?? 50) * 1.1);

        /// <summary>Would he come? A star won't join a club far below him unless you're a big name yourself.</summary>
        public bool WouldJoin(SquadPlayer p, out string why)
        {
            float level = People.BestEleven(S.clubId);
            int rep = Club?.reputation ?? 40;
            int pull = (int)(level + 6 + (M.reputation - 40) / 10f + (string.IsNullOrEmpty(p.clubId) ? 4 : 0));
            if (p.ovr > pull) { why = $"{p.name} doesn't want to join a club at {ClubName(S.clubId)}'s level."; return false; }
            if (p.AgeIn(S.seasonYear) >= 31 && rep < 35 && p.ovr >= 80) { why = $"{p.name} wants one last big move, not this."; return false; }
            why = null;
            return true;
        }

        public TransferResult Bid(string playerId, long fee)
        {
            var r = new TransferResult();
            if (!TransferWindowOpen) { r.message = "The transfer window is shut."; return r; }
            var p = People.Find(playerId) ?? WorldPlayers().FirstOrDefault(x => x.id == playerId);
            if (p == null) { r.message = "That player isn't available."; return r; }
            if (People.Squad(S.clubId).Count >= 45) { r.message = "Your squad is full (45). Sell or release someone first."; return r; }
            if (fee > M.budget) { r.message = $"You only have {Money(M.budget)} to spend."; return r; }
            int wage = WageDemand(p);
            if (WageBill(S.clubId) + wage > M.wageBudget) { r.message = $"He wants £{wage:N0} a week; that breaks your wage budget (£{M.wageBudget:N0})."; return r; }
            if (!WouldJoin(p, out var why)) { r.message = why; return r; }
            long ask = AskingFee(p);
            if (fee < ask && !(fee >= ask * 0.8 && rng.Chance(0.35)))
            {
                r.counterFee = ask;
                r.message = fee < ask * 0.75 ? $"{ClubOf(p)} laugh it off. They want {Money(ask)}." : $"{ClubOf(p)} say no, but would take {Money(ask)}.";
                return r;
            }

            string from = ClubOf(p);
            if (People.Find(p.id) == null) { p = p.Clone(); People.players.Add(p); }
            Core.People.Move(People, p, S.clubId, S.seasonYear, Db, rng);
            p.wage = wage;
            M.budget -= fee;
            M.lineup.Clear();
            string deal = fee == 0 ? $"{p.name} joins on a free from {from}." : $"{p.name} signs from {from} for {Money(fee)}.";
            M.dealLog.Add($"{SeasonLabel}: {deal}");
            AddNews(deal);
            r.done = true;
            r.message = deal;
            return r;
        }

        /// <summary>Sell to the best club that wants him; the fee goes into your budget.</summary>
        public TransferResult Sell(string playerId)
        {
            var r = new TransferResult();
            if (!TransferWindowOpen) { r.message = "The transfer window is shut."; return r; }
            var p = People.Find(playerId);
            if (p == null || p.clubId != S.clubId) { r.message = "He isn't yours to sell."; return r; }
            if (People.Squad(S.clubId).Count <= 16) { r.message = "You need at least 16 players."; return r; }
            var buyer = Db.AllClubs.Where(c => c.id != S.clubId && InPlay(c.id) && People.BestEleven(c.id) >= p.ovr - 6 && People.BestEleven(c.id) <= p.ovr + 4)
                .OrderBy(c => rng.Value()).FirstOrDefault();
            long fee = (long)(AskingFee(p) * rng.Range(0.8f, 1.05f));
            fee = (long)(Math.Round(fee / 50_000.0) * 50_000);
            string to = buyer?.name ?? "a club abroad";
            Core.People.Move(People, p, buyer?.id ?? "W0", S.seasonYear, Db, rng);
            M.budget += fee;
            M.sold.Add(p.id);
            M.lineup.Remove(p.id);
            string deal = $"{p.name} is sold to {to} for {Money(fee)}.";
            M.dealLog.Add($"{SeasonLabel}: {deal}");
            AddNews(deal);
            r.done = true;
            r.message = deal;
            return r;
        }

        /// <summary>Let a player go for nothing (his wages come off the bill).</summary>
        public TransferResult ReleasePlayer(string playerId)
        {
            var r = new TransferResult();
            var p = People.Find(playerId);
            if (p == null || p.clubId != S.clubId) { r.message = "He isn't yours to release."; return r; }
            if (People.Squad(S.clubId).Count <= 16) { r.message = "You need at least 16 players."; return r; }
            p.clubId = "";
            p.contractEnd = 0;
            People.Changed();
            M.sold.Add(p.id);
            M.lineup.Remove(p.id);
            r.done = true;
            r.message = $"{p.name} is released.";
            AddNews(r.message);
            return r;
        }

        public TransferResult AcceptBid(int index)
        {
            var r = new TransferResult();
            if (index < 0 || index >= M.bids.Count) { r.message = "That bid has gone."; return r; }
            var b = M.bids[index];
            M.bids.RemoveAt(index);
            var p = People.Find(b.playerId);
            if (p == null || p.clubId != S.clubId) { r.message = "He's no longer yours."; return r; }
            Core.People.Move(People, p, b.clubId, S.seasonYear, Db, rng);
            M.budget += b.fee;
            M.sold.Add(p.id);
            M.lineup.Remove(p.id);
            string deal = $"{p.name} is sold to {ClubName(b.clubId)} for {Money(b.fee)}.";
            M.dealLog.Add($"{SeasonLabel}: {deal}");
            AddNews(deal);
            r.done = true;
            r.message = deal;
            return r;
        }

        /// <summary>Bigger clubs come in for your best players in the summer.</summary>
        void SummerBids()
        {
            M.bids.Clear();
            if (People == null || M.unemployed) return;
            foreach (var p in People.Squad(S.clubId).OrderByDescending(p => p.ovr).Take(5))
            {
                if (!rng.Chance(0.35)) continue;
                var buyer = Db.AllClubs.Where(c => c.id != S.clubId && InPlay(c.id) && c.reputation > (Club?.reputation ?? 0) && People.BestEleven(c.id) <= p.ovr + 3)
                    .OrderBy(c => rng.Value()).FirstOrDefault();
                if (buyer == null) continue;
                long fee = (long)(Math.Round(AskingFee(p) * rng.Range(0.85f, 1.2f) / 50_000.0) * 50_000);
                M.bids.Add(new IncomingBid { playerId = p.id, clubId = buyer.id, fee = fee });
            }
        }

        // ------------------------------------------------------------------ the summer

        void ManagerEndSeason()
        {
            S.offers.Clear();
            S.reviewNotes.Clear();
            S.mustChooseOffer = false;
            int pos = LeaguePosition();
            var club = Club;
            S.history.Add(new SeasonRecord
            {
                seasonYear = S.seasonYear, age = S.player.age, clubId = S.clubId, competition = S.competitionName,
                appearances = M.played, goals = M.won, assists = M.drawn, leaguePosition = pos,
            });

            FinishCups();
            if (!M.unemployed)
            {
                S.reviewNotes.Add($"{TeamName(S.clubId)} finished {Ordinal(pos)} in the {S.competitionName}. The board expected {Ordinal(M.target)}.");
                foreach (var line in CupStatusLines()) S.reviewNotes.Add(line);
                if (pos == 1)
                {
                    AwardTrophy(S.competitionName, "league", Db.LeagueInfo(S.competitionKey)?.trophy);
                    S.reviewNotes.Add($"Champions! {TeamName(S.clubId)} win the {S.competitionName}.");
                }
            }
            int won = S.trophies.Count(t => t.seasonYear == S.seasonYear);
            if (won > 0) S.reviewNotes.Add($"Trophies this season: {string.Join(", ", S.trophies.Where(t => t.seasonYear == S.seasonYear).Select(t => t.name))}.");

            string leagueBefore = S.competitionKey;
            UpdateLeagueMemberships();
            string leagueAfter = MembershipOfClub(S.clubId)?.leagueId;
            int tierMove = LeagueTier(leagueBefore) - LeagueTier(leagueAfter);   // +1 promoted, -1 relegated
            S.player.age++;

            if (!M.unemployed)
            {
                int diff = M.target - pos;
                M.confidence = Clamp(M.confidence + diff * 6 + won * 12 + tierMove * 30, 0, 100);
                M.reputation = Clamp(M.reputation + (int)Math.Round(diff * 1.2) + won * 4 + tierMove * 5 + (pos == 1 ? 4 : 0), 0, 100);
                string verdict = M.confidence >= 70 ? "The board are delighted."
                    : M.confidence >= 45 ? "The board are satisfied."
                    : M.confidence >= 25 ? "The board are disappointed. Next season needs to be better."
                    : "The board have seen enough.";
                S.reviewNotes.Add(verdict);
                if (M.confidence < 25)
                {
                    S.reviewNotes.Add($"Sacked. {ClubName(S.clubId)} dismiss {S.player.name}.");
                    EndSpell("Sacked");
                    M.unemployed = true;
                    M.sackings++;
                    M.reputation = Clamp(M.reputation - 5, 0, 100);
                }
            }
            S.reviewNotes.Add($"Your reputation as a manager: {M.reputation}/100.");

            JobOffers();
            S.mustChooseOffer = M.unemployed;
            RefreshOpenings(true);
            AgreedJobAtReview();
            SummerBids();
            M.sold.Clear();
            S.phase = Phase.SeasonReview;
        }

        int LeagueTier(string leagueId) => Db.LeagueInfo(leagueId)?.tier ?? 1;

        /// <summary>Clubs (and nations) that want you, from your reputation.</summary>
        void JobOffers()
        {
            int rep = M.reputation;
            int myRep = M.unemployed ? 0 : Club?.reputation ?? 0;
            var clubs = ClubsInPlay.Where(c => c.id != S.clubId && c.reputation <= rep + 14 && c.reputation > (M.unemployed ? rep - 35 : myRep - 2)).ToList();
            rng.Shuffle(clubs);
            int want = M.unemployed ? 3 : rep >= myRep + 4 ? 2 : (rng.Chance(0.3) ? 1 : 0);
            foreach (var c in clubs.OrderByDescending(c => c.reputation).Take(want * 3).OrderBy(c => rng.Value()).Take(want))
                S.offers.Add(new Offer { type = OfferType.Transfer, clubId = c.id, kind = "Manager", role = "Manager", years = 3, wage = ManagerWage(c),
                    headline = $"{c.name} want you as their manager.", detail = $"{LeagueNameOf(c.id)}  ·  budget about {Money(TransferBudget(c))}" });
            if (M.unemployed && S.offers.Count == 0)
            {
                var c = ClubsInPlay.Where(x => x.id != S.clubId).OrderBy(x => Math.Abs(x.reputation - rep + 10)).FirstOrDefault();
                if (c != null) S.offers.Add(new Offer { type = OfferType.Transfer, clubId = c.id, kind = "Manager", role = "Manager", years = 2, wage = ManagerWage(c),
                    headline = $"{c.name} give you a chance.", detail = LeagueNameOf(c.id) });
            }

            // A national team, for a manager with a name
            if (string.IsNullOrEmpty(M.nationJob) && rep >= 50 && rng.Chance(0.5))
            {
                var own = Db.NationByName(S.player.nation);
                var nations = Db.NationList.Where(n => n.ExistsIn(S.seasonYear) && n.strength <= rep + 22 && n.strength >= rep - 10).ToList();
                var pick = own != null && nations.Contains(own) && rng.Chance(0.5) ? own : nations.Count > 0 ? nations[rng.Range(0, nations.Count)] : null;
                if (pick != null)
                    S.offers.Add(new Offer { type = OfferType.Renewal, clubId = NationTeams.Id(pick.code), kind = "National", role = "National team manager", years = 4,
                        headline = $"{pick.name} offer you their national team job.", detail = "Alongside your club job: international weeks and summer tournaments." });
            }
            if (S.player.age >= 55) S.offers.Add(new Offer { type = OfferType.Retire, headline = "Retire", detail = "Hang up the tracksuit." });
        }

        /// <summary>Take an offer. A club job starts the new season there; a national job is added and the summer goes on.</summary>
        bool ManagerAcceptOffer(Offer o)
        {
            if (o.type == OfferType.Retire)
            {
                if (!M.unemployed) EndSpell("Retired");
                S.status = CareerStatus.Retired;
                S.phase = Phase.Retired;
                AddNews($"{S.player.name} retires from management.");
                return true;
            }
            if (o.type == OfferType.Renewal && NationTeams.IsNation(o.clubId))
            {
                M.nationJob = o.clubId;
                S.offers.Remove(o);
                AddNews($"{S.player.name} is the new manager of {NationOf(o.clubId)?.name}.");
                return true;
            }
            if (!M.unemployed) EndSpell("Moved on");
            M.unemployed = false;
            M.agreedClubId = "";
            S.clubId = o.clubId;
            M.bids.Clear();
            AddNews($"{S.player.name} is the new manager of {ClubName(o.clubId)}.");
            StartNextSeason();
            NewJobTerms(o.clubId, true);
            return true;
        }

        /// <summary>Stay at your club for another season: new budget and expectations.</summary>
        bool ManagerStay()
        {
            if (M.unemployed) return false;
            StartNextSeason();
            NewJobTerms(S.clubId, false);
            M.jobStartYear = M.jobStartYear == 0 ? S.seasonYear : M.jobStartYear;
            return true;
        }

        /// <summary>A manager's squad is kept at 18 or more: the academy fills the gaps.</summary>
        void ManagerTopUp()
        {
            if (People == null || M.unemployed) return;
            Core.People.FillSquad(People, Db, Club, S.seasonYear, rng, 18);
        }
    }
}

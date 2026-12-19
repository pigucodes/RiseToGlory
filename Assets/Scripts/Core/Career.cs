using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    public class TrainingOption
    {
        public string id;
        public string name;
        public string description;
        public Stat[] stats = new Stat[0];
        public float rate;
        public int fitnessCost;
        public bool rest;
        public bool rehab;
    }

    /// <summary>
    /// All career rules: creation, weekly training, events, matches, season end, offers.
    /// Pure C# with no Unity dependency, so it can be tested headlessly.
    /// </summary>
    public partial class Career
    {
        public readonly GameDatabase Db;
        public readonly CareerState S;
        readonly Rng rng;
        bool neutralVenue;             // summer tournament games: no home advantage
        double weightMultiplier = 1.0; // reputation weight of the match being played (cups use their prestige)

        const double EventChancePerWeek = 0.28;

        public Career(GameDatabase db, CareerState state)
        {
            Db = db;
            S = state;
            rng = new Rng(S.rng);
            while (S.player.progress.Count < Ratings.StatCount) S.player.progress.Add(0f);

            // Saves from before the calendar existed: one league round per week
            if (S.calendar.Count == 0 && S.rounds > 0)
            {
                for (int r = 0; r < S.rounds; r++) S.calendar.Add(new CalendarSlot { leagueRound = r });
            }
            S.saveVersion = 2;
            if (S.eraId == null) S.eraId = "";
            if (S.onceEventIds == null) S.onceEventIds = new List<string>();
            if (S.lastEventChips == null) S.lastEventChips = new List<string>();
            if (S.manager != null)
            {
                if (S.manager.openings == null) S.manager.openings = new List<string>();
                if (S.manager.applied == null) S.manager.applied = new List<string>();
                if (S.manager.agreedClubId == null) S.manager.agreedClubId = "";
            }
            Db.ApplyEraYear(S.seasonYear);   // era levels are kept in the data, not the save
            EnsurePeople();
        }

        // =====================================================================
        // Creation
        // =====================================================================

        /// <summary>Rolls a new 16/17-year-old with position-shaped attributes and a hidden potential.</summary>
        public static PlayerState RollPlayer(string name, string nation, Position pos, int age, uint seed, int? potential = null)
        {
            var r = new Rng(Rng.Seeded(seed));
            var p = new PlayerState { name = name, nation = nation, position = pos, age = age };
            p.potential = Clamp((int)Math.Round(78 + r.Normal() * 6.0), 64, 94);
            if (potential.HasValue) p.potential = Clamp(potential.Value, 40, 99);
            int talent = (p.potential - 80) / 3;
            int baseLevel = age <= 16 ? 42 : 46;

            for (int i = 0; i < Ratings.StatCount; i++)
            {
                var stat = (Stat)i;
                float w = Ratings.Weight(pos, stat);
                double v;
                if (w > 0) v = baseLevel + talent + 4 + w * 20 + r.Normal() * 3.5;
                else if (pos == Position.GK && stat == Stat.Pace) v = baseLevel + talent - 2 + r.Normal() * 4;
                else if (pos != Position.GK && i >= (int)Stat.Diving) v = 8 + r.Normal() * 3;
                else v = baseLevel + talent - 8 + r.Normal() * 5;
                p.attributes.Set(stat, Clamp((int)Math.Round(v), 5, 80));
                p.progress.Add(0f);
            }

            p.potentialLow = Clamp(p.potential - r.Range(2, 7), 40, 99);
            p.potentialHigh = Clamp(p.potential + r.Range(2, 7), 40, 99);
            p.morale = 75;
            p.fitness = 100;
            p.form = 6.5f;
            p.reputation = 3;
            return p;
        }

        /// <summary>Secret careers: replace the rolled attributes with hand-picked ones (1-99). Potential is raised to at
        /// least the new overall so the player can still develop, and the scouted range brackets it.</summary>
        public static void ApplyCustomStats(PlayerState p, Attributes stats, int potential)
        {
            for (int i = 0; i < Ratings.StatCount; i++)
                p.attributes.Set((Stat)i, Clamp(stats.Get((Stat)i), 1, 99));
            int overall = Ratings.Overall(p.attributes, p.position);
            p.potential = Clamp(Math.Max(potential, overall), 40, 99);
            p.potentialLow = Clamp(p.potential - 3, 40, 99);
            p.potentialHigh = Clamp(p.potential + 3, 40, 99);
        }

        public static Career StartNew(GameDatabase db, PlayerState player, string academyClubId, int seasonYear, uint seed)
        {
            var s = new CareerState
            {
                rng = Rng.Seeded(seed ^ 0x9E3779B9u),
                player = player,
                status = CareerStatus.Academy,
                seasonYear = seasonYear,
                clubId = academyClubId,
                academyLeagueId = db.Era == null ? db.InitialLeagueOf(academyClubId) : db.LeagueAt(academyClubId, seasonYear),
                eraId = db.Era?.id ?? "",
                snapshot = db.SnapshotOf(seasonYear),
            };
            db.ApplyEraYear(seasonYear);
            foreach (var l in db.Leagues)
                s.leagues.Add(new LeagueMembership { leagueId = l.league.id, clubIds = db.MembersAt(l.league.id, seasonYear) });

            s.contract = new Contract
            {
                clubId = academyClubId,
                kind = "Scholarship",
                role = "Academy scholar",
                wage = 150,
                endYear = seasonYear + Math.Max(0, 17 - player.age),
            };

            var career = new Career(db, s);
            s.contract.wage = career.ScaleWage(s.contract.wage);
            foreach (var h in db.Era?.headlines.Where(h => h.year == seasonYear) ?? Enumerable.Empty<Headline>()) career.AddNews(h.text);
            career.SetupSeason();
            career.AddNews($"{player.name} joins the {db.Club(academyClubId).name} academy on a scholarship.");
            return career;
        }

        // =====================================================================
        // Queries used by the UI
        // =====================================================================

        public int Overall => Ratings.Overall(S.player.attributes, S.player.position);

        public ClubData Club => Db.Club(S.clubId);

        public string ClubName(string id) => NationTeams.IsNation(id) ? NationOf(id)?.name ?? id : Db.Club(id)?.shortName ?? id;

        public string TeamName(string id)
        {
            var name = ClubName(id);
            if (NationTeams.IsNation(id)) return name;
            if (S.competitionKey == "youth") return name + " U18";
            if (S.competitionKey == "reserve") return name + " U21";
            return name;
        }

        /// <summary>The academy league of this career: the country whose youth system the player came through.</summary>
        public LeagueFile PathwayLeague
        {
            get
            {
                var l = string.IsNullOrEmpty(S.academyLeagueId) ? null : Db.LeagueFile(S.academyLeagueId);
                if (l != null && l.league.academyPathway) return l;
                // A club whose file is a lower division: that country's pathway league, not some other country's.
                return (l == null ? null : Db.PathwayLeagues.FirstOrDefault(x => x.league.country == l.league.country)) ?? Db.TopLeague;
            }
        }

        /// <summary>Clubs that can sign, loan or approach the player: in an era, only those in a league this season.</summary>
        public IEnumerable<ClubData> ClubsInPlay => Db.Era == null
            ? Db.AllClubs
            : S.leagues.SelectMany(l => l.clubIds).Distinct().Select(Db.Club).Where(c => c != null);

        public bool InPlay(string clubId) => Db.Era == null || S.leagues.Any(l => l.clubIds.Contains(clubId));

        /// <summary>Clubs whose academies can poach or take in this player: the academy league's current members.</summary>
        public IEnumerable<ClubData> AcademyClubs() => Membership(PathwayLeague.league.id).clubIds.Select(Db.Club).Where(c => c != null);

        public string SeasonLabel => $"{S.seasonYear}/{(S.seasonYear + 1) % 100:00}";

        /// <summary>Team quality in the current competition, on the same scale as player overall.</summary>
        public float TeamLevel(string clubId)
        {
            if (NationTeams.IsNation(clubId)) return NationOf(clubId)?.strength ?? 60f;
            var c = Db.Club(clubId);
            if (c == null) return 60f;
            switch (S.competitionKey)
            {
                case "youth": return 44f + c.academy * 0.14f;
                case "reserve": return 52f + c.academy * 0.14f;
                default: return c.strength + SquadShift(clubId);
            }
        }

        public CalendarSlot CurrentSlot => S.week >= 0 && S.week < S.calendar.Count ? S.calendar[S.week] : null;

        public CupRun CupRunOf(string cupId) => S.cups.FirstOrDefault(c => c.cupId == cupId);

        /// <summary>The player's league fixture this week, or null (cup week or a bye).</summary>
        public Fixture NextFixture()
        {
            var slot = CurrentSlot;
            if (slot == null || slot.cup || slot.international) return null;
            return S.fixtures.FirstOrDefault(f => f.round == slot.leagueRound && (f.home == S.clubId || f.away == S.clubId));
        }

        public class UpcomingMatch
        {
            public string competition;
            public string round;
            public string home;
            public string away;
            public bool cup;
        }

        /// <summary>What the player's club plays this week, league or cup. Null if nothing.</summary>
        public UpcomingMatch NextMatch()
        {
            var tour = S.tournament;
            if (tour != null && tour.active)
                return PlayerTournamentFixture(tour, out var th, out var ta)
                    ? new UpcomingMatch { competition = tour.name, round = tour.stage, home = th, away = ta }
                    : null;
            var slot = CurrentSlot;
            if (slot == null) return null;
            if (slot.international)
                return string.IsNullOrEmpty(slot.intlHome) ? null
                    : new UpcomingMatch { competition = slot.intlName, round = "International", home = slot.intlHome, away = slot.intlAway };
            if (slot.cup)
            {
                var run = CupRunOf(slot.cupId);
                var tie = run?.ties.FirstOrDefault(t => t.home == S.clubId || t.away == S.clubId);
                return tie == null ? null : new UpcomingMatch { competition = run.name, round = run.roundName, home = tie.home, away = tie.away, cup = true };
            }
            var fx = NextFixture();
            return fx == null ? null : new UpcomingMatch { competition = S.competitionName, round = $"Matchday {slot.leagueRound + 1}", home = fx.home, away = fx.away };
        }

        /// <summary>One line per cup the player's club entered this season.</summary>
        public List<string> CupStatusLines()
        {
            var lines = new List<string>();
            foreach (var run in S.cups.Where(c => c.playerClubEntered))
            {
                string status;
                if (run.winner == S.clubId) status = "Winners!";
                else if (!string.IsNullOrEmpty(run.playerExit)) status = $"Out in the {run.playerExit}";
                else if (!string.IsNullOrEmpty(run.winner)) status = $"Won by {ClubName(run.winner)}";
                else if (run.roundsPlayed == 0) status = "Not started";
                else status = $"Still in: {run.roundName ?? "next round"}";
                lines.Add($"{run.name}: {status}");
            }
            return lines;
        }

        public string LeagueFlagOf(string clubId)
        {
            var m = S.leagues.FirstOrDefault(l => l.clubIds.Contains(clubId));
            return m == null ? null : Db.LeagueInfo(m.leagueId)?.flag;
        }

        public List<TableRow> SortedTable()
        {
            return S.table
                .OrderByDescending(r => r.points)
                .ThenByDescending(r => r.goalsFor - r.goalsAgainst)
                .ThenByDescending(r => r.goalsFor)
                .ThenBy(r => ClubName(r.clubId))
                .ToList();
        }

        public int LeaguePosition()
        {
            var t = SortedTable();
            return t.FindIndex(r => r.clubId == S.clubId) + 1;
        }

        public EventDef PendingEvent() => string.IsNullOrEmpty(S.pendingEventId) ? null : Db.Events.FirstOrDefault(e => e.id == S.pendingEventId);

        public List<TrainingOption> TrainingOptions()
        {
            if (IsManager) return ManagerOptions();
            var list = new List<TrainingOption>();
            var p = S.player;
            if (p.injuryWeeks > 0)
            {
                list.Add(new TrainingOption { id = "rehab", name = "Rehab", description = "You're injured. Work with the physios to get back to fitness.", rehab = true });
                return list;
            }

            if (p.position == Position.GK)
            {
                list.Add(Opt("shotstop", "Shot-Stopping", "Reflex and diving drills.", 0.18f, 7, Stat.Reflexes, Stat.Diving));
                list.Add(Opt("handling", "Handling & Positioning", "Catching, angles and starting position.", 0.18f, 6, Stat.Handling, Stat.Positioning));
                list.Add(Opt("distribution", "Distribution & Speed", "Kicking range and getting off your line quickly.", 0.18f, 7, Stat.Kicking, Stat.Pace));
            }
            else
            {
                list.Add(Opt("attacking", "Attacking", "Finishing and ball carrying.", 0.18f, 7, Stat.Shooting, Stat.Dribbling));
                list.Add(Opt("playmaking", "Playmaking", "Passing range and close control.", 0.18f, 6, Stat.Passing, Stat.Dribbling));
                list.Add(Opt("defending", "Defending", "Tackling, marking and duels.", 0.18f, 8, Stat.Defending, Stat.Physical));
                list.Add(Opt("athletic", "Athletic", "Sprints and strength work in the gym.", 0.18f, 9, Stat.Pace, Stat.Physical));
            }

            var rel = Ratings.RelevantStats(p.position).ToArray();
            list.Add(Opt("drills", "Position Drills", "Balanced work on everything your position needs. Slower per attribute.", 0.075f, 8, rel));
            list.Add(new TrainingOption { id = "rest", name = "Rest", description = "Recover fitness and clear your head. No attribute gains.", rest = true });
            return list;
        }

        static TrainingOption Opt(string id, string name, string desc, float rate, int cost, params Stat[] stats)
            => new TrainingOption { id = id, name = name, description = desc, rate = rate, fitnessCost = cost, stats = stats };

        // =====================================================================
        // Weekly loop
        // =====================================================================

        public void Train(string optionId)
        {
            if (S.phase != Phase.Training) return;
            if (IsManager) { ManagerPrepare(optionId); return; }
            var options = TrainingOptions();
            var opt = options.FirstOrDefault(o => o.id == optionId) ?? options[0];
            var p = S.player;
            int before = Overall;
            var rep = new TrainingReport { valid = true, focus = opt.name, overallBefore = before };
            if (!opt.rest && !opt.rehab) S.lastFocusId = opt.id;

            if (opt.rest)
            {
                p.fitness = Clamp(p.fitness + 22, 0, 100);
                p.morale = Clamp(p.morale + 2, 0, 100);
                rep.lines.Add("You take it easy and recover. Fitness +22.");
            }
            else if (opt.rehab)
            {
                p.fitness = Clamp(p.fitness + 10, 0, 100);
                rep.lines.Add($"Rehab with the physios. {p.injuryWeeks} week(s) until you're back.");
            }
            else
            {
                float mult = GrowthMultiplier() * (p.fitness < 40 ? 0.6f : 1f);
                foreach (var stat in opt.stats)
                {
                    int ups = AddProgress(stat, opt.rate * mult * rng.Range(0.7f, 1.3f));
                    if (ups > 0) rep.lines.Add($"+{ups} {Ratings.Name(stat, p.position)}");
                }
                p.fitness = Clamp(p.fitness - opt.fitnessCost, 0, 100);
                if (rep.lines.Count == 0) rep.lines.Add("Good session. The improvements are coming.");
                if (p.fitness < 40) rep.lines.Add("You're running on empty. Training is less effective when tired.");
            }

            rep.overallAfter = Overall;
            if (rep.overallAfter > before) rep.lines.Add($"Overall rating up to {rep.overallAfter}!");
            S.lastTraining = rep;
            S.lastEventTitle = null;
            S.lastEventResult = null;

            var ev = RollEvent();
            if (ev != null)
            {
                S.pendingEventId = ev.id;
                S.phase = Phase.Event;
            }
            else S.phase = Phase.Match;
        }

        /// <summary>
        /// Plays out every remaining week of the season without stopping: training repeats the player's last
        /// focus (resting when tired, rehab when injured), events take their first choice, matches play
        /// without a ticker. Stops at the season review so offers and contracts stay the player's decision.
        /// Returns the number of weeks simulated.
        /// </summary>
        public int SimulateRestOfSeason()
        {
            int weeks = 0, guard = 0;
            bool inTournament = S.tournament != null && S.tournament.active;   // play the tournament out, then stop at the new season
            while (guard++ < 1000)
            {
                switch (S.phase)
                {
                    case Phase.Training:
                        Train(AutoTrainingChoice());
                        break;
                    case Phase.Event:
                        ResolveEvent(0);
                        break;
                    case Phase.Match:
                        PlayMatch();
                        weeks++;
                        if (inTournament && !S.tournament.active) return weeks;
                        break;
                    default:
                        return weeks;   // season review or retired
                }
            }
            return weeks;
        }

        string AutoTrainingChoice()
        {
            var options = TrainingOptions();
            if (options.Count == 1) return options[0].id;                     // injured: rehab
            if (S.player.fitness < 45) return "rest";
            var last = options.FirstOrDefault(o => !o.rest && !o.rehab && o.id == S.lastFocusId);
            return last?.id ?? "drills";
        }

        public void ResolveEvent(int choiceIndex)
        {
            if (S.phase != Phase.Event) return;
            var e = PendingEvent();
            if (e == null || e.choices.Count == 0) { S.pendingEventId = null; S.phase = Phase.Match; return; }

            var ch = e.choices[Clamp(choiceIndex, 0, e.choices.Count - 1)];
            var p = S.player;
            var fx = ch.effects ?? new EventEffects();
            var parts = EffectChips(fx).Where(c => !c.Contains("injury risk") && !c.StartsWith("Out for")).ToList();

            foreach (var sc in fx.stats ?? new List<StatChange>())
            {
                Stat stat;
                if (sc.stat == "key") stat = Ratings.KeyStat(p.position);
                else if (!Ratings.TryParseStat(sc.stat, out stat)) continue;
                p.attributes.Add(stat, sc.amount);
            }
            if (fx.morale != 0) p.morale = Clamp(p.morale + fx.morale, 0, 100);
            if (fx.fitness != 0) p.fitness = Clamp(p.fitness + fx.fitness, 0, 100);
            if (fx.reputation != 0) p.reputation = Clamp(p.reputation + fx.reputation, 0, 100);
            if (fx.form != 0) p.form = Math.Max(3f, Math.Min(10f, p.form + fx.form));
            string text = EventText(ch.result);
            if (fx.injuryWeeks > 0)
            {
                if (fx.injuryChance <= 0 || rng.Chance(fx.injuryChance))
                {
                    p.injuryWeeks += fx.injuryWeeks;
                    parts.Add($"Out for {fx.injuryWeeks} week{(fx.injuryWeeks == 1 ? "" : "s")}");
                    if (fx.injuryChance > 0) text += " It goes. You feel it pull, and you're off.";
                }
                else parts.Add("Got away with it");
            }

            S.lastEventTitle = EventText(e.title);
            S.lastEventChoice = EventText(ch.label);
            S.lastEventChips = parts;
            S.lastEventResult = parts.Count > 0 ? $"{text} ({string.Join(", ", parts)})" : text;
            S.recentEventIds.Add(e.id);
            while (S.recentEventIds.Count > 10) S.recentEventIds.RemoveAt(0);
            if (e.once && !S.onceEventIds.Contains(e.id)) S.onceEventIds.Add(e.id);
            S.pendingEventId = null;
            S.phase = Phase.Match;
        }

        public void PlayMatch()
        {
            if (S.phase != Phase.Match) return;
            if (S.tournament != null && S.tournament.active) { PlayTournamentWeek(); return; }
            var p = S.player;
            var slot = CurrentSlot;
            var report = new MatchReport { valid = true, round = S.week, competition = S.competitionName };
            weightMultiplier = 1.0;

            if (slot != null && slot.international && !string.IsNullOrEmpty(slot.intlHome))
            {
                // International break: no club football this week
                report = PlayInternational(slot.intlHome, slot.intlAway, slot.intlName, 1.0);
            }
            else if (slot != null && slot.cup)
            {
                var run = CupRunOf(slot.cupId);
                var def = Db.Cup(slot.cupId);
                report.cup = true;
                report.competition = run?.name ?? slot.cupId;
                report.cupRound = run?.roundName;
                weightMultiplier = def?.prestige ?? 1.0;
                if (run != null) PlayCupRound(run, report);
            }
            else
            {
                int round = slot?.leagueRound ?? S.week;
                var fx = NextFixture();
                foreach (var f in S.fixtures.Where(f => f.round == round && f != fx))
                {
                    SimScore(TeamLevel(f.home), TeamLevel(f.away), out f.homeGoals, out f.awayGoals);
                    f.played = true;
                    ApplyResult(f);
                }

                if (fx == null)
                {
                    report.selection = Selection.NoFixture;
                    report.summary = "No fixture this week. A chance to recharge.";
                }
                else
                {
                    report.leagueRound = round;
                    PlayOwnMatch(fx.home, fx.away, report, out fx.homeGoals, out fx.awayGoals);
                    fx.played = true;
                    ApplyResult(fx);
                }
            }

            // End of week
            p.fitness = Clamp(p.fitness + 12, 0, 100);
            if (p.injuryWeeks > 0) p.injuryWeeks--;
            S.lastMatch = report;
            if (IsManager) ManagerEndOfWeek();
            S.week++;
            AdvanceCalendar();

            if (S.week >= S.rounds) EndSeason();
            else S.phase = Phase.Training;
        }

        /// <summary>Plays the player's own match. Fills the report and returns the score.</summary>
        void PlayOwnMatch(string homeId, string awayId, MatchReport report, out int homeGoals, out int awayGoals, string mySide = null)
        {
            if (IsManager) { PlayManagerMatch(homeId, awayId, report, out homeGoals, out awayGoals, mySide ?? S.clubId); return; }
            var p = S.player;
            int ovr = Overall;
            mySide = mySide ?? S.clubId;
            bool home = homeId == mySide;
            report.homeId = homeId;
            report.awayId = awayId;
            report.playerIsHome = home;
            float myLevel = TeamLevel(mySide);
            // With real squads you're up against your rival for the shirt as much as the team's level
            var rival = mySide == S.clubId ? Rival : null;
            float competitor = rival == null ? myLevel : myLevel * 0.4f + rival.ovr * 0.6f;

            // ---- Selection ----
            int minutes = 0, onMinute = 0, offMinute = 0;
            if (p.injuryWeeks > 0) report.selection = Selection.Injured;
            else
            {
                double score = ovr - competitor + (p.form - 6.5) * 1.5 + (p.fitness - 75) / 12.0 + rng.Normal() * 3.0;
                if (score >= -1.5)
                {
                    report.selection = Selection.Starter;
                    // Goalkeepers play the full match; outfield starters are sometimes taken off
                    minutes = p.position == Position.GK ? 90 : (p.fitness < 50 || rng.Chance(0.2)) ? rng.Range(58, 88) : 90;
                    onMinute = 0;
                    offMinute = minutes;
                }
                else if (score >= -5.5 && rng.Chance(0.75))
                {
                    report.selection = Selection.Substitute;
                    if (p.position == Position.GK)
                    {
                        // A substitute keeper only comes on if the starter gets hurt; usually an unused sub
                        if (rng.Chance(0.06))
                        {
                            onMinute = rng.Range(20, 86);
                            minutes = 90 - onMinute;
                        }
                        else onMinute = 91;
                    }
                    else
                    {
                        minutes = rng.Range(8, 36);
                        onMinute = 90 - minutes;
                    }
                    offMinute = 90;
                }
                else report.selection = Selection.NotSelected;
            }

            // ---- Team result ----
            float hs = TeamLevel(homeId), aws = TeamLevel(awayId);
            if (minutes > 0)
            {
                float boost = (ovr - myLevel) * 0.12f * minutes / 90f;
                if (home) hs += boost; else aws += boost;
            }
            SimScore(hs, aws, out homeGoals, out awayGoals);
            report.homeGoals = homeGoals;
            report.awayGoals = awayGoals;
            int forGoals = home ? homeGoals : awayGoals;
            int against = home ? awayGoals : homeGoals;

            // ---- Player contribution and feed ----
            float quality = Math.Max(0.4f, Math.Min(1.45f, 1f + (ovr - myLevel) * 0.04f));
            var events = new List<KeyValuePair<int, string>>();
            var goalLog = new List<GoalMoment>();
            string mine = TeamName(mySide);
            string opp = TeamName(home ? awayId : homeId);

            for (int i = 0; i < forGoals; i++)
            {
                int minute = rng.Range(1, 91);
                bool onPitch = minutes > 0 && minute >= onMinute && minute <= offMinute;
                string text = null;
                int who = 0;
                if (onPitch && rng.Chance(Ratings.GoalShare(p.position) * quality))
                {
                    report.goals++;
                    text = $"GOAL! {mine}. YOU SCORE!";
                    who = 1;
                }
                else if (onPitch && rng.Chance(Ratings.AssistShare(p.position) * quality))
                {
                    report.assists++;
                    text = $"GOAL! {mine}. Your assist!";
                    who = 2;
                }
                string scorer = who == 0 ? ScorerName(mySide) : null;
                if (who == 0) text = scorer == null ? $"Goal, {mine}." : $"Goal, {mine} ({scorer}).";
                events.Add(new KeyValuePair<int, string>(minute, text));
                goalLog.Add(new GoalMoment { minute = minute, forUs = true, who = who, scorer = scorer });
            }
            for (int i = 0; i < against; i++)
            {
                int minute = rng.Range(1, 91);
                string scorer = ScorerName(home ? awayId : homeId);
                events.Add(new KeyValuePair<int, string>(minute, scorer == null ? $"Goal, {opp}." : $"Goal, {opp} ({scorer})."));
                goalLog.Add(new GoalMoment { minute = minute, forUs = false, scorer = scorer });
            }

            if (report.selection == Selection.Substitute) events.Add(new KeyValuePair<int, string>(onMinute, "You come off the bench."));
            if (report.selection == Selection.Starter && minutes < 90) events.Add(new KeyValuePair<int, string>(offMinute, "You are substituted."));

            events.Sort((a, b) => a.Key.CompareTo(b.Key));
            report.feed.Add(report.selection == Selection.Starter ? "Kick-off. You're in the starting XI." : "Kick-off.");
            int h = 0, a = 0;
            foreach (var e in events)
            {
                if (e.Value.StartsWith("GOAL! " + mine) || e.Value.StartsWith("Goal, " + mine)) { if (home) h++; else a++; }
                else if (e.Value.StartsWith("Goal, " + opp)) { if (home) a++; else h++; }
                bool isGoal = e.Value.StartsWith("GOAL") || e.Value.StartsWith("Goal");
                report.feed.Add(isGoal ? $"{e.Key}'  {e.Value}  ({h}-{a})" : $"{e.Key}'  {e.Value}");
            }
            report.feed.Add($"Full time: {TeamName(homeId)} {report.homeGoals}-{report.awayGoals} {TeamName(awayId)}");

            // ---- Rating ----
            report.minutes = minutes;
            if (minutes > 0)
            {
                double r = 6.3 + 1.0 * report.goals + 0.7 * report.assists + (ovr - myLevel) * 0.03 + rng.Normal() * 0.45;
                r += forGoals > against ? 0.35 : forGoals < against ? -0.3 : 0;
                if (Ratings.IsDefensive(p.position))
                {
                    bool gk = p.position == Position.GK;
                    if (against == 0) r += gk ? 0.8 : 0.6;
                    else r -= (gk ? 0.3 : 0.2) * Math.Min(against, 4);
                }
                if (report.selection == Selection.Substitute) r = 6.2 + (r - 6.2) * 0.6;
                r = Math.Max(3.5, Math.Min(10.0, r));
                report.rating = (float)Math.Round(r, 1);
                report.manOfTheMatch = report.rating >= 8.3 || (report.rating >= 7.6 && rng.Chance(0.35));
            }

            int injuryBefore = p.injuryWeeks;
            ApplyMatchToPlayer(report, forGoals, against);
            report.summary = BuildSummary(report, forGoals, against);
            report.onMinute = onMinute;
            report.offMinute = offMinute;
            BuildTicks(report, home, goalLog, injuryBefore == 0 && p.injuryWeeks > 0);
        }

        void ApplyMatchToPlayer(MatchReport m, int forGoals, int against)
        {
            var p = S.player;
            var st = S.season;
            if (m.minutes > 0 && m.international)
            {
                // Caps and international goals; club season stats are left alone
                Intl.caps++;
                Intl.goals += m.goals;
            }
            else if (m.minutes > 0)
            {
                st.appearances++;
                if (m.selection == Selection.Starter) st.starts++;
                st.minutes += m.minutes;
                st.goals += m.goals;
                if (!m.cup) st.leagueGoals += m.goals;
                st.assists += m.assists;
                st.ratingSum += m.rating;
                if (m.manOfTheMatch) st.motm++;
                if (m.selection == Selection.Starter && against == 0 && Ratings.IsDefensive(p.position)) st.cleanSheets++;
            }
            if (m.minutes > 0)
            {

                p.form = p.form * 0.65f + m.rating * 0.35f;
                int morale = 1;
                if (m.rating >= 7.5f) morale += 3;
                if (m.rating < 5.8f) morale -= 3;
                morale += forGoals > against ? 1 : forGoals < against ? -1 : 0;
                p.morale = Clamp(p.morale + morale, 0, 100);
                p.fitness = Clamp(p.fitness - (int)Math.Round(20.0 * m.minutes / 90.0), 0, 100);

                double w = (m.international ? 1.0 : CompetitionWeight()) * weightMultiplier;
                double repDelta = (m.rating - 6.6) * w + m.goals * 0.3 * w;
                p.reputation = Clamp(p.reputation + ProbRound(repDelta), 0, 100);

                float mult = GrowthMultiplier();
                foreach (var stat in Ratings.RelevantStats(p.position))
                    AddProgress(stat, 0.035f * m.minutes / 90f * mult);

                double injuryChance = 0.01 + Math.Max(0, 55 - p.fitness) * 0.0015;
                if (rng.Chance(injuryChance))
                {
                    int weeks = rng.Range(1, 7);
                    p.injuryWeeks = weeks;
                    AddNews($"Injury: {p.name} will miss around {weeks} week(s).");
                }
            }
            else
            {
                p.form += (6.2f - p.form) * 0.1f;
                if (m.selection == Selection.NotSelected) p.morale = Clamp(p.morale - 3, 0, 100);
            }
            if (m.minutes > 0) CheckMilestones(m);
        }

        string BuildSummary(MatchReport m, int forGoals, int against)
        {
            string result = forGoals > against ? "Win" : forGoals < against ? "Defeat" : "Draw";
            switch (m.selection)
            {
                case Selection.Injured: return $"{result}. You missed the game through injury.";
                case Selection.NotSelected: return $"{result}. You weren't selected this week.";
                case Selection.Substitute when m.minutes == 0: return $"{result}. You were an unused substitute.";
                default:
                    var bits = new List<string> { $"{result}. You played {m.minutes} minutes, rated {m.rating:0.0}." };
                    if (m.goals > 0) bits.Add(m.goals == 1 ? "You scored." : $"You scored {m.goals}!");
                    if (m.assists > 0) bits.Add(m.assists == 1 ? "You got an assist." : $"You got {m.assists} assists.");
                    if (m.manOfTheMatch) bits.Add("Player of the match!");
                    return string.Join(" ", bits);
            }
        }

        // =====================================================================
        // Season end and decisions
        // =====================================================================

        void EndSeason()
        {
            if (IsManager) { ManagerEndSeason(); return; }
            var p = S.player;
            S.offers.Clear();
            S.reviewNotes.Clear();
            S.mustChooseOffer = false;

            int pos = LeaguePosition();
            var rec = new SeasonRecord
            {
                seasonYear = S.seasonYear,
                age = p.age,
                clubId = S.clubId,
                onLoan = !string.IsNullOrEmpty(S.parentClubId),
                competition = S.competitionName,
                appearances = S.season.appearances,
                goals = S.season.goals,
                assists = S.season.assists,
                averageRating = S.season.AverageRating,
                overallStart = S.seasonStartOverall,
                overallEnd = Overall,
                leaguePosition = pos,
                youth = S.status == CareerStatus.Academy,
            };
            S.history.Add(rec);

            S.reviewNotes.Add($"{TeamName(S.clubId)} finished {Ordinal(pos)} in the {S.competitionName}.");
            S.reviewNotes.Add(rec.appearances > 0
                ? $"You made {rec.appearances} appearances ({S.season.starts} starts): {rec.goals} goals, {rec.assists} assists, average rating {rec.averageRating:0.00}."
                : "You didn't make a single appearance this season.");
            int delta = rec.overallEnd - rec.overallStart;
            S.reviewNotes.Add($"Overall rating: {rec.overallStart} -> {rec.overallEnd} ({Signed(delta)}).");

            // Cups and silverware
            FinishCups();
            foreach (var line in CupStatusLines()) S.reviewNotes.Add(line);
            if (pos == 1)
            {
                bool pro = S.status == CareerStatus.Professional;
                AwardTrophy(pro ? S.competitionName : $"{S.competitionName} (youth)", pro ? "league" : "youth", pro ? Db.LeagueInfo(S.competitionKey)?.trophy : null);
                S.reviewNotes.Add($"Champions! {TeamName(S.clubId)} win the {S.competitionName}.");
            }
            SeasonAwardsCheck();
            int wonThisSeason = S.trophies.Count(t => t.seasonYear == S.seasonYear);
            if (wonThisSeason > 0)
                S.reviewNotes.Add($"Trophies this season: {string.Join(", ", S.trophies.Where(t => t.seasonYear == S.seasonYear).Select(t => t.name))}.");

            // Capture before memberships, age and club change
            float levelThisSeason = TeamLevel(S.clubId);
            int startsThisSeason = S.season.starts;
            int roundsThisSeason = S.calendar.Count(s => !s.international);   // club weeks

            UpdateLeagueMemberships();
            p.age++;
            ApplyAgeing();

            if (!string.IsNullOrEmpty(S.parentClubId))
            {
                S.reviewNotes.Add($"Your loan at {ClubName(S.clubId)} has ended. You return to {ClubName(S.parentClubId)}.");
                S.clubId = S.parentClubId;
                S.parentClubId = null;
            }

            if (S.status == CareerStatus.Academy) AcademyDecisions(rec, levelThisSeason, roundsThisSeason);
            else ProDecisions(rec, startsThisSeason, roundsThisSeason);
            AgentDealAtSeasonEnd();

            S.phase = Phase.SeasonReview;
        }

        void AcademyDecisions(SeasonRecord rec, float level, int rounds)
        {
            var p = S.player;
            var club = Club;
            int ovr = Overall;
            float gap = ovr - level;
            bool lowApps = rec.appearances < rounds * 0.3f;
            bool under = (lowApps || rec.averageRating < 6.3f) && gap < -1.5f;

            if (under)
            {
                Release($"{club.name} have decided to release you. Your development has stalled and they don't see a future for you there.");
                return;
            }

            if (p.age >= 21)
            {
                S.mustChooseOffer = true;
                if (ovr >= club.strength - 12)
                {
                    S.reviewNotes.Add("Your development contract is up. The club offers you a professional deal.");
                    S.offers.Add(MakeProOffer(club.id, OfferType.ProContract, 3));
                }
                else
                {
                    Release($"You're 21 and {club.name} don't think you're ready for their first team. Time to find a professional club.");
                    return;
                }
            }
            else if (p.age == 18)
            {
                S.mustChooseOffer = true;
                if (ovr >= club.strength - 14)
                {
                    S.reviewNotes.Add("Your scholarship is complete, and the club offers you a professional contract with the first-team squad!");
                    S.offers.Add(MakeProOffer(club.id, OfferType.ProContract, 3));
                }
                if (gap >= -2f)
                {
                    S.reviewNotes.Add($"The club wants to keep you in the development squad ({PathwayLeague.league.reserveLeagueName}) on a development contract.");
                    S.offers.Add(MakeDevOffer(club.id, OfferType.DevelopmentContract));
                }
                if (S.offers.Count == 0)
                {
                    Release($"Your scholarship is over and {club.name} won't be offering you a contract.");
                    return;
                }
            }
            else if (p.age >= 19 && ovr >= club.strength - 10)
            {
                S.reviewNotes.Add("The manager has been impressed. You're offered a first-team contract.");
                S.offers.Add(MakeProOffer(club.id, OfferType.ProContract, 3));
            }

            // Poaching: other academies (or senior clubs for 18+) come calling
            if (rec.averageRating >= 6.9f && !lowApps)
            {
                var targets = AcademyClubs()
                    .Where(c => c.id != club.id && c.academy >= club.academy - 2)
                    .ToList();
                rng.Shuffle(targets);
                double chance = Math.Min(0.85, (rec.averageRating - 6.6) * 0.8);
                int made = 0;
                foreach (var t in targets)
                {
                    if (made >= 2) break;
                    if (!rng.Chance(chance)) continue;
                    made++;
                    if (p.age >= 18 && ovr >= t.strength - 14) S.offers.Add(MakeProOffer(t.id, OfferType.Transfer, 3, $"{t.name} want to sign you on a professional contract."));
                    else S.offers.Add(MakeAcademyMove(t.id, $"{t.name} want to poach you for their academy."));
                }
                if (made > 0) S.reviewNotes.Add("Your performances have caught the eye of other clubs.");
            }
        }

        void ProDecisions(SeasonRecord rec, int starts, int rounds)
        {
            var p = S.player;
            var club = Club;
            int ovr = Overall;
            float startShare = rounds > 0 ? (float)starts / rounds : 0f;

            if (p.age >= 39 || (p.age >= 34 && ovr < 68) || (p.age >= 36 && ovr < club.strength - 6))
            {
                S.reviewNotes.Add("Your body is telling you it's time. No club is willing to offer you another contract.");
                S.offers.Add(new Offer { type = OfferType.Retire, headline = "Retire", detail = "Hang up your boots." });
                S.mustChooseOffer = true;
                return;
            }

            bool expiring = S.contract.endYear <= S.seasonYear;
            if (expiring)
            {
                S.mustChooseOffer = true;
                if (ovr >= club.strength - 8 && p.age < 36)
                {
                    S.reviewNotes.Add("Your contract has expired. The club wants to renew.");
                    int years = p.age >= 32 ? 1 : p.age >= 29 ? 2 : 3;
                    S.offers.Add(MakeProOffer(club.id, OfferType.Renewal, years));
                }
                else S.reviewNotes.Add("Your contract has expired and the club won't be renewing it. You're a free agent.");
            }

            int wanted = expiring ? 3 : (rec.averageRating >= 7.0f ? 2 : rec.averageRating >= 6.6f ? 1 : 0) + (startShare < 0.3f ? 1 : 0);
            if (wanted > 0)
            {
                var targets = TransferTargets(ClubsInPlay, club.id, ovr, p.reputation).ToList();
                rng.Shuffle(targets);
                foreach (var t in targets.Take(wanted))
                {
                    int years = p.age >= 32 ? 1 : p.age >= 29 ? 2 : rng.Range(3, 6);
                    S.offers.Add(MakeProOffer(t.id, OfferType.Transfer, years, $"{t.name} want to sign you."));
                }
            }

            if (!expiring && startShare < 0.35f && p.age <= 23)
            {
                var loanClubs = ClubsInPlay.Where(c => c.id != club.id && c.strength >= ovr - 7 && c.strength <= ovr - 1).ToList();
                rng.Shuffle(loanClubs);
                foreach (var t in loanClubs.Take(2))
                {
                    S.offers.Add(new Offer
                    {
                        type = OfferType.Loan,
                        clubId = t.id,
                        role = RoleFor(ovr, t.strength),
                        headline = $"Season-long loan to {t.name}",
                        detail = $"Get regular football in the {LeagueNameOf(t.id)}. Your {club.shortName} contract stays in place.",
                    });
                }
                if (loanClubs.Count > 0) S.reviewNotes.Add("You barely played. Some clubs want you on loan.");
            }

            if (S.mustChooseOffer && S.offers.Count(o => o.type != OfferType.Retire) == 0)
            {
                foreach (var t in ClubsInPlay.Where(c => c.id != club.id).OrderBy(c => c.strength).Take(3))
                    S.offers.Add(MakeProOffer(t.id, OfferType.Transfer, 1, $"{t.name} offer you a one-year deal."));
            }

            if (p.age >= 32) S.offers.Add(new Offer { type = OfferType.Retire, headline = "Retire", detail = "End your career on your own terms." });
        }

        /// <summary>Clubs that would bid for a professional: roughly your level, and not too famous for you.</summary>
        public static IEnumerable<ClubData> TransferTargets(IEnumerable<ClubData> clubs, string currentClubId, int ovr, int reputation)
        {
            var list = clubs as IList<ClubData> ?? clubs.ToList();
            int best = list.Count > 0 ? list.Max(c => c.strength) : 0;
            // Once you're better than the clubs, the strongest ones are your level: never ask for a club that doesn't exist.
            int lower = Math.Min(ovr - 5, best - 6);
            // Ability speaks for itself: an elite player is known to the big clubs even before the headlines catch up.
            int standing = Math.Max(reputation, (ovr - 60) * 2);
            return list.Where(c => c.id != currentClubId && c.strength >= lower && c.strength <= ovr + 3 && c.reputation <= standing + 45);
        }

        void Release(string reason)
        {
            var p = S.player;
            int ovr = Overall;
            S.reviewNotes.Add(reason);
            S.mustChooseOffer = true;
            S.offers.Clear();

            if (p.age <= 19)
            {
                bool youth = p.age <= 17;
                var academies = AcademyClubs()
                    .Where(c => c.id != S.clubId && (youth ? 44f : 52f) + c.academy * 0.14f <= ovr + 2)
                    .ToList();
                rng.Shuffle(academies);
                var picks = academies.Take(4).ToList();
                if (picks.Count == 0)
                    picks = AcademyClubs().Where(c => c.id != S.clubId).OrderBy(c => c.academy).Take(3).ToList();
                foreach (var c in picks) S.offers.Add(MakeAcademyMove(c.id, $"{c.name} offer you a place in their academy."));
            }

            if (p.age >= 18)
            {
                var pros = ClubsInPlay.Where(c => c.id != S.clubId && c.strength <= ovr + 6).ToList();
                rng.Shuffle(pros);
                var picks = pros.Take(3).ToList();
                if (picks.Count == 0) picks = ClubsInPlay.Where(c => c.id != S.clubId).OrderBy(c => c.strength).Take(2).ToList();
                foreach (var c in picks) S.offers.Add(MakeProOffer(c.id, OfferType.Transfer, 2, $"{c.name} offer you a professional contract."));
            }
        }

        /// <summary>Accept an end-of-season offer and start the next season.</summary>
        public void AcceptOffer(int index)
        {
            if (S.phase != Phase.SeasonReview || index < 0 || index >= S.offers.Count) return;
            var o = S.offers[index];
            if (IsManager) { ManagerAcceptOffer(o); return; }
            int nextYear = S.seasonYear + 1;
            var p = S.player;

            switch (o.type)
            {
                case OfferType.Retire:
                    S.status = CareerStatus.Retired;
                    S.phase = Phase.Retired;
                    AddNews($"{p.name} retires at the age of {p.age}.");
                    return;
                case OfferType.AcademyMove:
                case OfferType.DevelopmentContract:
                    S.status = CareerStatus.Academy;
                    S.clubId = o.clubId;
                    S.parentClubId = null;
                    S.contract = new Contract { clubId = o.clubId, kind = o.kind, role = o.role, wage = o.wage, endYear = nextYear + o.years - 1 };
                    AddNews(o.type == OfferType.AcademyMove ? $"{p.name} joins the {Db.Club(o.clubId).name} academy." : $"{p.name} signs a development contract.");
                    break;
                case OfferType.Loan:
                    S.parentClubId = S.clubId;
                    S.clubId = o.clubId;
                    AddNews($"{p.name} joins {Db.Club(o.clubId).name} on a season-long loan.");
                    break;
                default:
                    S.status = CareerStatus.Professional;
                    S.clubId = o.clubId;
                    S.parentClubId = null;
                    S.contract = new Contract { clubId = o.clubId, kind = "Professional", role = o.role, wage = o.wage, endYear = nextYear + o.years - 1 };
                    AddNews($"{p.name} signs for {Db.Club(o.clubId).name} until {S.contract.endYear + 1}.");
                    break;
            }
            StartNextSeason();
        }

        /// <summary>Turn down all offers and stay. Only allowed when the player still has a club.</summary>
        public bool StayPut()
        {
            if (S.phase != Phase.SeasonReview || S.mustChooseOffer) return false;
            if (IsManager) return ManagerStay();
            StartNextSeason();
            return true;
        }

        /// <summary>After the season review: this summer's tournament first (if you're in it), then the new season.</summary>
        void StartNextSeason()
        {
            if (TryStartSummerTournament()) return;   // the season begins when the tournament ends
            BeginNextSeason();
        }

        void BeginNextSeason()
        {
            S.seasonYear++;
            EnterSeasonYear();
            PeopleNewSeason();
            SetupSeason();
            AddNews($"The {SeasonLabel} season begins. {TeamName(S.clubId)} play in the {S.competitionName}.");
        }

        // =====================================================================
        // Internals
        // =====================================================================

        void SetupSeason()
        {
            var p = S.player;
            if (S.status == CareerStatus.Academy)
            {
                var top = PathwayLeague.league;
                bool youth = p.age <= 17;
                S.competitionKey = youth ? "youth" : "reserve";
                S.competitionName = youth ? top.youthLeagueName : top.reserveLeagueName;
                var members = new List<string>(Membership(top.id).clubIds);
                if (!members.Contains(S.clubId)) members.Add(S.clubId);
                S.competitionClubs = members;
            }
            else
            {
                var m = MembershipOfClub(S.clubId);
                S.competitionKey = m.leagueId;
                S.competitionName = Db.LeagueInfo(m.leagueId)?.name ?? m.leagueId;
                S.competitionClubs = new List<string>(m.clubIds);
            }

            int cap = Db.LeagueInfo(S.status == CareerStatus.Academy ? PathwayLeague.league.id : S.competitionKey)?.maxRounds ?? 0;
            BuildFixtures(cap);
            S.table = S.competitionClubs.Select(id => new TableRow { clubId = id }).ToList();
            S.week = 0;
            S.season = new SeasonStats();
            S.seasonStartOverall = Overall;
            S.agentAsked = new List<string>();
            S.phase = Phase.Training;
            S.lastTraining = new TrainingReport();
            S.lastMatch = new MatchReport();
            S.lastEventTitle = null;
            S.lastEventResult = null;
            S.offers.Clear();
            S.reviewNotes.Clear();
            S.mustChooseOffer = false;
            S.pendingEventId = null;

            SetupCups();
            BuildCalendar();
            AdvanceCalendar();
        }

        // ------------------------------------------------------------------ cups

        float Strength(string clubId) => Db.Club(clubId)?.strength ?? 60;

        void SetupCups()
        {
            S.cups = new List<CupRun>();
            foreach (var def in Db.Cups)
            {
                if (!def.ActiveIn(S.seasonYear)) continue;
                var entrants = new List<string>();
                foreach (var lid in def.leagueIds) entrants.AddRange(Membership(lid).clubIds);
                foreach (var q in def.qualifiers) entrants.AddRange(QualifiedClubs(q.leagueId, q.spots));
                entrants = entrants.Distinct().ToList();
                if (entrants.Count < 2) continue;
                int rounds = 0;
                for (int size = 1; size < entrants.Count; size *= 2) rounds++;
                S.cups.Add(new CupRun
                {
                    cupId = def.id,
                    name = def.NameIn(S.seasonYear),
                    alive = entrants,
                    totalRounds = rounds,
                    playerClubEntered = S.status == CareerStatus.Professional && entrants.Contains(S.clubId),
                });
            }
        }

        /// <summary>Top finishers of a league last season; in the first season, the strongest clubs.</summary>
        List<string> QualifiedClubs(string leagueId, int spots)
        {
            var members = Membership(leagueId).clubIds;
            var last = S.lastStandings.FirstOrDefault(l => l.leagueId == leagueId);
            var order = last != null && last.clubIds.Count > 0
                ? last.clubIds.Where(members.Contains).ToList()
                : members.OrderByDescending(Strength).ToList();
            return order.Take(spots).ToList();
        }

        /// <summary>League rounds, with the rounds of every cup the player's club entered spread through the season.</summary>
        void BuildCalendar()
        {
            int leagueRounds = S.fixtures.Count > 0 ? S.fixtures.Max(f => f.round) + 1 : 0;
            var cupSlots = new List<KeyValuePair<float, CalendarSlot>>();
            foreach (var run in S.cups.Where(c => c.playerClubEntered))
            {
                var def = Db.Cup(run.cupId);
                for (int k = 0; k < run.totalRounds; k++)
                {
                    float frac = run.totalRounds == 1 ? def.endFraction
                        : def.startFraction + (def.endFraction - def.startFraction) * k / (run.totalRounds - 1);
                    cupSlots.Add(new KeyValuePair<float, CalendarSlot>(frac * leagueRounds + k * 0.001f, new CalendarSlot { cup = true, cupId = run.cupId }));
                }
            }
            foreach (var frac in Db.InternationalWeeks)
                cupSlots.Add(new KeyValuePair<float, CalendarSlot>(frac * leagueRounds + 0.0005f, new CalendarSlot { international = true }));
            cupSlots.Sort((a, b) => a.Key.CompareTo(b.Key));

            S.calendar = new List<CalendarSlot>();
            int next = 0;
            for (int r = 0; r < leagueRounds; r++)
            {
                S.calendar.Add(new CalendarSlot { leagueRound = r });
                while (next < cupSlots.Count && (cupSlots[next].Key < r + 1 || r == leagueRounds - 1))
                    S.calendar.Add(cupSlots[next++].Value);
            }
            S.rounds = S.calendar.Count;
        }

        /// <summary>Skips (and simulates) cup weeks the player's club isn't playing in.</summary>
        void AdvanceCalendar()
        {
            while (S.week < S.calendar.Count)
            {
                var slot = S.calendar[S.week];
                if (slot.international)
                {
                    if (!string.IsNullOrEmpty(slot.intlHome) || ArriveAtInternationalBreak(slot)) return;
                    S.week++;
                    continue;
                }
                if (!slot.cup) return;
                var run = CupRunOf(slot.cupId);
                if (run == null || !string.IsNullOrEmpty(run.winner)) { S.week++; continue; }
                if (run.ties.Count == 0) DrawCupRound(run);
                if (run.ties.Any(t => t.home == S.clubId || t.away == S.clubId)) return;
                PlayCupRound(run, null);
                S.week++;
            }
        }

        void DrawCupRound(CupRun run)
        {
            int n = run.alive.Count;
            if (n < 2) return;
            int pow = 1;
            while (pow * 2 <= n) pow *= 2;
            List<string> playing;
            if (pow == n)
            {
                playing = new List<string>(run.alive);
                run.roundName = n == 2 ? "Final" : n == 4 ? "Semi-finals" : n == 8 ? "Quarter-finals" : $"Round of {n}";
            }
            else
            {
                // Weakest clubs play a preliminary round to get down to a power of two
                playing = run.alive.OrderBy(Strength).Take(2 * (n - pow)).ToList();
                run.roundName = "Preliminary round";
            }
            rng.Shuffle(playing);
            run.ties = new List<CupTie>();
            for (int i = 0; i + 1 < playing.Count; i += 2)
                run.ties.Add(new CupTie { home = playing[i], away = playing[i + 1] });
        }

        /// <summary>Plays the current round. If report is given, the player's own tie is played in full.</summary>
        void PlayCupRound(CupRun run, MatchReport report)
        {
            if (run.ties.Count == 0) DrawCupRound(run);
            CupTie mine = null;
            foreach (var tie in run.ties)
            {
                bool own = report != null && (tie.home == S.clubId || tie.away == S.clubId);
                if (own)
                {
                    mine = tie;
                    PlayOwnMatch(tie.home, tie.away, report, out tie.homeGoals, out tie.awayGoals);
                }
                else SimScore(Strength(tie.home), Strength(tie.away), out tie.homeGoals, out tie.awayGoals);

                if (tie.homeGoals == tie.awayGoals)
                {
                    tie.penalties = true;
                    double pHome = 0.5 + (Strength(tie.home) - Strength(tie.away)) * 0.01;
                    tie.winner = rng.Chance(pHome) ? tie.home : tie.away;
                }
                else tie.winner = tie.homeGoals > tie.awayGoals ? tie.home : tie.away;
                tie.played = true;
                run.alive.Remove(tie.winner == tie.home ? tie.away : tie.home);
            }
            run.roundsPlayed++;
            string roundName = run.roundName;

            if (mine != null)
            {
                bool through = mine.winner == S.clubId;
                if (mine.penalties)
                {
                    report.penalties = true;
                    report.penaltiesWon = through;
                    int a = rng.Range(3, 6), b = a - 1 - (rng.Chance(0.3) ? 1 : 0);
                    report.feed.Add(through ? $"Penalties: {TeamName(S.clubId)} win {a}-{Math.Max(0, b)}!" : $"Penalties: {TeamName(S.clubId)} lose {Math.Max(0, b)}-{a}.");
                    AddPenaltyTick(report, through, a, Math.Max(0, b));
                    report.summary += through ? " Through on penalties!" : " Out on penalties.";
                }
                if (!through)
                {
                    run.playerExit = roundName;
                    AddNews($"{ClubName(S.clubId)} are knocked out of the {run.name} in the {roundName}.");
                }
                else if (run.alive.Count > 1) AddNews($"{ClubName(S.clubId)} are through in the {run.name}.");
            }

            run.ties = new List<CupTie>();
            if (run.alive.Count == 1)
            {
                run.winner = run.alive[0];
                run.roundName = null;
                AddNews($"{Db.Club(run.winner)?.name ?? run.winner} win the {run.name}.");
                if (run.winner == S.clubId && run.playerClubEntered && S.status == CareerStatus.Professional)
                {
                    var def = Db.Cup(run.cupId);
                    AwardTrophy(run.name, def != null && def.Continental ? "continental" : "cup", def?.trophy);
                }
            }
        }

        /// <summary>Plays out any cup that hasn't finished (cups the player isn't involved in).</summary>
        void FinishCups()
        {
            foreach (var run in S.cups)
            {
                int guard = 0;
                while (string.IsNullOrEmpty(run.winner) && run.alive.Count > 1 && guard++ < 20)
                    PlayCupRound(run, null);
            }
        }

        /// <summary>Golden Boot (league top scorer) and Ballon d'Or (best player), professionals only.</summary>
        void SeasonAwardsCheck()
        {
            if (IsManager) return;
            if (S.status != CareerStatus.Professional) return;
            var p = S.player;
            var st = S.season;
            bool ballonDorEligible = BallonDorEligible();
            var league = Db.LeagueInfo(S.competitionKey);
            if (league != null && rng.Chance(SeasonAwards.GoldenBootChance(st.leagueGoals, S.fixtures.Count > 0 ? S.fixtures.Max(f => f.round) + 1 : S.rounds)))
            {
                AwardTrophy($"{league.name} {SeasonAwards.GoldenBoot}", "award", "GoldenBoot");
                S.reviewNotes.Add($"Golden Boot! Your {st.leagueGoals} league goals make you the {league.name}'s top scorer.");
            }
            var mine = S.trophies.Where(t => t.seasonYear == S.seasonYear).ToList();
            var inputs = new AwardInputs
            {
                overall = Overall,
                reputation = p.reputation,
                appearances = st.appearances,
                goals = st.goals,
                assists = st.assists,
                averageRating = st.AverageRating,
                eliteLeague = SeasonAwards.IsEliteLeague(Db, S.competitionKey),
                wonLeague = mine.Any(t => t.kind == "league"),
                wonChampionsLeague = mine.Any(t => t.icon == "UCL"),
                wonWorldCup = S.trophies.Any(t => t.kind == "international" && t.seasonYear == S.seasonYear - 1 && t.icon == "WorldCup"),
                wonContinental = S.trophies.Any(t => t.kind == "international" && t.seasonYear == S.seasonYear - 1 && t.icon != "WorldCup"),
            };
            if (ballonDorEligible && rng.Chance(SeasonAwards.BallonDorChance(inputs)))
            {
                AwardTrophy(SeasonAwards.BallonDor, "award", "BallonDor");
                p.reputation = Clamp(p.reputation + 5, 0, 100);
                S.reviewNotes.Add($"Ballon d'Or! {p.name} is named the best player in the world.");
                AddNews($"{p.name} wins the Ballon d'Or.");
            }
        }

        void AwardTrophy(string name, string kind, string icon)
        {
            S.trophies.Add(new TrophyRecord { name = name, kind = kind, icon = string.IsNullOrEmpty(icon) ? "Medal" : icon, clubId = S.clubId, seasonYear = S.seasonYear });
            if (kind != "youth") Milestone("trophy:first", $"First senior trophy: the {name}.");
        }

        /// <summary>Every trophy that can be won with the current data: top-division titles and cups. Name and icon.</summary>
        public List<KeyValuePair<string, string>> WinnableTrophies()
        {
            var list = new List<KeyValuePair<string, string>>();
            foreach (var l in Db.Leagues.Select(f => f.league).Where(l => l.tier == 1))
                list.Add(new KeyValuePair<string, string>(l.name, string.IsNullOrEmpty(l.trophy) ? "Medal" : l.trophy));
            foreach (var c in Db.Cups)
                list.Add(new KeyValuePair<string, string>(c.name, string.IsNullOrEmpty(c.trophy) ? "Medal" : c.trophy));
            list.Add(new KeyValuePair<string, string>(SeasonAwards.GoldenBoot, "GoldenBoot"));
            list.Add(new KeyValuePair<string, string>(SeasonAwards.BallonDor, "BallonDor"));
            var conf = NationOf(MyNationTeam)?.confederation;
            foreach (var t in Db.Tournaments.Where(t => t.trophy == "WorldCup" || t.id == "world-cup" || (conf != null && t.confederations.Contains(conf))))
                if (!list.Any(x => x.Key == t.name))
                    list.Add(new KeyValuePair<string, string>(t.name, string.IsNullOrEmpty(t.trophy) ? "Medal" : t.trophy));
            return list;
        }

        void BuildFixtures(int maxRounds = 0)
        {
            var teams = new List<string>(S.competitionClubs);
            rng.Shuffle(teams);
            if (teams.Count % 2 == 1) teams.Add(null);
            int n = teams.Count, half = n / 2;
            var first = new List<Fixture>();
            for (int r = 0; r < n - 1; r++)
            {
                for (int i = 0; i < half; i++)
                {
                    string a = teams[i], b = teams[n - 1 - i];
                    if (a == null || b == null) continue;
                    bool aHome = (r + i) % 2 == 0;
                    first.Add(new Fixture { round = r, home = aHome ? a : b, away = aHome ? b : a });
                }
                var last = teams[n - 1];
                teams.RemoveAt(n - 1);
                teams.Insert(1, last);
            }
            S.fixtures = new List<Fixture>(first);
            foreach (var f in first)
                S.fixtures.Add(new Fixture { round = f.round + n - 1, home = f.away, away = f.home });
            S.rounds = 2 * (n - 1);
            if (maxRounds > 0 && maxRounds < S.rounds)
            {
                // A long league (MLS) plays a single round robin plus part of the return fixtures.
                S.fixtures.RemoveAll(f => f.round >= maxRounds);
                S.rounds = maxRounds;
            }
        }

        void SimScore(float home, float away, out int hg, out int ag)
        {
            double homeBase = neutralVenue ? 1.26 : 1.40, awayBase = neutralVenue ? 1.26 : 1.12;   // tournaments: no home side
            double lh = Math.Max(0.15, Math.Min(4.5, homeBase * Math.Exp((home - away) / 11.0)));
            double la = Math.Max(0.15, Math.Min(4.5, awayBase * Math.Exp((away - home) / 11.0)));
            hg = rng.Poisson(lh);
            ag = rng.Poisson(la);
        }

        void ApplyResult(Fixture f)
        {
            var h = S.table.FirstOrDefault(r => r.clubId == f.home);
            var a = S.table.FirstOrDefault(r => r.clubId == f.away);
            if (h == null || a == null) return;
            h.played++; a.played++;
            h.goalsFor += f.homeGoals; h.goalsAgainst += f.awayGoals;
            a.goalsFor += f.awayGoals; a.goalsAgainst += f.homeGoals;
            if (f.homeGoals > f.awayGoals) { h.won++; a.lost++; h.points += 3; }
            else if (f.homeGoals < f.awayGoals) { a.won++; h.lost++; a.points += 3; }
            else { h.drawn++; a.drawn++; h.points++; a.points++; }
        }

        void UpdateLeagueMemberships()
        {
            // Final order of every league (stored for next season's continental places)
            var rankings = new Dictionary<string, List<string>>();
            foreach (var l in Db.Leagues) rankings[l.league.id] = FinalRanking(Membership(l.league.id));
            S.lastStandings = rankings.Select(kv => new LeagueMembership { leagueId = kv.Key, clubIds = new List<string>(kv.Value) }).ToList();

            foreach (var country in Db.Leagues.Select(l => l.league.country).Distinct().ToList())
            {
                var tiers = Db.CountryLadder(country);
                for (int i = 0; i + 1 < tiers.Count; i++)
                    SwapDivisions(tiers[i], tiers[i + 1], rankings);
            }
        }

        void SwapDivisions(LeagueInfo upperInfo, LeagueInfo lowerInfo, Dictionary<string, List<string>> rankings)
        {
            {
                int n = Math.Min(upperInfo.relegationSpots, lowerInfo.promotionSpots);
                if (n <= 0) return;
                var upper = Membership(upperInfo.id);
                var lower = Membership(lowerInfo.id);
                var upperRank = rankings[upperInfo.id];
                var lowerRank = rankings[lowerInfo.id];
                var down = upperRank.Skip(upperRank.Count - n).ToList();
                var up = lowerRank.Take(n).ToList();
                foreach (var c in down) { upper.clubIds.Remove(c); lower.clubIds.Add(c); }
                foreach (var c in up) { lower.clubIds.Remove(c); upper.clubIds.Add(c); }

                AddNews($"Promoted to the {upperInfo.name}: {string.Join(", ", up.Select(ClubName))}.");
                AddNews($"Relegated to the {lowerInfo.name}: {string.Join(", ", down.Select(ClubName))}.");
                string myClub = string.IsNullOrEmpty(S.parentClubId) ? S.clubId : S.parentClubId;
                if (up.Contains(myClub)) S.reviewNotes.Add($"{ClubName(myClub)} have been promoted to the {upperInfo.name}!");
                if (down.Contains(myClub)) S.reviewNotes.Add($"{ClubName(myClub)} have been relegated to the {lowerInfo.name}.");
            }
        }

        /// <summary>Best to worst. Uses the real table if the player played in that league, otherwise a quick simulation.</summary>
        List<string> FinalRanking(LeagueMembership m)
        {
            if (S.status == CareerStatus.Professional && S.competitionKey == m.leagueId)
                return SortedTable().Select(r => r.clubId).Where(m.clubIds.Contains).ToList();
            return m.clubIds
                .Select(id => new { id, score = (Db.Club(id)?.strength ?? 60) + rng.Normal() * 4 })
                .OrderByDescending(x => x.score)
                .Select(x => x.id)
                .ToList();
        }

        void ApplyAgeing()
        {
            var p = S.player;
            var a = p.attributes;
            int age = p.age;
            if (p.position == Position.GK)
            {
                if (age >= 32)
                {
                    int k = age - 31;
                    a.Add(Stat.Reflexes, -rng.Range(1, 2 + k));
                    a.Add(Stat.Diving, -rng.Range(1, 2 + k));
                    a.Add(Stat.Pace, -rng.Range(1, 3));
                }
                return;
            }
            if (age >= 30) a.Add(Stat.Pace, -(rng.Range(1, 4) + (age - 30)));
            if (age >= 31) a.Add(Stat.Physical, -(rng.Range(1, 3) + (age - 31)));
            if (age >= 32)
            {
                foreach (var s in new[] { Stat.Shooting, Stat.Dribbling, Stat.Defending, Stat.Passing })
                    a.Add(s, -(rng.Range(0, 3) + (age - 32) / 2));
            }
        }

        float GrowthMultiplier()
        {
            var p = S.player;
            int age = p.age;
            float ageF = age <= 20 ? 1f : age <= 23 ? 0.75f : age <= 26 ? 0.45f : age <= 29 ? 0.2f : 0.05f;
            float gapF = Math.Max(0.05f, Math.Min(1.4f, (p.potential - Overall) / 15f));
            var club = Club;
            float clubF = club == null ? 1f
                : S.status == CareerStatus.Academy ? 0.92f + club.academy / 600f
                : 0.95f + club.reputation / 800f;
            float moraleF = 0.85f + p.morale / 100f * 0.3f;
            return ageF * gapF * clubF * moraleF;
        }

        int AddProgress(Stat stat, float amount)
        {
            var p = S.player;
            int idx = (int)stat;
            p.progress[idx] += amount;
            int ups = 0;
            while (p.progress[idx] >= 1f)
            {
                p.progress[idx] -= 1f;
                if (p.attributes.Get(stat) < 99) { p.attributes.Add(stat, 1); ups++; }
            }
            return ups;
        }

        EventDef RollEvent()
        {
            if (EventFrequency <= 0 || !rng.Chance(Math.Min(0.9, EventChancePerWeek * EventFrequency))) return null;
            var eligible = Db.Events.Where(e => !S.recentEventIds.Contains(e.id) && !S.onceEventIds.Contains(e.id) && Eligible(e)).ToList();
            int total = eligible.Sum(e => Math.Max(1, e.weight));
            if (total <= 0) return null;
            int roll = rng.Range(0, total);
            foreach (var e in eligible)
            {
                roll -= Math.Max(1, e.weight);
                if (roll < 0) return e;
            }
            return null;
        }

        bool Eligible(EventDef e)
        {
            var p = S.player;
            int ovr = Overall;
            if (e.status == "academy" && S.status != CareerStatus.Academy) return false;
            if (e.status == "pro" && S.status != CareerStatus.Professional) return false;
            if (!string.IsNullOrEmpty(e.position) && e.position != p.position.ToString()) return false;
            if (e.minAge > 0 && p.age < e.minAge) return false;
            if (e.maxAge > 0 && p.age > e.maxAge) return false;
            if (e.minOverall > 0 && ovr < e.minOverall) return false;
            if (e.maxOverall > 0 && ovr > e.maxOverall) return false;
            if (e.minMorale > 0 && p.morale < e.minMorale) return false;
            if (e.maxMorale > 0 && p.morale > e.maxMorale) return false;
            if (e.minForm > 0 && p.form < e.minForm) return false;
            if (e.maxForm > 0 && p.form > e.maxForm) return false;
            if (e.minYear > 0 && S.seasonYear < e.minYear) return false;
            if (e.maxYear > 0 && S.seasonYear > e.maxYear) return false;
            if (e.minReputation > 0 && p.reputation < e.minReputation) return false;
            if (e.maxReputation > 0 && p.reputation > e.maxReputation) return false;
            if (e.needsRival && Rival == null) return false;
            return true;
        }

        Offer MakeProOffer(string clubId, OfferType type, int years, string headline = null)
        {
            var c = Db.Club(clubId);
            int ovr = Overall;
            string role = RoleFor(ovr, c.strength);
            int wage = WageAt(clubId);
            return new Offer
            {
                type = type,
                clubId = clubId,
                kind = "Professional",
                role = role,
                wage = wage,
                years = years,
                headline = headline ?? (type == OfferType.Renewal ? $"New contract at {c.name}" : $"Professional contract at {c.name}"),
                detail = $"{years}-year deal, £{wage:N0} a week. Role: {role}. {LeagueNameOf(clubId)}.",
            };
        }

        Offer MakeDevOffer(string clubId, OfferType type)
        {
            var c = Db.Club(clubId);
            int wage = ScaleWage(400 + Math.Max(0, Overall - 50) * 60);
            int years = Math.Max(1, 21 - S.player.age);
            return new Offer
            {
                type = type,
                clubId = clubId,
                kind = "Development",
                role = "Development squad",
                wage = wage,
                years = years,
                headline = $"Development contract at {c.name}",
                detail = $"{years}-year deal, £{wage:N0} a week. Play in the {PathwayLeague.league.reserveLeagueName}.",
            };
        }

        Offer MakeAcademyMove(string clubId, string headline)
        {
            var c = Db.Club(clubId);
            var p = S.player;
            bool scholar = p.age <= 17;
            int years = scholar ? Math.Max(1, 18 - p.age) : Math.Max(1, 21 - p.age);
            int wage = ScaleWage(scholar ? 150 : 400 + Math.Max(0, Overall - 50) * 60);
            return new Offer
            {
                type = OfferType.AcademyMove,
                clubId = clubId,
                kind = scholar ? "Scholarship" : "Development",
                role = scholar ? "Academy scholar" : "Development squad",
                wage = wage,
                years = years,
                headline = headline,
                detail = $"Academy rating {c.academy}. {(scholar ? "Scholarship" : "Development contract")}, £{wage:N0} a week.",
            };
        }

        /// <summary>What a club would pay you now: the usual scale times its league's wage multiplier.</summary>
        public int WageAt(string clubId)
        {
            var c = Db.Club(clubId);
            float mult = Db.LeagueInfo(MembershipOfClub(clubId)?.leagueId ?? Db.InitialLeagueOf(clubId))?.wageMultiplier ?? 0f;
            int w = ProWage(Overall, c?.reputation ?? 50);
            return ScaleWage(mult > 0 && Math.Abs(mult - 1f) > 0.001f ? (int)(Math.Round(w * mult / 50.0) * 50) : w);
        }

        public static int ProWage(int ovr, int reputation)
        {
            double w = 350 * Math.Pow(1.14, ovr - 55) * (0.5 + reputation / 100.0);
            return Math.Max(500, (int)(Math.Round(w / 50.0) * 50));
        }

        static string RoleFor(int ovr, int strength)
        {
            int d = ovr - strength;
            if (d >= 3) return "Star player";
            if (d >= 0) return "First-team regular";
            if (d >= -4) return "Rotation player";
            if (d >= -9) return "Squad player";
            return "Prospect";
        }


        LeagueMembership Membership(string leagueId)
        {
            var m = S.leagues.FirstOrDefault(l => l.leagueId == leagueId);
            if (m == null)
            {
                m = new LeagueMembership { leagueId = leagueId };
                S.leagues.Add(m);
            }
            return m;
        }

        LeagueMembership MembershipOfClub(string clubId)
        {
            var m = S.leagues.FirstOrDefault(l => l.clubIds.Contains(clubId));
            if (m != null) return m;
            var fallback = Membership(Db.InitialLeagueOf(clubId) ?? Db.Leagues.Last().league.id);
            fallback.clubIds.Add(clubId);
            return fallback;
        }

        public string LeagueNameOf(string clubId)
        {
            var m = S.leagues.FirstOrDefault(l => l.clubIds.Contains(clubId));
            return m == null ? "" : Db.LeagueInfo(m.leagueId)?.name ?? m.leagueId;
        }

        void AddNews(string line)
        {
            S.news.Insert(0, $"[{SeasonLabel} W{S.week + 1}] {line}");
            while (S.news.Count > 30) S.news.RemoveAt(S.news.Count - 1);
        }

        double CompetitionWeight()
        {
            switch (S.competitionKey)
            {
                case "youth": return 0.25;
                case "reserve": return 0.35;
                default:
                    var info = Db.LeagueInfo(S.competitionKey);
                    return info == null ? 0.5 : info.tier <= 1 ? 1.0 : info.tier == 2 ? 0.6 : 0.4;
            }
        }

        int ProbRound(double v)
        {
            int whole = (int)Math.Floor(v);
            return whole + (rng.Chance(v - whole) ? 1 : 0);
        }

        public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
        static string Signed(int v) => v >= 0 ? "+" + v : v.ToString();

        public static string Ordinal(int n)
        {
            if (n <= 0) return "-";
            int m100 = n % 100;
            if (m100 >= 11 && m100 <= 13) return n + "th";
            switch (n % 10) { case 1: return n + "st"; case 2: return n + "nd"; case 3: return n + "rd"; default: return n + "th"; }
        }
    }
}

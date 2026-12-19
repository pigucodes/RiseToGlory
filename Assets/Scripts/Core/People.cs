using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>A career's own copy of the real players: everyone at the game's clubs plus the free agents (and anyone
    /// signed from abroad). Saved with the career; changes every summer.</summary>
    [Serializable]
    public class PeopleState
    {
        public int year;                                        // season the ratings are for
        public List<SquadPlayer> players = new List<SquadPlayer>();
        public List<ClubLevel> baseLevels = new List<ClubLevel>();   // each club's best eleven when the career began
        public int youthCount;                                  // youngsters created so far (for their ids)
        public List<string> transferNews = new List<string>();  // last summer's notable moves

        [NonSerialized] Dictionary<string, List<SquadPlayer>> byClub;
        [NonSerialized] Dictionary<string, float> levels;
        [NonSerialized] Dictionary<string, float> baseByClub;

        /// <summary>Forget cached squads and levels after players move or change.</summary>
        public void Changed() { byClub = null; levels = null; }

        public List<SquadPlayer> Squad(string clubId)
        {
            if (byClub == null)
            {
                byClub = new Dictionary<string, List<SquadPlayer>>();
                foreach (var p in players)
                {
                    if (!byClub.TryGetValue(p.clubId ?? "", out var l)) byClub[p.clubId ?? ""] = l = new List<SquadPlayer>();
                    l.Add(p);
                }
            }
            return clubId != null && byClub.TryGetValue(clubId, out var list) ? list : Empty;
        }

        static readonly List<SquadPlayer> Empty = new List<SquadPlayer>();

        public List<SquadPlayer> FreeAgents => Squad("");

        /// <summary>The average of the club's best keeper and best ten outfield players.</summary>
        public float BestEleven(string clubId)
        {
            if (levels == null) levels = new Dictionary<string, float>();
            if (levels.TryGetValue(clubId, out var v)) return v;
            return levels[clubId] = People.BestEleven(Squad(clubId));
        }

        public float BaseLevel(string clubId)
        {
            if (baseByClub == null) baseByClub = baseLevels.ToDictionary(b => b.clubId, b => b.level);
            return baseByClub.TryGetValue(clubId, out var v) ? v : -1f;
        }

        public SquadPlayer Find(string id) => players.FirstOrDefault(p => p.id == id);
    }

    [Serializable]
    public class ClubLevel
    {
        public string clubId;
        public float level;
    }

    /// <summary>The real-squads world: starting it, who plays where, and the summer's changes.</summary>
    public static class People
    {
        public const int SquadSize = 24;

        public static float BestEleven(IList<SquadPlayer> squad)
        {
            if (squad == null || squad.Count == 0) return 0f;
            var gk = squad.Where(p => p.pos == "GK").OrderByDescending(p => p.ovr).Take(1);
            var outfield = squad.Where(p => p.pos != "GK").OrderByDescending(p => p.ovr).Take(10);
            var xi = gk.Concat(outfield).ToList();
            return xi.Count == 0 ? 0f : (float)xi.Average(p => p.ovr);
        }

        /// <summary>Copy the shipped squads into a new career. Null when the world has none (the Classics eras).</summary>
        public static PeopleState Start(GameDatabase db, int seasonYear)
        {
            if (db?.Squads == null) return null;
            if (db.Era != null && db.Squads.EraPeople == null) return null;
            var s = new PeopleState { year = seasonYear };
            if (db.Era != null)
            {
                var inPlay = new HashSet<string>(db.Leagues.SelectMany(l => db.MembersAt(l.league.id, seasonYear)));
                foreach (var e in db.Squads.EraPeople)
                {
                    var sp = e.SpellIn(seasonYear);
                    if (sp != null && inPlay.Contains(sp.clubId) && seasonYear - e.BirthYear <= 38) s.players.Add(FromEra(e, sp.clubId, seasonYear));
                }
                foreach (var p in s.players) Prepare(p, seasonYear, db);
                foreach (var c in db.AllClubs.Where(c => inPlay.Contains(c.id)))
                {
                    FillSquad(s, db, c, seasonYear, new Rng(Rng.Seeded((uint)(c.id.GetHashCode() ^ seasonYear))), 18);
                    float lvl = s.BestEleven(c.id);
                    if (lvl > 0) s.baseLevels.Add(new ClubLevel { clubId = c.id, level = lvl });
                }
                return s;
            }
            foreach (var c in db.AllClubs)
                if (db.Squads.ByClub.TryGetValue(c.id, out var squad))
                    s.players.AddRange(squad.Select(p => p.Clone()));
            s.players.AddRange(db.Squads.FreeAgents.Select(p => { var c = p.Clone(); c.clubId = ""; return c; }));
            foreach (var p in s.players) Prepare(p, seasonYear, db);
            foreach (var c in db.AllClubs)
            {
                float lvl = s.BestEleven(c.id);
                if (lvl > 0) s.baseLevels.Add(new ClubLevel { clubId = c.id, level = lvl });
            }
            return s;
        }

        /// <summary>A past era's real player as he was in a season, at a club.</summary>
        public static SquadPlayer FromEra(EraPerson e, string clubId, int seasonYear)
        {
            int age = seasonYear - e.BirthYear;
            int ovr = EraPerson.RatingAt(e.peak, age);
            var spell = e.SpellIn(seasonYear);
            return new SquadPlayer
            {
                id = e.id, name = e.name, clubId = clubId, pos = e.pos, nation = e.nation, born = e.born,
                ovr = ovr, pot = Math.Max(ovr, e.peak), foot = "right", value = ValueFor(ovr, age, e.peak),
                contractEnd = spell != null && spell.clubId == clubId ? spell.to : seasonYear + 2,
            };
        }

        /// <summary>The real moves of an era's summer: players join the clubs they really joined (a player new to
        /// the world arrives), and those whose last spell is over leave. The manager's own club is left alone.</summary>
        static void EraMoves(PeopleState s, GameDatabase db, int seasonYear, string protectClubId)
        {
            var inPlay = new HashSet<string>(db.Leagues.SelectMany(l => db.MembersAt(l.league.id, seasonYear)));
            var byId = s.players.ToDictionary(p => p.id, p => p);
            foreach (var e in db.Squads.EraPeople)
            {
                var sp = e.SpellIn(seasonYear);
                byId.TryGetValue(e.id, out var have);
                if (sp == null)
                {
                    // his real career has no club in our leagues this season: gone abroad or retired
                    if (have != null && have.clubId != protectClubId && e.spells.All(x => x.to < seasonYear) && !string.IsNullOrEmpty(have.clubId))
                        have.clubId = "retired";
                    continue;
                }
                if (sp.from != seasonYear || sp.clubId == protectClubId) continue;
                if (!inPlay.Contains(sp.clubId))
                {
                    // gone to a club outside our leagues; he comes back if he really did
                    if (have != null && have.clubId != protectClubId && !string.IsNullOrEmpty(have.clubId)) have.clubId = "retired";
                    continue;
                }
                if (have == null)
                {
                    if (seasonYear - e.BirthYear > 36) continue;
                    var p = FromEra(e, sp.clubId, seasonYear);
                    p.wage = WageFor(p.ovr, db.Club(sp.clubId)?.reputation ?? 50);
                    s.players.Add(p);
                    if (p.ovr >= 80) s.transferNews.Add($"{p.name} joins {db.Club(sp.clubId)?.name}.");
                }
                else if (have.clubId != sp.clubId && have.clubId != protectClubId)
                {
                    string from = db.Club(have.clubId)?.name;
                    have.clubId = sp.clubId;
                    have.contractEnd = sp.to;
                    have.wage = WageFor(have.ovr, db.Club(sp.clubId)?.reputation ?? 50);
                    if (have.ovr >= 80) s.transferNews.Add($"{have.name} joins {db.Club(sp.clubId)?.name}" + (from != null ? $" from {from}." : "."));
                }
            }
            s.players.RemoveAll(p => p.clubId == "retired");
            s.Changed();
        }

        /// <summary>Fill in wage and contract when the data leaves them out.</summary>
        static void Prepare(SquadPlayer p, int seasonYear, GameDatabase db)
        {
            if (p.wage <= 0) p.wage = WageFor(p.ovr, db?.Club(p.clubId)?.reputation ?? 50);
            if (p.contractEnd <= 0 && !string.IsNullOrEmpty(p.clubId))
            {
                int h = Math.Abs((p.id ?? p.name ?? "").GetHashCode()) % 4;
                p.contractEnd = seasonYear + 1 + h;
            }
        }

        /// <summary>£ per week for a rating at a club of this reputation.</summary>
        public static int WageFor(int ovr, int reputation)
        {
            double w = 1500 * Math.Pow(2, (ovr - 60) / 4.2) * (0.6 + reputation / 125.0);
            return (int)(Math.Round(w / 100.0) * 100);
        }

        /// <summary>£ thousands: what a club would want for a player of this rating and age.</summary>
        public static int ValueFor(int ovr, int age, int pot)
        {
            double v = Math.Pow(2, (ovr - 66) / 3.3) * 1000 * 0.85;
            if (age <= 22) v *= 1 + (23 - age) * 0.25 + Math.Max(0, pot - ovr) * 0.03;
            if (age >= 31) v *= Math.Max(0.15, 1 - (age - 30) * 0.15);
            return (int)Math.Max(10, v);
        }

        static readonly Dictionary<Position, Position[]> Covers = new Dictionary<Position, Position[]>
        {
            { Position.GK, new[] { Position.GK } },
            { Position.CB, new[] { Position.CB, Position.CDM } },
            { Position.LB, new[] { Position.LB, Position.RB } },
            { Position.RB, new[] { Position.RB, Position.LB } },
            { Position.CDM, new[] { Position.CDM, Position.CM, Position.CB } },
            { Position.CM, new[] { Position.CM, Position.CDM, Position.CAM } },
            { Position.CAM, new[] { Position.CAM, Position.CM, Position.LW, Position.RW } },
            { Position.LW, new[] { Position.LW, Position.RW, Position.CAM } },
            { Position.RW, new[] { Position.RW, Position.LW, Position.CAM } },
            { Position.ST, new[] { Position.ST, Position.CAM, Position.LW, Position.RW } },
        };

        /// <summary>The teammate you're competing with for your shirt: the best player at your position, or failing
        /// that at the nearest one. Null if the squad is empty.</summary>
        public static SquadPlayer Rival(PeopleState s, string clubId, Position pos)
        {
            if (s == null) return null;
            var squad = s.Squad(clubId);
            foreach (var p in Covers[pos])
            {
                var best = squad.Where(x => x.Position == p).OrderByDescending(x => x.ovr).FirstOrDefault();
                if (best != null) return best;
            }
            return null;
        }

        /// <summary>Who scored a team goal that wasn't the career player's: weighted by position and rating.</summary>
        public static SquadPlayer Scorer(IList<SquadPlayer> squad, Rng rng, string notId = null)
        {
            var pool = squad.Where(p => p.pos != "GK" && p.id != notId).OrderByDescending(p => p.ovr).Take(14).ToList();
            if (pool.Count == 0) return null;
            double total = pool.Sum(p => Weight(p));
            double r = rng.Value() * total;
            foreach (var p in pool) { r -= Weight(p); if (r <= 0) return p; }
            return pool[pool.Count - 1];
        }

        static double Weight(SquadPlayer p) => Ratings.GoalShare(p.Position) * Math.Pow(1.12, p.ovr - 70);

        // ------------------------------------------------------------------ the summer

        /// <summary>A new season: everyone a year older, ratings move with age, the old retire, contracts end, clubs sign
        /// free agents and bring youngsters through, and a few players move to bigger clubs.</summary>
        public static void NewSeason(PeopleState s, GameDatabase db, Rng rng, int seasonYear, string protectClubId = null)
        {
            if (s == null || s.year >= seasonYear) return;
            s.year = seasonYear;
            s.transferNews.Clear();
            var names = NamePool.For(db);
            bool era = db.Era != null && db.Squads?.EraPeople != null;

            foreach (var p in s.players)
            {
                p.goals = p.apps = 0;
                int age = p.AgeIn(seasonYear);
                int change = age <= 21 ? rng.Range(2, 7) : age <= 24 ? rng.Range(0, 4) : age <= 29 ? rng.Range(-1, 2)
                    : age <= 31 ? rng.Range(-2, 1) : age <= 33 ? rng.Range(-4, 0) : rng.Range(-6, -1);
                int cap = Math.Max(p.pot, p.ovr);
                p.ovr = Math.Max(35, Math.Min(cap, p.ovr + change));
                if (age >= 25) p.pot = p.ovr;
                var real = era ? db.Squads.EraPersonOf(p.id) : null;
                if (real != null) { p.ovr = EraPerson.RatingAt(real.peak, age); p.pot = Math.Max(p.ovr, real.peak); }   // real players follow their real careers
                p.value = ValueFor(p.ovr, age, p.pot);
            }
            if (era) EraMoves(s, db, seasonYear, protectClubId);

            // Retirements
            foreach (var p in s.players)
            {
                int age = p.AgeIn(seasonYear);
                bool retire = age >= 40 || (age >= 34 && rng.Chance((age - 33) * 0.22)) || (age >= 31 && p.ovr < 50 && rng.Chance(0.5))
                    || (string.IsNullOrEmpty(p.clubId) && age >= 33 && rng.Chance(0.5));
                if (retire) p.clubId = "retired";
            }
            s.players.RemoveAll(p => p.clubId == "retired");
            s.Changed();

            // Contracts that ran out: renewed if the club still wants them, otherwise free agents
            foreach (var p in s.players.Where(p => !string.IsNullOrEmpty(p.clubId) && p.contractEnd < seasonYear && !(era && db.Squads.EraPersonOf(p.id) != null)).ToList())
            {
                var club = db.Club(p.clubId);
                float level = s.BestEleven(p.clubId);
                int age = p.AgeIn(seasonYear);
                if (club == null || p.clubId == protectClubId) { p.contractEnd = seasonYear + rng.Range(1, 3); continue; }
                if (age >= 33 || p.ovr < level - 12 || rng.Chance(0.12)) { p.clubId = ""; p.contractEnd = 0; }
                else { p.contractEnd = seasonYear + rng.Range(1, 4); p.wage = WageFor(p.ovr, club.reputation); }
            }
            s.Changed();

            // Players too good for their club move up
            var clubs = db.AllClubs.Where(c => s.Squad(c.id).Count > 0).ToList();
            int moves = 0;
            foreach (var p in s.players.Where(p => !era && !string.IsNullOrEmpty(p.clubId) && p.clubId != protectClubId)
                         .OrderByDescending(p => p.ovr).ToList())
            {
                if (moves >= 80) break;
                float level = s.BestEleven(p.clubId);
                if (p.ovr < level + 5 || !rng.Chance(0.35)) continue;
                var to = clubs.Where(c => c.id != p.clubId && c.id != protectClubId && s.BestEleven(c.id) >= p.ovr - 3 && s.BestEleven(c.id) <= p.ovr + 4)
                              .OrderBy(c => rng.Value()).FirstOrDefault();
                if (to == null) continue;
                var from = db.Club(p.clubId);
                Move(s, p, to.id, seasonYear, db, rng);
                moves++;
                if (p.ovr >= 78) s.transferNews.Add($"{p.name} joins {to.name} from {from?.name ?? "abroad"}.");
            }

            // Every club fills its squad: free agents who fit, then youngsters from its academy
            foreach (var c in clubs.OrderByDescending(c => c.reputation))
            {
                if (c.id == protectClubId) continue;
                float target = TargetLevel(s, c);
                var squad = s.Squad(c.id);
                int guard = 0;
                while (squad.Count < SquadSize && guard++ < 40)
                {
                    bool needKeeper = squad.Count(x => x.pos == "GK") < 2;
                    var signing = s.FreeAgents.Where(x => (x.pos == "GK") == needKeeper && x.ovr >= target - 9 && x.ovr <= target + 2)
                                              .OrderByDescending(x => x.ovr).FirstOrDefault();
                    if (signing != null && rng.Chance(0.7)) Move(s, signing, c.id, seasonYear, db, rng);
                    else s.players.Add(Youngster(s, c, needKeeper ? "GK" : null, seasonYear, target, names, rng));
                    s.Changed();
                    squad = s.Squad(c.id);
                }
                // Keep each club near its usual level: a club that has fallen far behind signs its best-fitting free agent
                for (int fix = 0; fix < 3 && s.BestEleven(c.id) < target - 2; fix++)
                {
                    var weakest = squad.Where(x => x.pos != "GK").OrderBy(x => x.ovr).FirstOrDefault();
                    // only a player who would get into the eleven lifts the level
                    int tenth = squad.Where(x => x.pos != "GK").OrderByDescending(x => x.ovr).Skip(9).Select(x => x.ovr).FirstOrDefault();
                    var signing = s.FreeAgents.Where(x => x.pos != "GK" && x.ovr > tenth + 1 && x.ovr <= target + 4)
                                              .OrderByDescending(x => x.ovr).FirstOrDefault();
                    if (signing != null) { Move(s, signing, c.id, seasonYear, db, rng); if (weakest != null) weakest.clubId = ""; s.Changed(); }
                    else if (weakest != null)
                    {
                        // nobody free fits: an older pro from abroad arrives
                        var pro = Youngster(s, c, weakest.pos, seasonYear, target, names, rng);
                        pro.born = $"{seasonYear - rng.Range(25, 30)}-06-01";
                        pro.ovr = pro.pot = (int)Math.Round(target + rng.Range(-2, 3));
                        pro.value = ValueFor(pro.ovr, pro.AgeIn(seasonYear), pro.pot);
                        s.players.Add(pro);
                        weakest.clubId = "";
                        s.Changed();
                    }
                    squad = s.Squad(c.id);
                }
            }

            // The free-agent pool doesn't grow without end
            var free = s.FreeAgents.OrderByDescending(p => p.ovr).ToList();
            if (free.Count > 1500) { var drop = new HashSet<SquadPlayer>(free.Skip(1500)); s.players.RemoveAll(drop.Contains); }
            s.Changed();
        }

        /// <summary>Bring a club's squad up to a minimum with youngsters from its academy (two keepers at least).</summary>
        public static void FillSquad(PeopleState s, GameDatabase db, ClubData club, int seasonYear, Rng rng, int size)
        {
            if (s == null || club == null) return;
            var names = NamePool.For(db);
            float target = TargetLevel(s, club);
            int guard = 0;
            while (guard++ < 40)
            {
                var squad = s.Squad(club.id);
                bool needKeeper = squad.Count(x => x.pos == "GK") < 2;
                if (squad.Count >= size && !needKeeper) break;
                s.players.Add(Youngster(s, club, needKeeper ? "GK" : null, seasonYear, target, names, rng));
                s.Changed();
            }
        }

        /// <summary>The level a club aims to keep: its starting level, nudged by reputation changes.</summary>
        static float TargetLevel(PeopleState s, ClubData c)
        {
            float b = s.BaseLevel(c.id);
            return b > 0 ? b : c.strength;
        }

        public static void Move(PeopleState s, SquadPlayer p, string clubId, int seasonYear, GameDatabase db, Rng rng)
        {
            p.clubId = clubId;
            p.contractEnd = seasonYear + rng.Range(2, 5);
            p.wage = WageFor(p.ovr, db.Club(clubId)?.reputation ?? 50);
            p.number = 0;
            s.Changed();
        }

        static SquadPlayer Youngster(PeopleState s, ClubData club, string pos, int seasonYear, float target, NamePool names, Rng rng)
        {
            s.youthCount++;
            string nation = names.NationFor(club.id, rng);
            pos = pos ?? new[] { "CB", "CB", "LB", "RB", "CDM", "CM", "CM", "CAM", "LW", "RW", "ST", "ST" }[rng.Range(0, 12)];
            int age = rng.Range(17, 20);
            int ovr = (int)Math.Round(target - 14 + (age - 17) * 2 + rng.Normal() * 3);
            int pot = (int)Math.Round(target + rng.Normal() * 4);
            ovr = Math.Max(40, Math.Min(85, ovr));
            pot = Math.Max(ovr, Math.Min(94, pot));
            return new SquadPlayer
            {
                id = "r" + s.youthCount, name = names.Name(nation, rng), clubId = club.id, pos = pos, nation = nation,
                born = $"{seasonYear - age}-{rng.Range(1, 13):00}-{rng.Range(1, 29):00}", ovr = ovr, pot = pot,
                foot = rng.Chance(0.22) ? "left" : "right", contractEnd = seasonYear + 3,
                wage = WageFor(ovr, club.reputation) / 2, value = ValueFor(ovr, age, pot),
            };
        }
    }

    /// <summary>First names and surnames by nation, taken from the real players, for youngsters who come through.</summary>
    public class NamePool
    {
        readonly Dictionary<string, List<string>> first = new Dictionary<string, List<string>>();
        readonly Dictionary<string, List<string>> last = new Dictionary<string, List<string>>();
        readonly Dictionary<string, List<string>> clubNations = new Dictionary<string, List<string>>();
        static NamePool cached;
        static GameDatabase cachedFor;

        public static NamePool For(GameDatabase db)
        {
            if (cached != null && cachedFor == db) return cached;
            cachedFor = db;
            return cached = new NamePool(db);
        }

        NamePool(GameDatabase db)
        {
            var all = db?.Squads == null ? Enumerable.Empty<SquadPlayer>()
                : db.Squads.ByClub.Values.SelectMany(l => l).Concat(db.Squads.WorldByClub.Values.SelectMany(l => l));
            if (db?.Squads?.EraPeople != null)
            {
                all = db.Squads.EraPeople.Select(e => new SquadPlayer { name = e.name, nation = e.nation });
                foreach (var e in db.Squads.EraPeople)
                    foreach (var sp in e.spells)
                    {
                        if (string.IsNullOrEmpty(e.nation)) continue;
                        if (!clubNations.TryGetValue(sp.clubId, out var l)) clubNations[sp.clubId] = l = new List<string>();
                        l.Add(e.nation);
                    }
            }
            foreach (var p in all)
            {
                var parts = (p.name ?? "").Split(' ');
                if (parts.Length < 2 || string.IsNullOrEmpty(p.nation)) continue;
                Add(first, p.nation, parts[0]);
                Add(last, p.nation, string.Join(" ", parts.Skip(1)));
            }
            if (db?.Squads != null && db.Squads.EraPeople == null)
                foreach (var kv in db.Squads.ByClub)
                    clubNations[kv.Key] = kv.Value.Select(p => p.nation).Where(n => !string.IsNullOrEmpty(n)).ToList();
        }

        static void Add(Dictionary<string, List<string>> d, string k, string v)
        {
            if (!d.TryGetValue(k, out var l)) d[k] = l = new List<string>();
            l.Add(v);
        }

        /// <summary>Mostly the club's own country (its most common nationality), sometimes anyone in its squad.</summary>
        public string NationFor(string clubId, Rng rng)
        {
            if (!clubNations.TryGetValue(clubId, out var list) || list.Count == 0) return "England";
            var home = list.GroupBy(n => n).OrderByDescending(g => g.Count()).First().Key;
            return rng.Chance(0.7) ? home : list[rng.Range(0, list.Count)];
        }

        public string Name(string nation, Rng rng)
        {
            if (!first.TryGetValue(nation, out var f) || f.Count < 5 || !last.TryGetValue(nation, out var l) || l.Count < 5)
            {
                f = first.Values.FirstOrDefault(x => x.Count > 20) ?? new List<string> { "Alex" };
                l = last.Values.FirstOrDefault(x => x.Count > 20) ?? new List<string> { "Smith" };
            }
            return f[rng.Range(0, f.Count)] + " " + l[rng.Range(0, l.Count)];
        }
    }
}

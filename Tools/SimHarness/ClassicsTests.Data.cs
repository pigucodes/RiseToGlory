using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Every era's data: the right leagues, decades, tournaments, cups, money and legends, and careers that run clean.</summary>
static partial class ClassicsTests
{
    /// <summary>Era id, start year, decades (the Global Constraints of the Classics plan).</summary>
    static readonly (string id, int start, int[] decades)[] Eras =
    {
        ("golden-age", 1958, new[] { 1950, 1960, 1970 }),
        ("maradona-era", 1978, new[] { 1970, 1980, 1990 }),
        ("samba-stars", 1996, new[] { 1990, 2000, 2010 }),
    };

    static readonly int[] RealWorldCups = { 1930, 1934, 1938, 1950, 1954, 1958, 1962, 1966, 1970, 1974, 1978, 1982, 1986, 1990, 1994, 1998, 2002, 2006, 2010, 2014, 2018, 2022 };

    static int WorldCupTeams(int year) => year <= 1978 ? 16 : year <= 1994 ? 24 : 32;

    static void DataTests(string dataDir)
    {
        int found = 0;
        InPlayRules(dataDir);
        foreach (var e in Eras)
        {
            var db = Program.LoadEra(dataDir, e.id);
            Check(db != null, $"era {e.id} has data in Data/Eras/{e.id}");
            if (db == null) continue;
            found++;
            int before = failures;
            ValidateEra(db, e.id, e.start, e.decades, dataDir);
            if (failures == before) SimEra(db, e.id, 20);
            if (failures == before) Console.WriteLine($"ClassicsTests: era {e.id} valid, careers clean");
        }
        Check(found > 0, "no eras found in Data/Eras");
    }

    static Dictionary<string, string> modernCrests;

    /// <summary>Crest file name to the name of the modern club that owns it.</summary>
    static Dictionary<string, string> ModernCrestOwners(string dataDir)
    {
        if (modernCrests != null) return modernCrests;
        modernCrests = new Dictionary<string, string>();
        foreach (var c in Program.LoadDb(dataDir).AllClubs)
            if (!string.IsNullOrEmpty(c.crest)) modernCrests[c.crest] = c.name;
        return modernCrests;
    }

    /// <summary>Two names are the same club when they share a word of three letters or more, accents ignored
    /// ("Roma" and "AS Roma", not "Ajax" and "AJ Auxerre").</summary>
    internal static bool SameClubName(string a, string b)
    {
        static IEnumerable<string> Words(string s) => new string(s.Normalize(System.Text.NormalizationForm.FormD)
                .Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray())
            .ToLowerInvariant().Split(' ', '-', '.').Where(w => w.Length >= 3 && !w.All(char.IsDigit));
        return Words(a).Intersect(Words(b)).Any();
    }

    static void ValidateEra(GameDatabase db, string id, int start, int[] decades, string dataDir)
    {
        string E(string s) => id + ": " + s;
        var era = db.Era;

        // Modern-only events stay out of the past: going viral needs social media, Player of the Month began in 1994.
        foreach (var ev in db.Events)
        {
            var words = ((ev.title ?? "") + " " + (ev.text ?? "") + " " + string.Join(" ", ev.choices.Select(ch => ch.label + " " + ch.result))).ToLowerInvariant();
            if (words.Contains("viral") || words.Contains("clip") || words.Contains("social media"))
                Check(ev.minYear >= 2006, E($"event {ev.id} is about social media, so it needs minYear 2006 or later (has {ev.minYear})"));
            if (ev.id == "player_of_month") Check(ev.minYear == 1994, E($"player_of_month starts in 1994 (has {ev.minYear})"));
        }
        Check(era.id == id, E("era.json id matches its folder, got " + era.id));
        Check(era.startYear == start, E($"start year {start}, got {era.startYear}"));
        int last = decades[decades.Length - 1];

        // Leagues: the ten of the constraints, no Saudi or US league.
        var countries = db.Leagues.Select(l => l.league).Where(l => l.tier == 1).Select(l => l.country).OrderBy(c => c).ToList();
        var german = id == "samba-stars" ? "Germany" : "West Germany";
        var want = new[] { "Argentina", "Brazil", "England", "France", german, "Italy", "Netherlands", "Portugal", "Spain" }.OrderBy(c => c).ToList();
        Check(countries.SequenceEqual(want), E("top flights are " + string.Join(", ", want) + "; got " + string.Join(", ", countries)));
        Check(db.Leagues.Count == 10 && db.Leagues.Any(l => l.league.country == "England" && l.league.tier == 2), E("ten leagues including England's second tier, got " + db.Leagues.Count));
        Check(!db.Leagues.Any(l => l.league.country == "Saudi Arabia" || l.league.country == "USA"), E("no Saudi or US league"));
        foreach (var l in db.Leagues.Where(l => l.league.tier == 1))
            Check(l.league.academyPathway, E(l.league.id + " is an academy league"));

        // Decades: every league lists clubs per decade; every club rated per decade.
        foreach (var l in db.Leagues)
        {
            Check(l.decades.Select(d => d.from).SequenceEqual(decades), E($"{l.league.id} decades {string.Join("/", decades)}, got {string.Join("/", l.decades.Select(d => d.from))}"));
            foreach (var d in l.decades)
            {
                Check(d.clubIds.Count >= 10 && d.clubIds.Count % 2 == 0, E($"{l.league.id} {d.from}: an even number of clubs, at least 10 (got {d.clubIds.Count})"));
                foreach (var cid in d.clubIds) Check(db.Club(cid) != null, E($"{l.league.id} {d.from}: unknown club {cid}"));
            }
        }
        foreach (var dec in decades)
        {
            var members = db.Leagues.SelectMany(l => db.MembersAt(l.league.id, dec)).ToList();
            var dupes = members.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Check(dupes.Count == 0, E($"{dec}: clubs in two leagues: {string.Join(", ", dupes)}"));
        }
        var crestDir = Path.Combine(dataDir, "..", "Crests");
        foreach (var c in db.AllClubs)
        {
            Check(c.decades.Select(d => d.from).SequenceEqual(decades), E($"club {c.id} rated for each decade, got {string.Join("/", c.decades.Select(d => d.from))}"));
            Check(c.decades.All(d => d.strength >= 40 && d.strength <= 95), E($"club {c.id} strengths 40-95"));
            Check(string.IsNullOrEmpty(c.crest) || File.Exists(Path.Combine(crestDir, c.crest + ".png")), E($"club {c.id} crest {c.crest} exists"));
            if (!string.IsNullOrEmpty(c.crest) && ModernCrestOwners(dataDir).TryGetValue(c.crest, out var owner))
                Check(SameClubName(c.name, owner), E($"{c.name} wears the crest of {owner} ({c.crest})"));
        }
        foreach (var dec in decades)
        {
            db.ApplyEraYear(dec);
            foreach (var country in new[] { "England", "Spain", "Italy", german })
            {
                var l = db.Leagues.First(x => x.league.country == country && x.league.tier == 1);
                Check(SeasonAwards.IsEliteLeague(db, l.league.id), E($"{dec}: the {l.league.name} counts as elite (member average {l.clubs.Where(c => db.MembersAt(l.league.id, dec).Contains(c.id)).Average(c => c.strength):0.0}, needs 74)"));
            }
        }

        // Nations.
        var flagDir = Path.Combine(dataDir, "..", "Flags");
        foreach (var n in db.NationList)
        {
            Check(n.decades.Count > 0 && n.decades.Min(d => d.from) <= decades[0], E($"nation {n.name} rated from the first decade"));
            Check(File.Exists(Path.Combine(flagDir, n.code + ".png")), E($"nation {n.name} flag {n.code}.png exists"));
            if (n.untilYear > 0 && !string.IsNullOrEmpty(n.successor))
                Check(db.NationByName(n.successor)?.ExistsIn(n.untilYear + 1) == true, E($"{n.name}'s successor {n.successor} exists in {n.untilYear + 1}"));
        }
        Check(db.NationsIn(start).Count >= 40, E($"at least 40 nations to be from in {start}, got {db.NationsIn(start).Count}"));

        // World Cups: real years and sizes, and they carry on after the data ends.
        int earliest = Math.Min(start, era.legends.Count > 0 ? era.legends.Min(l => l.startYear) : start);
        var cups = db.Tournaments.Where(t => t.trophy == "WorldCup").ToList();
        for (int y = earliest + 1; y <= last + 30; y++)
        {
            var held = cups.Where(t => t.HeldIn(y)).ToList();
            bool real = y <= 2022 ? RealWorldCups.Contains(y) : (y - 2022) % 4 == 0;
            Check(held.Count == (real ? 1 : 0), E($"{y}: {(real ? "one World Cup" : "no World Cup")}, got {held.Count}"));
            if (held.Count == 1 && y <= 2022)
            {
                Check(held[0].teams == WorldCupTeams(y), E($"{y} World Cup has {WorldCupTeams(y)} teams, got {held[0].teams}"));
                if (held[0].teams == 24) Check(held[0].bestThirds == 4, E($"{y}: 24-team World Cup takes 4 best thirds"));
            }
        }

        // The European club cup's name.
        var ucl = db.Cups.FirstOrDefault(c => c.trophy == "UCL");
        Check(ucl != null, E("a European club cup (icon UCL)"));
        if (ucl != null)
            Check(ucl.NameIn(1991) == "European Cup" && ucl.NameIn(1992) == "Champions League", E("European Cup until 1991, Champions League from 1992"));

        // Legends.
        Check(era.legends.Count >= 5, E($"at least 5 legends, got {era.legends.Count}"));
        foreach (var l in era.legends)
        {
            string L = $"legend {l.name}: ";
            Check(l.startYear - l.birthYear >= 16 && l.startYear - l.birthYear <= 17, E(L + "starts at 16 or 17"));
            Check(Enum.TryParse<Position>(l.position, out _), E(L + "position " + l.position));
            Check(l.startYear >= start - 8 && l.startYear <= start + 5, E(L + $"starts within 8 years before or 5 after {start}"));
            Check(l.peak >= 88 && l.peak <= 97, E(L + "peak 88-97"));
            Check(string.IsNullOrEmpty(l.legendName) || db.Legends.Any(x => x.name == l.legendName), E(L + $"'{l.legendName}' is on the legacy ladder"));
            var home = db.InitialLeagueOf(l.clubId);
            Check(home != null && db.LeagueInfo(home).academyPathway, E(L + $"club {l.clubId} is in an academy league"));
            Check(home != null && db.MembersAt(home, l.startYear).Contains(l.clubId), E(L + $"club {l.clubId} is in its league in {l.startYear}"));
            Check(db.NationByName(l.nation)?.ExistsIn(l.startYear) == true, E(L + $"nation {l.nation} exists in {l.startYear}"));
        }

        // Money.
        var steps = era.money.OrderBy(m => m.from).ToList();
        Check(steps.Count >= decades.Length, E("a money step per decade"));
        for (int i = 1; i < steps.Count; i++)
            Check(steps[i].wages >= steps[i - 1].wages && steps[i].fees >= steps[i - 1].fees, E($"money rises from {steps[i - 1].from} to {steps[i].from}"));
        Check(steps.All(m => m.wages > 0 && m.wages <= 1 && m.fees > 0 && m.fees <= 1), E("money scales between 0 and 1"));
        Check(era.headlines.Count >= 8, E($"at least 8 headlines, got {era.headlines.Count}"));
    }

    /// <summary>Own-player careers and one per legend, to retirement, watching for anachronisms.</summary>
    /// <summary>Review fixes: academies come from the start year's line-ups, and era fees aren't held at a modern floor.</summary>
    static void InPlayRules(string dataDir)
    {
        var golden = Program.LoadEra(dataDir, "golden-age");
        if (golden == null) return;
        // Bolton's file is the Second Division, but in the 1950s line-up they're in the First.
        var bol = Career.StartNew(golden, Career.RollPlayer("Wanderer", "England", Position.ST, 16, 5), "BOL", 1958, 5);
        Check(bol.PathwayLeague.league.id == "eng-1", $"a 1958 Bolton academy player is in the English pathway (got {bol.PathwayLeague.league.id})");
        Check(bol.AcademyClubs().All(c => golden.MembersAt("eng-1", 1958).Contains(c.id)), "a 1958 Bolton player's rival academies are English");

        // In the 1950s a strength-70 club can afford an overall-65 player.
        var p = Career.RollPlayer("Journeyman", "England", Position.CM, 16, 7);
        var c = Career.StartNew(golden, p, "MUN", 1958, 7);
        long fee = c.MarketValue, budget = c.ClubBudget(new ClubData { id = "x", name = "X", strength = 70 });
        Check(fee <= budget, $"1958: a strength-70 club can afford a fee of {fee} (budget {budget})");
        Check(fee < 25_000, $"1958: an academy player's fee is below the modern £25K floor (got {fee})");
    }

    static void SimEra(GameDatabase db, string id, int careers)
    {
        var starts = new List<Func<uint, Career>>();
        var nations = db.NationsIn(db.Era.startYear).OrderByDescending(n => n.strength).Take(20).ToList();
        for (int i = 0; i < careers; i++)
        {
            int k = i;
            starts.Add(seed =>
            {
                var academies = db.PathwayLeagues.SelectMany(l => db.MembersAt(l.league.id, db.Era.startYear)).ToList();
                var club = academies[(int)(seed % (uint)academies.Count)];
                var pos = (Position)(k % Enum.GetValues(typeof(Position)).Length);
                var p = Career.RollPlayer("Classic " + k, nations[k % nations.Count].name, pos, 16 + k % 2, seed);
                return Career.StartNew(db, p, club, db.Era.startYear, seed);
            });
        }
        foreach (var l in db.Era.legends) { var leg = l; starts.Add(seed => Career.StartLegend(db, leg, seed)); }

        for (int i = 0; i < starts.Count; i++)
        {
            uint seed = (uint)(9000 + i * 7919);
            string who = $"{id} career {i}";
            try
            {
                var c = starts[i](seed);
                who += $" ({c.S.player.name})";
                int guard = 0;
                while (c.S.status != CareerStatus.Retired && guard++ < 80)
                {
                    c.SimulateRestOfSeason();
                    var t = c.S.tournament;
                    if (t != null && t.trophy == "WorldCup" && t.year > 0 && t.year < 1982)
                        Check(t.groups.Sum(g => g.table.Count) <= 16, $"{who}: {t.year} World Cup with {t.groups.Sum(g => g.table.Count)} teams");
                    if (c.S.phase != Phase.SeasonReview) continue;
                    var inPlay = new HashSet<string>(c.S.leagues.SelectMany(m => m.clubIds));
                    Check(inPlay.Contains(c.S.clubId), $"{who}: plays for {c.S.clubId} in {c.S.seasonYear}, a club in no league that season");
                    foreach (var o in c.S.offers.Where(o => !string.IsNullOrEmpty(o.clubId)))
                        Check(inPlay.Contains(o.clubId), $"{who}: offer from {o.clubId} in {c.S.seasonYear}, a club in no league that season");
                    foreach (var ic in c.InterestedClubs(50))
                        Check(inPlay.Contains(ic.id), $"{who}: the agent lists {ic.id} in {c.S.seasonYear}, a club in no league that season");
                    if (c.S.seasonYear < 1970)
                        Check(c.MarketValue <= 1_000_000, $"{who}: market value {c.MarketValue} in {c.S.seasonYear}");
                    int choice = Program.PickOffer(c);
                    if (choice < 0 && !c.StayPut()) choice = 0;
                    if (choice >= 0) c.AcceptOffer(choice);
                }
                Check(c.S.status == CareerStatus.Retired, $"{who}: retires (still playing after 80 seasons)");
                foreach (var b in c.S.trophies.Where(x => x.icon == "BallonDor" && x.seasonYear < 1995))
                    Check(db.NationByName(c.S.player.nation)?.confederation == "UEFA", $"{who}: non-European Ballon d'Or in {b.seasonYear}");
            }
            catch (Exception ex)
            {
                Check(false, $"{who}: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace?.Split('\n').FirstOrDefault()}");
            }
        }
    }
}

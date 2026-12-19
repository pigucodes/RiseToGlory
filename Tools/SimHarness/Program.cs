using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RiseToGlory.Core;

// Headless test harness: plays whole careers with a simple policy to check the core rules
// for crashes and balance. Usage: dotnet run -- [careers] [verboseCareers]
static class Program
{
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true, WriteIndented = false };
    internal static readonly string DataDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "Resources", "Data"));

    static int Main(string[] args)
    {
        if (args.Length > 1 && args[0] == "test" && args[1] == "squads")
            return SquadTests.Run(LoadDb(Path.Combine(DataDir)));
        if (args.Length > 1 && args[0] == "test" && args[1] == "manager")
            return ManagerTests.Run(LoadDb(DataDir));
        if (args.Length > 1 && args[0] == "test" && args[1] == "jobs")
            return JobTests.Run(LoadDb(DataDir));
        if (args.Length > 1 && args[0] == "test" && args[1] == "events")
            return EventTests.Run(LoadDb(DataDir));
        if (args.Length > 1 && args[0] == "test" && args[1] == "classicmanager")
            return ClassicManagerTests.Run(DataDir);
        if (args.Length > 0 && args[0] == "test")
        {
            int visual = VisualTests.Run(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "Resources", "Data")));
            int menu = MenuTests.Run();
            int offers = OfferTests.Run(LoadDb(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "Resources", "Data"))));
            int academies = AcademyTests.Run(LoadDb(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "Resources", "Data"))));
            string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
            int changelog = ChangelogTests.Run(Path.Combine(root, "Assets", "Resources", "Data"), Path.Combine(root, "ProjectSettings", "ProjectSettings.asset"));
            int seasonSim = SeasonSimTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            int radio = RadioTests.Run();
            int awards = AwardTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            int agent = AgentTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            int look = LookTests.Run(Environment.GetEnvironmentVariable("LOOK_PNG"));
            int intl = InternationalTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            int legacy = LegacyTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            int classics = ClassicsTests.Run(DataDir);
            int themes = ThemeTests.Run(root);
            int squads = SquadTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            int manager = ManagerTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            int classicManager = ClassicManagerTests.Run(DataDir);
            int events = EventTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            int jobs = JobTests.Run(LoadDb(Path.Combine(root, "Assets", "Resources", "Data")));
            return jobs | events | visual | menu | offers | academies | changelog | seasonSim | radio | awards | agent | look | intl | legacy | classics | themes | squads | manager | classicManager;
        }
        int careers = args.Length > 0 ? int.Parse(args[0]) : 200;
        int verbose = args.Length > 1 ? int.Parse(args[1]) : 1;
        string dataDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "Resources", "Data"));
        var db = LoadDb(dataDir);
        Console.WriteLine($"Loaded {db.Leagues.Count} leagues, {db.AllClubs.Count()} clubs, {db.Events.Count} events, {db.Cups.Count} cups, {db.Nations.Count} nations.");

        var positions = (Position[])Enum.GetValues(typeof(Position));
        // ACADEMY_LEAGUE=esp-1 (or usa-1, sau-1) starts every career in that country's academies.
        var startLeague = Environment.GetEnvironmentVariable("ACADEMY_LEAGUE");
        var top = (string.IsNullOrEmpty(startLeague) ? db.TopLeague : db.LeagueFile(startLeague)).clubs;
        var peakOvr = new List<int>();
        var capsPerCareer = new List<int>();
        int worldCups = 0, worldCupCareers = 0;
        var legacies = new List<int>();
        var retireAge = new List<int>();
        var topFlightSeasons = new List<int>();
        var stGoalsPerSeason = new List<float>();
        int releases = 0, poaches = 0, loans = 0, ticksShown = 0;
        var trophyCounts = new Dictionary<string, int>();
        var seasonWeeks = new List<int>();
        var cupGames = new List<int>();
        var foreignSeasons = 0;
        var winners = new Dictionary<string, int>();

        for (int i = 0; i < careers; i++)
        {
            var pos = positions[i % positions.Length];
            var player = Career.RollPlayer("Test Player", "England", pos, 16 + (i % 2), (uint)(1000 + i * 7919));
            var academy = top[i % top.Count].id;
            var career = Career.StartNew(db, player, academy, 2026, (uint)(55 + i * 104729));
            bool log = i < verbose;
            if (log) Console.WriteLine($"\n=== Career {i}: {pos}, age {player.age}, OVR {career.Overall}, potential {player.potential}, academy {academy} ===");

            int peak = career.Overall, guard = 0, topSeasons = 0;
            while (career.S.phase != Phase.Retired && guard++ < 5000)
            {
                switch (career.S.phase)
                {
                    case Phase.Training:
                        career.Train(PickTraining(career));
                        break;
                    case Phase.Event:
                        career.ResolveEvent(0);
                        break;
                    case Phase.Match:
                        career.PlayMatch();
                        if (Environment.GetEnvironmentVariable("TICKS") == "1" && log && career.S.status == CareerStatus.Professional && career.S.lastMatch.minutes > 0 && ticksShown++ < 2)
                        {
                            var lm = career.S.lastMatch;
                            Console.WriteLine($"\n--- Ticker: {career.TeamName(lm.homeId)} v {career.TeamName(lm.awayId)} ({lm.competition}{(lm.cup ? " " + lm.cupRound : "")}) final rating {lm.rating} ---");
                            foreach (var t in lm.ticks) Console.WriteLine($"{t.minute,3}' {t.home}-{t.away}  [{(t.rating > 0 ? t.rating.ToString("0.0") : " - ")}] {(t.mine ? "*" : " ")} {t.kind,-9} {t.text}");
                        }
                        peak = Math.Max(peak, career.Overall);
                        break;
                    case Phase.SeasonReview:
                        var rec = career.S.history.Last();
                        seasonWeeks.Add(career.S.calendar.Count);
                        if (career.S.status == CareerStatus.Professional) cupGames.Add(career.S.calendar.Count(s => s.cup));
                        if (career.S.status == CareerStatus.Professional && !career.S.competitionKey.StartsWith("eng")) foreignSeasons++;
                        foreach (var run in career.S.cups) if (!string.IsNullOrEmpty(run.winner)) { var k = run.cupId + ":" + run.winner; winners[k] = winners.TryGetValue(k, out var v) ? v + 1 : 1; }
                        if (career.S.status == CareerStatus.Professional && career.S.competitionKey == db.TopLeague.league.id) topSeasons++;
                        if (pos == Position.ST && career.S.status == CareerStatus.Professional && rec.appearances >= 20) stGoalsPerSeason.Add(rec.goals);
                        if (career.S.reviewNotes.Any(n => n.Contains("release"))) releases++;
                        if (career.S.offers.Any(o => o.type == OfferType.AcademyMove && o.headline.Contains("poach"))) poaches++;
                        if (log)
                        {
                            Console.WriteLine($"{rec.seasonYear} age {rec.age} {career.ClubName(rec.clubId),-12}{(rec.onLoan ? "(loan)" : "      ")} {rec.competition,-20} pos {rec.leaguePosition,2}  apps {rec.appearances,2} g {rec.goals,2} a {rec.assists,2} avg {rec.averageRating:0.00}  OVR {rec.overallStart}->{rec.overallEnd}");
                            foreach (var cl in career.CupStatusLines()) Console.WriteLine("      " + cl);
                            foreach (var o in career.S.offers) Console.WriteLine($"      offer: {o.type} {o.headline} | {o.detail}");
                        }
                        foreach (var o in career.S.offers.Where(o => o.type == OfferType.AcademyMove))
                            if (db.LeagueInfo(db.InitialLeagueOf(o.clubId))?.country != career.PathwayLeague.league.country)
                            {
                                Console.WriteLine($"Career {i}: academy offer from {o.clubId} outside {career.PathwayLeague.league.id}!");
                                return 1;
                            }
                        RoundTrip(db, ref career);
                        int choice = PickOffer(career);
                        if (choice >= 0 && career.S.offers[choice].type == OfferType.Loan) loans++;
                        if (choice < 0 && !career.StayPut()) choice = 0;
                        if (choice >= 0) career.AcceptOffer(choice);
                        break;
                }
            }
            if (guard >= 5000) { Console.WriteLine($"Career {i} did not finish!"); return 1; }
            foreach (var t in career.S.trophies) trophyCounts[t.name] = trophyCounts.TryGetValue(t.name, out var tc) ? tc + 1 : 1;
            if (log) Console.WriteLine($"Trophies: {string.Join(", ", career.S.trophies.Select(t => $"{t.name} {t.seasonYear}"))}");
            peakOvr.Add(peak);
            capsPerCareer.Add(career.S.international?.caps ?? 0);
            legacies.Add(career.LegacyRating);
            worldCups += career.S.trophies.Count(t => t.icon == "WorldCup");
            if (career.S.trophies.Any(t => t.icon == "WorldCup")) worldCupCareers++;
            retireAge.Add(career.S.player.age);
            topFlightSeasons.Add(topSeasons);
            if (log) Console.WriteLine($"Retired at {career.S.player.age}. Peak OVR {peak}. Top-flight seasons: {topSeasons}");
        }

        Console.WriteLine($"\n--- {careers} careers ---");
        Console.WriteLine($"Peak OVR: avg {peakOvr.Average():0.0}, min {peakOvr.Min()}, max {peakOvr.Max()}");
        Console.WriteLine($"Peak OVR >= 80: {peakOvr.Count(x => x >= 80) * 100.0 / careers:0}%   >= 85: {peakOvr.Count(x => x >= 85) * 100.0 / careers:0}%");
        Console.WriteLine($"Retire age: avg {retireAge.Average():0.0}, min {retireAge.Min()}, max {retireAge.Max()}");
        Console.WriteLine($"Caps: avg {capsPerCareer.Average():0.0}, careers with a cap {capsPerCareer.Count(x => x > 0) * 100.0 / careers:0}%, World Cups won {worldCups} (in {worldCupCareers * 100.0 / careers:0.0}% of careers)");
        Console.WriteLine($"Legacy: avg {legacies.Average():0.0}, min {legacies.Min()}, max {legacies.Max()}, club legend (63+) {legacies.Count(x => x >= 63) * 100.0 / careers:0}%, all-time great (85+) {legacies.Count(x => x >= 85) * 100.0 / careers:0.0}%");
        Console.WriteLine($"Top-flight seasons: avg {topFlightSeasons.Average():0.0}; careers with any: {topFlightSeasons.Count(x => x > 0) * 100.0 / careers:0}%");
        if (stGoalsPerSeason.Count > 0) Console.WriteLine($"Pro striker goals/season (20+ apps): avg {stGoalsPerSeason.Average():0.0}, max {stGoalsPerSeason.Max()}");
        Console.WriteLine($"Academy releases: {releases}, poach offers seen: {poaches}, loans taken: {loans}");
        Console.WriteLine($"Season length (weeks): avg {seasonWeeks.Average():0.0}, max {seasonWeeks.Max()}; pro cup slots/season avg {(cupGames.Count > 0 ? cupGames.Average() : 0):0.0}; pro seasons abroad: {foreignSeasons}");
        Console.WriteLine("Trophies won by players: " + string.Join(", ", trophyCounts.OrderByDescending(k => k.Value).Select(k => $"{k.Key} x{k.Value}")));
        foreach (var cup in db.Cups)
        {
            var top3 = winners.Where(k => k.Key.StartsWith(cup.id + ":")).OrderByDescending(k => k.Value).Take(4).Select(k => $"{k.Key.Split(':')[1]} {k.Value}");
            Console.WriteLine($"  {cup.name} most frequent winners: {string.Join(", ", top3)}");
        }
        return 0;
    }

    static string PickTraining(Career c)
    {
        var opts = c.TrainingOptions();
        if (opts.Count == 1) return opts[0].id;
        if (c.S.player.fitness < 45) return "rest";
        return c.S.week % 3 == 0 ? "drills" : opts[c.S.week % 2].id;
    }

    // Prefer the strongest club where the role is at least "Rotation player"; otherwise any; otherwise stay.
    internal static int PickOffer(Career c)
    {
        var offers = c.S.offers;
        int best = -1; double bestScore = double.MinValue;
        for (int i = 0; i < offers.Count; i++)
        {
            var o = offers[i];
            if (o.type == OfferType.Retire) continue;
            var club = c.Db.Club(o.clubId);
            double score = club.strength + (o.role == "Prospect" || o.role == "Squad player" ? -8 : 0) + (o.type == OfferType.Loan ? 3 : 0);
            if (o.type == OfferType.AcademyMove) score = club.academy - 20;
            if (score > bestScore) { bestScore = score; best = i; }
        }
        if (best < 0) return c.S.mustChooseOffer ? offers.FindIndex(o => o.type == OfferType.Retire) : -1;
        if (!c.S.mustChooseOffer && c.S.player.age >= 36 && offers.Any(o => o.type == OfferType.Retire)) return offers.FindIndex(o => o.type == OfferType.Retire);
        if (!c.S.mustChooseOffer)
        {
            var current = c.Club;
            if (current != null && bestScore <= current.strength) return -1;
        }
        return best;
    }

    static void RoundTrip(GameDatabase db, ref Career career)
    {
        string a = JsonSerializer.Serialize(career.S, Json);
        var copy = JsonSerializer.Deserialize<CareerState>(a, Json);
        string b = JsonSerializer.Serialize(copy, Json);
        if (a != b) throw new Exception("Save round-trip mismatch");
        career = new Career(db, copy);
    }

    /// <summary>A Classics era from Data/Eras/&lt;id&gt;, like GameData.LoadEra in the game. Null if the folder is missing.</summary>
    internal static GameDatabase LoadEra(string dataDir, string eraId)
    {
        string dir = Path.Combine(dataDir, "Eras", eraId);
        if (!File.Exists(Path.Combine(dir, "era.json"))) return null;
        T Read<T>(string path) where T : class => File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) : null;
        var era = Read<EraDef>(Path.Combine(dir, "era.json"));
        var leagues = Directory.Exists(Path.Combine(dir, "Leagues"))
            ? Directory.GetFiles(Path.Combine(dir, "Leagues"), "*.json").Select(f => JsonSerializer.Deserialize<LeagueFile>(File.ReadAllText(f), Json)).ToList()
            : new List<LeagueFile>();
        var events = Read<EventsFile>(Path.Combine(dataDir, "events.json")) ?? new EventsFile();
        var eraEvents = Read<EventsFile>(Path.Combine(dir, "events.json"));
        if (eraEvents != null) events.events.AddRange(eraEvents.events);
        return new GameDatabase(leagues, Read<NationsFile>(Path.Combine(dir, "nations.json")), events, Read<CupsFile>(Path.Combine(dir, "cups.json")),
            Read<TournamentsFile>(Path.Combine(dir, "tournaments.json")), Read<LegendsFile>(Path.Combine(dataDir, "legends.json")), era)
        {
            Squads = EraSquads(Path.Combine(dir, "squads.json")),
        };
    }

    static readonly Dictionary<string, SquadDatabase> eraSquadCache = new Dictionary<string, SquadDatabase>();

    static SquadDatabase EraSquads(string path)
    {
        if (eraSquadCache.TryGetValue(path, out var c)) return c;
        SquadDatabase db = null;
        if (File.Exists(path))
        {
            var f = JsonSerializer.Deserialize<EraPeopleFile>(File.ReadAllText(path), Json);
            if (f?.players != null && f.players.Count > 0) db = new SquadDatabase(null, null, null) { EraPeople = f.players };
        }
        return eraSquadCache[path] = db;
    }

    internal static GameDatabase LoadDb(string dir)
    {
        var leagues = Directory.GetFiles(Path.Combine(dir, "Leagues"), "*.json")
            .Select(f => JsonSerializer.Deserialize<LeagueFile>(File.ReadAllText(f), Json)).ToList();
        var nations = JsonSerializer.Deserialize<NationsFile>(File.ReadAllText(Path.Combine(dir, "nations.json")), Json);
        var events = JsonSerializer.Deserialize<EventsFile>(File.ReadAllText(Path.Combine(dir, "events.json")), Json);
        var cups = JsonSerializer.Deserialize<CupsFile>(File.ReadAllText(Path.Combine(dir, "cups.json")), Json);
        var tournaments = JsonSerializer.Deserialize<TournamentsFile>(File.ReadAllText(Path.Combine(dir, "tournaments.json")), Json);
        var legends = JsonSerializer.Deserialize<LegendsFile>(File.ReadAllText(Path.Combine(dir, "legends.json")), Json);
        return new GameDatabase(leagues, nations, events, cups, tournaments, legends) { Squads = LoadSquads(dir) };
    }

    static readonly Dictionary<string, SquadDatabase> squadCache = new Dictionary<string, SquadDatabase>();

    /// <summary>Real squads from Data/Squads (read once per folder; they are never changed in place).</summary>
    internal static SquadDatabase LoadSquads(string dir)
    {
        var folder = Path.Combine(dir, "Squads");
        if (squadCache.TryGetValue(folder, out var cached)) return cached;
        SquadDatabase db = null;
        if (Directory.Exists(folder))
        {
            var leagues = new List<SquadFile>();
            SquadFile free = null;
            WorldFile world = null;
            foreach (var f in Directory.GetFiles(folder, "*.json"))
            {
                var name = Path.GetFileNameWithoutExtension(f);
                var text = File.ReadAllText(f);
                if (name == "free-agents") free = JsonSerializer.Deserialize<SquadFile>(text, Json);
                else if (name == "world") world = JsonSerializer.Deserialize<WorldFile>(text, Json);
                else leagues.Add(JsonSerializer.Deserialize<SquadFile>(text, Json));
            }
            if (leagues.Count > 0) db = new SquadDatabase(leagues, free, world);
        }
        return squadCache[folder] = db;
    }
}

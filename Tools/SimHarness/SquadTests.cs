using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Real squads: the shipped data, your rival for the shirt, named scorers, and a world that ages and moves.</summary>
static class SquadTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static Career Pro(GameDatabase db, string clubId, Position pos, int stats, uint seed = 11)
    {
        var c = Career.StartNew(db, Career.RollPlayer("T", "England", pos, 16, seed), "AVL", 2026, seed);
        foreach (Stat s in Enum.GetValues(typeof(Stat))) c.S.player.attributes.Set(s, stats);
        c.S.player.age = 22;
        c.S.status = CareerStatus.Professional;
        c.S.clubId = clubId;
        c.S.contract = new Contract { clubId = clubId, kind = "Professional", role = "Starter", wage = 10000, endYear = 2029 };
        c.RestartSeason();
        return c;
    }

    public static int Run(GameDatabase db)
    {
        failures = 0;
        var sq = db.Squads;
        Check(sq != null, "Data/Squads loads");
        if (sq == null) return 1;

        // ---- The shipped data
        var nations = new HashSet<string>(db.Nations);
        int players = 0, knownNation = 0;
        foreach (var c in db.AllClubs)
        {
            var list = sq.ByClub.TryGetValue(c.id, out var l) ? l : new List<SquadPlayer>();
            Check(list.Count >= 18, $"{c.name} has a squad of 18+, got {list.Count}");
            Check(list.Count(p => p.pos == "GK") >= 2, $"{c.name} has two keepers");
            float xi = People.BestEleven(list);
            Check(Math.Abs(xi - c.strength) <= 8.5f, $"{c.name}'s best eleven ({xi:0.0}) is near its strength {c.strength}");
            foreach (var p in list)
            {
                players++;
                if (nations.Contains(p.nation)) knownNation++;
                Check(p.ovr >= 40 && p.ovr <= 94 && p.pot >= p.ovr, $"{p.name}: rating {p.ovr}/{p.pot} in range");
                Check(Enum.TryParse<Position>(p.pos, out _), $"{p.name}: position {p.pos} is a game position");
                Check(p.born != null && p.born.Length == 10, $"{p.name}: date of birth {p.born}");
            }
        }
        Check(players > 4000, $"thousands of real players, got {players}");
        Check(knownNation >= players * 0.97, $"97% of players have a nation the game knows ({knownNation}/{players})");
        var ids = sq.ByClub.Values.SelectMany(l => l).Concat(sq.FreeAgents).Concat(sq.WorldByClub.Values.SelectMany(l => l)).Select(p => p.id).ToList();
        Check(ids.Count == ids.Distinct().Count(), "every player id is unique");
        Check(sq.FreeAgents.Count >= 150, $"a pool of real free agents, got {sq.FreeAgents.Count}");
        Check(sq.FreeAgents.All(p => string.IsNullOrEmpty(p.clubId)), "free agents have no club");
        Check(!sq.FreeAgents.Any(p => p.name == "Diogo Jota"), "no players who have died");
        Check(sq.WorldClubs.Count >= 200, $"clubs abroad to sign from, got {sq.WorldClubs.Count}");
        Check(sq.WorldClubs.Values.All(w => !db.AllClubs.Any(c => c.id == w.id)), "clubs abroad aren't game clubs");
        Check(sq.ByClub["ARS"].Any(p => p.name == "Bukayo Saka"), "Saka plays for Arsenal");

        // ---- A career's copy
        var c1 = Pro(db, "ARS", Position.ST, 70);
        Check(c1.People != null && c1.People.players.Count >= players, "a new career copies every squad");
        var rival = c1.Rival;
        Check(rival != null && rival.Position == Position.ST && rival.clubId == "ARS", $"your rival is an Arsenal striker, got {rival?.name} {rival?.pos}");
        Check(c1.Teammates().Count == c1.People.Squad("ARS").Count, "teammates are the club's squad");
        Check(c1.People.players.First(p => p.name == "Bukayo Saka") != sq.ByClub["ARS"].First(p => p.name == "Bukayo Saka"), "the career changes its own copy, not the shipped data");

        // A 70-rated striker barely gets a game ahead of an elite rival; a 95-rated one starts
        int StartsOf(int stats)
        {
            var c = Pro(db, "ARS", Position.ST, stats, 5);
            int starts = 0;
            for (int i = 0; i < 12 && c.S.phase != Phase.SeasonReview; i++)
            {
                while (c.S.phase == Phase.Event) c.ResolveEvent(0);
                if (c.S.phase == Phase.Training) c.Train("rest");
                while (c.S.phase == Phase.Event) c.ResolveEvent(0);
                if (c.S.phase == Phase.Match) { c.PlayMatch(); if (c.S.lastMatch.selection == Selection.Starter) starts++; }
            }
            return starts;
        }
        int weak = StartsOf(70), strong = StartsOf(97);
        Check(strong > weak + 4, $"beating your rival wins you the shirt: 97-rated starts {strong}, 70-rated {weak}");

        // Named scorers in the match feed
        var c2 = Pro(db, "MCI", Position.CB, 80, 9);
        bool named = false;
        for (int i = 0; i < 15 && !named && c2.S.phase != Phase.SeasonReview; i++)
        {
            while (c2.S.phase == Phase.Event) c2.ResolveEvent(0);
            if (c2.S.phase == Phase.Training) c2.Train("rest");
            while (c2.S.phase == Phase.Event) c2.ResolveEvent(0);
            if (c2.S.phase == Phase.Match)
            {
                c2.PlayMatch();
                named = c2.S.lastMatch.ticks.Any(t => t.kind == TickKind.Goal && !t.mine && c2.Teammates("MCI").Concat(c2.People.players).Any(p => t.text.Contains(p.Surname) && p.Surname.Length > 2));
            }
        }
        Check(named, "goals in the ticker name a real scorer");

        // ---- Ten summers
        var s = People.Start(db, 2026);
        var rng = new Rng(Rng.Seeded(42));
        var saka = s.players.First(p => p.name == "Bukayo Saka");
        int sakaStart = saka.ovr;
        var veterans = s.players.Where(p => p.AgeIn(2026) >= 36).Select(p => p.id).ToList();
        for (int y = 2027; y <= 2036; y++) People.NewSeason(s, db, rng, y);
        Check(veterans.Count > 0 && veterans.All(id => s.Find(id) == null), "everyone 36+ has retired ten years later");
        var sakaNow = s.Find(saka.id);
        Check(sakaNow == null || sakaNow.ovr < sakaStart, $"Saka at 35 is past his best ({sakaNow?.ovr} vs {sakaStart})");
        foreach (var c in db.AllClubs)
        {
            var list = s.Squad(c.id);
            Check(list.Count >= 18 && list.Count(p => p.pos == "GK") >= 1, $"{c.name} still has a squad in 2036 ({list.Count})");
            float drift = s.BestEleven(c.id) - s.BaseLevel(c.id);
            Check(Math.Abs(drift) <= 6f, $"{c.name} stays near its level over ten years (drift {drift:+0.0;-0.0})");
        }
        Check(s.players.Count(p => p.id.StartsWith("r")) > 500, "youngsters come through to replace the retired");
        Check(s.players.Count < 12000, $"the world doesn't grow without end ({s.players.Count})");

        // Saves keep the squads
        var json = System.Text.Json.JsonSerializer.Serialize(c1.S, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
        var back = System.Text.Json.JsonSerializer.Deserialize<CareerState>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
        Check(back.people.players.Count == c1.People.players.Count, "squads survive a save");
        var reloaded = new Career(db, back);
        Check(reloaded.Rival?.id == c1.Rival?.id, "your rival survives a save");

        // Classics careers have no squads
        Console.WriteLine(failures == 0 ? "SquadTests: all passed" : $"SquadTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }
}

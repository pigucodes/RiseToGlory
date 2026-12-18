using System;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Academies outside England: La Liga, MLS and the Saudi Pro League.</summary>
static class AcademyTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static Career Start(GameDatabase db, string academy)
    {
        var p = Career.RollPlayer("Test", "England", Position.ST, 16, 99);
        return Career.StartNew(db, p, academy, 2026, 7);
    }

    public static int Run(GameDatabase db)
    {
        failures = 0;
        var ids = db.PathwayLeagues.Select(l => l.league.id).ToList();
        Check(ids.Contains("eng-1") && ids.Contains("esp-1") && ids.Contains("usa-1") && ids.Contains("sau-1") && ids.Contains("ita-1"), "five academy leagues: " + string.Join(",", ids));
        var juv = Career.StartNew(db, Career.RollPlayer("T", "Italy", Position.ST, 16, 3), "JUV", 2026, 4);
        Check(juv.PathwayLeague.league.id == "ita-1" && juv.S.competitionClubs.All(id => db.InitialLeagueOf(id) == "ita-1"), "Italian academy plays in an Italian youth league");
        Check(db.TopLeague.league.id == "eng-1", "Premier League stays the default academy league");

        var bcn = Start(db, "BCN");
        Check(bcn.S.competitionName == "División de Honor Juvenil", "Barcelona youth play the Spanish youth league, got " + bcn.S.competitionName);
        Check(bcn.S.competitionClubs.All(id => db.InitialLeagueOf(id) == "esp-1"), "Spanish youth league has only Spanish clubs");
        Check(bcn.AcademyClubs().All(c => db.InitialLeagueOf(c.id) == "esp-1"), "poaching and releases stay in Spain");

        var phi = Start(db, "PHI");
        Check(phi.S.competitionName == "MLS NEXT", "Philadelphia youth play MLS NEXT, got " + phi.S.competitionName);
        int mlsRounds = phi.S.fixtures.Max(f => f.round) + 1;   // S.rounds counts weeks, international breaks included
        Check(mlsRounds == 34, $"MLS season is 34 matches, got {mlsRounds}");
        Check(phi.S.fixtures.All(f => f.round < 34), "no fixtures beyond the 34th round");
        foreach (var id in phi.S.competitionClubs)
        {
            int games = phi.S.fixtures.Count(f => f.home == id || f.away == id);
            Check(games == 34, $"{id} plays 34 games, got {games}");
            if (games != 34) break;
        }

        var hil = Start(db, "HIL");
        Check(hil.S.competitionName == "Saudi U19 League", "Al-Hilal youth play the Saudi youth league, got " + hil.S.competitionName);

        // An old save has no academy league recorded: it stays on the Premier League pathway.
        var avl = Start(db, "AVL");
        avl.S.academyLeagueId = null;
        var reloaded = new Career(db, avl.S);
        Check(reloaded.PathwayLeague.league.id == "eng-1", "old save defaults to the Premier League");

        Console.WriteLine(failures == 0 ? "AcademyTests: all passed" : $"AcademyTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }
}

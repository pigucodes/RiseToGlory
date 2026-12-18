using System;
using System.Linq;
using RiseToGlory.Core;

/// <summary>The "Sim season" button: plays out the rest of a season and stops at the review.</summary>
static class SeasonSimTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static Career Start(GameDatabase db, uint seed)
    {
        var p = Career.RollPlayer("Test", "England", Position.CM, 16, seed);
        return Career.StartNew(db, p, "AVL", 2026, seed);
    }

    public static int Run(GameDatabase db)
    {
        failures = 0;

        // From the first week: a whole season, then the review.
        var c = Start(db, 11);
        int weeks = c.SimulateRestOfSeason();
        Check(c.S.phase == Phase.SeasonReview, $"stops at the season review, got {c.S.phase}");
        Check(c.S.history.Count == 1, $"exactly one season recorded, got {c.S.history.Count}");
        Check(weeks > 20, $"simulated a full season of weeks, got {weeks}");
        int leagueRounds = c.S.fixtures.Max(f => f.round) + 1;   // S.rounds counts weeks, international breaks included
        Check(c.S.table.All(r => r.played == leagueRounds), "every league fixture was played");

        // Already at the review: nothing happens, offers wait for the player.
        int offers = c.S.offers.Count;
        Check(c.SimulateRestOfSeason() == 0 && c.S.phase == Phase.SeasonReview && c.S.offers.Count == offers, "does nothing at the season review");

        // Mid-season: keeps the player's last training focus.
        var m = Start(db, 12);
        m.Train("athletic");
        while (m.S.phase == Phase.Event) m.ResolveEvent(0);
        m.PlayMatch();
        m.SimulateRestOfSeason();
        Check(m.S.phase == Phase.SeasonReview, "mid-season sim also stops at the review");
        Check(m.S.lastTraining.focus == "Athletic" || m.S.lastTraining.focus == "Rest" || m.S.lastTraining.focus == "Rehab",
            $"repeats the last training focus (or rests/rehabs), last was {m.S.lastTraining.focus}");

        Console.WriteLine(failures == 0 ? "SeasonSimTests: all passed" : $"SeasonSimTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }
}

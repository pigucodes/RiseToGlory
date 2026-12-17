using System;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Golden Boot and Ballon d'Or: who can win them and how likely.</summary>
static class AwardTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static AwardInputs Star() => new AwardInputs
    {
        overall = 90, reputation = 90, appearances = 36, averageRating = 7.6f, goals = 30, assists = 10,
        eliteLeague = true, wonLeague = true, wonChampionsLeague = true,
    };

    public static int Run(GameDatabase db)
    {
        failures = 0;
        Check(SeasonAwards.GoldenBootChance(18, 38) == 0, "18 league goals never wins the Golden Boot");
        Check(SeasonAwards.GoldenBootChance(24, 38) > 0.3 && SeasonAwards.GoldenBootChance(24, 38) < 0.8, $"24 goals is a coin flip, got {SeasonAwards.GoldenBootChance(24, 38):0.00}");
        Check(SeasonAwards.GoldenBootChance(30, 38) == 1, "30 league goals always wins");
        Check(SeasonAwards.GoldenBootChance(27, 46) < SeasonAwards.GoldenBootChance(27, 38), "a longer season needs more goals");

        Check(SeasonAwards.BallonDorChance(Star()) >= 0.85, $"a treble-winning 30-goal star is the favourite, got {SeasonAwards.BallonDorChance(Star()):0.00}");
        var good = Star(); good.overall = 86; good.reputation = 80; good.averageRating = 7.3f; good.goals = 18; good.assists = 8; good.wonLeague = good.wonChampionsLeague = false;
        Check(SeasonAwards.BallonDorChance(good) == 0, $"a good-not-great season can't win, got {SeasonAwards.BallonDorChance(good):0.00}");
        var saudi = Star(); saudi.eliteLeague = false;
        Check(SeasonAwards.BallonDorChance(saudi) == 0, "only players in an elite league can win");
        var benched = Star(); benched.appearances = 12;
        Check(SeasonAwards.BallonDorChance(benched) == 0, "needs a full season of appearances");

        // Elite leagues come from the data (average club strength), not a hard-coded list.
        Check(SeasonAwards.IsEliteLeague(db, "eng-1") && SeasonAwards.IsEliteLeague(db, "esp-1"), "Premier League and La Liga are elite");
        Check(!SeasonAwards.IsEliteLeague(db, "sau-1") && !SeasonAwards.IsEliteLeague(db, "usa-1") && !SeasonAwards.IsEliteLeague(db, "eng-2"), "Saudi, MLS and Championship are not");

        var c = Career.StartNew(db, Career.RollPlayer("T", "England", Position.ST, 16, 3), "AVL", 2026, 3);
        var names = c.WinnableTrophies().Select(t => t.Key).ToList();
        Check(names.Contains("Ballon d'Or") && names.Contains("Golden Boot"), "cabinet lists the Ballon d'Or and Golden Boot");

        // Saudi clubs pay more: a per-league wage multiplier in the data.
        var hil = db.Club("HIL"); var avl = db.Club("AVL");
        Check(c.WageAt("HIL") >= 2 * Career.ProWage(c.Overall, hil.reputation), $"Saudi wages at least double, got {c.WageAt("HIL")} vs {Career.ProWage(c.Overall, hil.reputation)}");
        Check(c.WageAt("AVL") == Career.ProWage(c.Overall, avl.reputation), "Premier League wages unchanged");

        Console.WriteLine(failures == 0 ? "AwardTests: all passed" : $"AwardTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }
}

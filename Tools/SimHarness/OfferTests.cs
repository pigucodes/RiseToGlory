using System;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Who bids for a professional player at the end of a season.</summary>
static class OfferTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    public static int Run(GameDatabase db)
    {
        failures = 0;
        EliteUnknownPlayerStillGetsBidders(db);
        EliteBiddersAreTheStrongestClubs(db);
        NormalPlayerWindowUnchanged(db);
        Console.WriteLine(failures == 0 ? "OfferTests: all passed" : $"OfferTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    // The bug: a 99-rated player at Villa got no offers because no club is rated 94+.
    static void EliteUnknownPlayerStillGetsBidders(GameDatabase db)
    {
        var t = Career.TransferTargets(db.AllClubs, "AVL", 99, 20).ToList();
        Check(t.Count >= 5, $"99-rated player has bidders (got {t.Count})");
    }

    static void EliteBiddersAreTheStrongestClubs(GameDatabase db)
    {
        int best = db.AllClubs.Max(c => c.strength);
        var t = Career.TransferTargets(db.AllClubs, "AVL", 99, 20).ToList();
        Check(t.All(c => c.strength >= best - 6), "99-rated player's bidders are all elite clubs");
        Check(t.All(c => c.id != "AVL"), "your own club never bids");
    }

    // A normal career keeps the old window: strength from ovr-5 to ovr+3.
    static void NormalPlayerWindowUnchanged(GameDatabase db)
    {
        var t = Career.TransferTargets(db.AllClubs, "AVL", 70, 60).ToList();
        Check(t.Count > 0 && t.All(c => c.strength >= 65 && c.strength <= 73), "70-rated player's bidders stay between 65 and 73");
    }
}

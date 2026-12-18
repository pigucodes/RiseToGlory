using System;
using System.Linq;
using System.Text.Json;
using RiseToGlory.Core;

/// <summary>Career records, milestones and the legacy rating that compares a career with real greats.</summary>
static class LegacyTests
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
        LegendsRateSensibly(db);
        CareerLegacy(db);
        Milestones(db);
        Console.WriteLine(failures == 0 ? "LegacyTests: all passed" : $"LegacyTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    static int R(GameDatabase db, string name) => Legacy.Rating(Legacy.Of(db.Legends.First(l => l.name == name)));

    static void LegendsRateSensibly(GameDatabase db)
    {
        Check(db.Legends.Count >= 40, $"at least 40 legends (got {db.Legends.Count})");
        foreach (var l in db.Legends)
        {
            int r = Legacy.Rating(Legacy.Of(l));
            Check(new[] { "GK", "DEF", "MID", "FWD" }.Contains(l.position), $"{l.name}: position group {l.position}");
            Check(r >= 50 && r <= 99, $"{l.name}: legacy {r} between 50 and 99");
        }
        Check(R(db, "Lionel Messi") >= 95 && R(db, "Lionel Messi") == db.Legends.Max(l => Legacy.Rating(Legacy.Of(l))), "Messi rates highest, 95+");
        Check(R(db, "Cristiano Ronaldo") >= 93, "Ronaldo 93+: " + R(db, "Cristiano Ronaldo"));
        Check(R(db, "Gianluigi Buffon") >= 75 && R(db, "Paolo Maldini") >= 75, $"keepers and defenders aren't punished for few goals (Buffon {R(db, "Gianluigi Buffon")}, Maldini {R(db, "Paolo Maldini")})");
        Check(R(db, "Lionel Messi") > R(db, "Steven Gerrard"), "Messi above Gerrard");
        Check(Legacy.Group(Position.ST) == "FWD" && Legacy.Group(Position.CB) == "DEF" && Legacy.Group(Position.CM) == "MID" && Legacy.Group(Position.GK) == "GK", "position groups");
        Check(Legacy.Title(97).Length > 0 && Legacy.Title(97) != Legacy.Title(30), "titles differ by rating");
    }

    /// <summary>Plays a whole career with simple choices: stay or take the first offer, retire at 34.</summary>
    static Career PlayCareer(GameDatabase db, uint seed, int stats = 0)
    {
        var p = Career.RollPlayer("Legacy Test", "England", Position.ST, 16, seed);
        var c = Career.StartNew(db, p, "AVL", 2026, seed);
        if (stats > 0) foreach (Stat s in Enum.GetValues(typeof(Stat))) c.S.player.attributes.Set(s, stats);
        int guard = 0;
        while (c.S.phase != Phase.Retired && guard++ < 300)
        {
            if (c.S.phase != Phase.SeasonReview) { c.SimulateRestOfSeason(); continue; }
            int retire = c.S.offers.FindIndex(o => o.type == OfferType.Retire);
            if (retire >= 0 && c.S.player.age >= 34) { c.AcceptOffer(retire); continue; }
            if (!c.StayPut())
            {
                int pick = c.S.offers.FindIndex(o => o.type != OfferType.Retire);
                c.AcceptOffer(pick >= 0 ? pick : retire);
            }
        }
        return c;
    }

    static void CareerLegacy(GameDatabase db)
    {
        var rookie = Career.StartNew(db, Career.RollPlayer("Rookie", "England", Position.ST, 16, 3), "AVL", 2026, 3);
        Check(rookie.LegacyRating <= 15, "a 16-year-old's legacy is tiny: " + rookie.LegacyRating);

        var c = PlayCareer(db, 77);
        Check(c.S.phase == Phase.Retired, "the career ends in retirement");
        var inputs = c.LegacyInputs();
        int seniorApps = c.S.history.Where(h => !h.youth).Sum(h => h.appearances);
        Check(c.S.history.Any(h => h.youth), "academy seasons are marked youth");
        Check(inputs.apps == seniorApps && inputs.goals == c.S.history.Where(h => !h.youth).Sum(h => h.goals), $"legacy counts senior club apps and goals only ({inputs.apps} v {seniorApps})");
        Check(inputs.leagueTitles == c.S.trophies.Count(t => t.kind == "league"), "league titles counted");
        Check(inputs.caps == c.S.international.caps, "caps counted");

        var st = c.LegacyStanding();
        Check(st.rating == c.LegacyRating && st.rank >= 1 && st.rank <= db.Legends.Count + 1 && st.of == db.Legends.Count, $"rank {st.rank} of {st.of}");
        Check(st.above == null || Legacy.Rating(Legacy.Of(st.above)) >= st.rating, "the legend above rates at least as high");
        Check(st.below == null || Legacy.Rating(Legacy.Of(st.below)) <= st.rating, "the legend below rates no higher");
        Check(st.mostLike != null && st.mostLike.position == "FWD", "most like a forward, for a striker");
        Console.WriteLine($"  sample career: legacy {st.rating} ({Legacy.Title(st.rating)}), rank {st.rank} of {st.of}, most like {st.mostLike?.name}");
    }

    static void Milestones(GameDatabase db)
    {
        var star = PlayCareer(db, 91, 95);
        var keys = star.S.milestones.Select(m => m.key).ToList();
        Check(keys.Contains("goals:100") && keys.Contains("apps:100"), "a 95-rated striker reaches 100 goals and 100 games: " + string.Join(",", keys));
        Check(keys.Contains("caps:1") && keys.Contains("trophy:first"), "international debut and first senior trophy milestones");
        Check(keys.Distinct().Count() == keys.Count, "no milestone twice");
        Check(star.S.news.Count > 0 && star.S.milestones.All(m => !string.IsNullOrEmpty(m.text) && m.seasonYear >= 2026), "milestones have text and a season");

        // A reload mid-career doesn't repeat milestones
        var p = Career.RollPlayer("Reload", "England", Position.ST, 16, 5);
        var c = Career.StartNew(db, p, "AVL", 2026, 5);
        foreach (Stat s in Enum.GetValues(typeof(Stat))) c.S.player.attributes.Set(s, 95);
        c.SimulateRestOfSeason();
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var copy = new Career(db, JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(c.S, opts), opts));
        copy.StayPut();
        copy.SimulateRestOfSeason();
        var k2 = copy.S.milestones.Select(m => m.key).ToList();
        Check(k2.Distinct().Count() == k2.Count, "no repeats after a reload");

        // Old saves have no milestones list
        c.S.milestones = null;
        try { c.StayPut(); c.SimulateRestOfSeason(); Check(c.S.milestones != null, "old save starts a milestone list"); }
        catch (Exception e) { Check(false, "old save threw " + e.Message); }
    }
}

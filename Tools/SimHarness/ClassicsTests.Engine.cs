using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;

static partial class ClassicsTests
{
    static void EngineTests()
    {
        DecadeLookups();
        ModernUnchanged();
        SnapshotSteps();
        DissolvedNation();
        EraEventsCupsMoneyAwards();
        LegendStart();
        CupYears();
        EliteByMembers();
    }

    /// <summary>In an era a league is elite by the clubs in it that year, not every club its file names.</summary>
    static void EliteByMembers()
    {
        var db = MiniEra();
        var l1 = db.LeagueFile("l1");
        foreach (var c in l1.clubs) foreach (var d in c.decades) d.strength = 80;
        l1.clubs.First(c => c.id == "e").decades.ForEach(d => d.strength = 20);   // e: weak, only in the 1960s list
        db.ApplyEraYear(1955);
        Check(SeasonAwards.IsEliteLeague(db, "l1"), "1955: a weak club outside the league doesn't drag it down");
        db.ApplyEraYear(1965);
        Check(!SeasonAwards.IsEliteLeague(db, "l1"), "1965: the weak club is in it now");
    }

    /// <summary>Cups that only existed in some years (the League Cup from 1960), and South America's continental cup.</summary>
    static void CupYears()
    {
        var def = new CupDef { id = "lc", name = "League Cup", fromYear = 1960, untilYear = 1999 };
        Check(!def.ActiveIn(1959) && def.ActiveIn(1960) && def.ActiveIn(1999) && !def.ActiveIn(2000), "a cup runs only in its years");
        Check(new CupDef().ActiveIn(1900) && new CupDef().ActiveIn(2100), "a cup with no years always runs");
        Check(new CupDef { country = "Europe" }.Continental && new CupDef { country = "South America" }.Continental && !new CupDef { country = "England" }.Continental, "continental cups: Europe and South America");

        var db = MiniEra();
        db.Cups.Add(new CupDef { id = "lc", name = "League Cup", leagueIds = new List<string> { "l1" }, fromYear = 1960 });
        var p = Career.RollPlayer("Cup", "England", Position.ST, 16, 3);
        Check(!Career.StartNew(db, p, "a", 1958, 3).S.cups.Any(r => r.cupId == "lc"), "no League Cup in 1958");
        Check(Career.StartNew(db, Career.RollPlayer("Cup", "England", Position.ST, 16, 3), "a", 1961, 3).S.cups.Any(r => r.cupId == "lc"), "a League Cup in 1961");
    }

    static void LegendStart()
    {
        var db = MiniEra();
        var l = db.Era.legends[0];   // peak 95, born 1940, starts 1956 at f
        var p = Career.RollLegend(l, 5);
        Check(p.age == 16 && p.potential == 95, $"legend age 16 and potential 95, got {p.age} / {p.potential}");
        Check(p.potentialLow == 93 && p.potentialHigh == 97, "scouts see 93-97");
        Check(p.name == l.name && p.nation == "Brazil" && p.position == Position.ST, "legend's name, nation and position");
        double typical = Enumerable.Range(0, 200).Select(i => Ratings.Overall(Career.RollPlayer("x", "Brazil", Position.ST, 16, (uint)(1000 + i)).attributes, Position.ST)).Average();
        int legendOvr = Ratings.Overall(p.attributes, Position.ST);
        Check(legendOvr > typical + 3, $"a 95-peak legend starts well above a typical prospect: {legendOvr} vs {typical:0.0}");

        var c = Career.StartLegend(db, l, 5);
        Check(c.S.seasonYear == 1956 && c.S.clubId == "f" && c.S.legendName == "Pelé" && c.S.status == CareerStatus.Academy, "legend career starts 1956 at f as Pelé");
        Check(c.S.eraId == "mini", "legend career carries the era");
        Check(c.S.news.Any(n => n.Contains("History is waiting.")), "legend start news");

        bool threw = false;
        try { Career.StartLegend(db, new PlayableLegend { name = "Nobody", nation = "Brazil", position = "ST", birthYear = 1940, startYear = 1956, clubId = "nowhere", peak = 90 }, 1); }
        catch (ArgumentException e) { threw = e.Message.Contains("Nobody"); }
        Check(threw, "a legend at a club outside the pathway leagues is refused by name");
    }

    internal static Career MiniCareer(int year, string club = "a", string nation = "England", uint seed = 7)
    {
        var db = MiniEra();
        var p = Career.RollPlayer("Classic", nation, Position.ST, 16, seed);
        return Career.StartNew(db, p, club, year, seed);
    }

    static string Json(object o) => System.Text.Json.JsonSerializer.Serialize(o, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });

    /// <summary>Review focus 1: a present-day career is untouched by the era machinery.</summary>
    static void ModernUnchanged()
    {
        var db = Program.LoadDb(Program.DataDir);
        var c = Career.StartNew(db, Career.RollPlayer("Modern", "England", Position.CM, 16, 3), "AVL", 2026, 3);
        Check(c.S.eraId == "" && c.S.snapshot == 0, "modern career: no era id, no snapshot");
        Check(c.WageScale == 1f && c.FeeScale == 1f, "modern career: money scale 1");
        Check(c.BallonDorEligible(), "modern career: anyone can win the Ballon d'Or");
        Check(c.S.contract.wage == 150, "modern scholarship wage unchanged (150), got " + c.S.contract.wage);
        foreach (var l in db.Leagues)
            Check(c.S.leagues.First(m => m.leagueId == l.league.id).clubIds.SequenceEqual(l.clubs.Select(x => x.id)), "modern memberships are every club: " + l.league.id);
        c.SimulateRestOfSeason();
        string before = Json(c.S);
        c.EnterSeasonYear();
        Check(Json(c.S) == before, "modern: entering a season year changes nothing");
    }

    static void SnapshotSteps()
    {
        var c = MiniCareer(1958);
        Check(c.S.eraId == "mini" && c.S.snapshot == 1950, "era career records its era and snapshot");
        Check(c.Db.Club("a").strength == 80, "1958: club a at its 1950s level");
        Check(c.S.leagues.First(m => m.leagueId == "l1").clubIds.SequenceEqual(new[] { "a", "b", "c", "d" }), "1958: l1 starts with its 1950s clubs");

        // Review focus 3: the player's club (a) isn't in the 1960s list but stays in its league.
        c.S.seasonYear = 1960;
        c.EnterSeasonYear();
        var l1 = c.S.leagues.First(m => m.leagueId == "l1").clubIds;
        Check(c.Db.Club("a").strength == 70 && c.S.snapshot == 1960, "1960: snapshot applied");
        Check(l1.Contains("a") && l1.Contains("e") && l1.Contains("b"), "1960: the player's club stays, e joins: " + string.Join(",", l1));
        var all = c.S.leagues.SelectMany(m => m.clubIds).ToList();
        Check(all.Count == all.Distinct().Count(), "no club in two leagues");
        Check(c.S.news.Any(n => n.Contains("A new decade dawns.")), "1960 headline posted");

        // Loading the save re-applies the year (a fresh database starts at base values).
        var copy = System.Text.Json.JsonSerializer.Deserialize<CareerState>(Json(c.S), new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
        var loaded = new Career(MiniEra(), copy);
        Check(loaded.Db.Club("a").strength == 70, "a loaded 1960 save sees 1960s strengths");
    }

    /// <summary>Review focus 4: a nation dissolves mid-career.</summary>
    static void DissolvedNation()
    {
        var c = MiniCareer(1989, "a", "Old Land");
        c.S.international.caps = 5;
        c.S.international.goals = 2;
        c.S.seasonYear = 1990;
        c.EnterSeasonYear();
        Check(c.S.player.nation == "Old Land", "1990: still Old Land");
        c.S.seasonYear = 1991;
        c.EnterSeasonYear();
        Check(c.S.player.nation == "New Land", "1991: now New Land, got " + c.S.player.nation);
        Check(c.S.international.caps == 5 && c.S.international.goals == 2, "caps and goals carry over");
        Check(c.S.news.Any(n => n.Contains("Old Land") && n.Contains("New Land")), "news names both nations");
        bool threw = false;
        try { var _ = c.CalledUp; var __ = c.InternationalStatus; } catch { threw = true; }
        Check(!threw, "call-up check doesn't throw after the switch");
        c.S.seasonYear = 1992;
        c.EnterSeasonYear();
        Check(c.S.news.Count(n => n.Contains("Old Land") && n.Contains("New Land")) == 1, "the switch happens once");

        // A dissolved nation with no successor has no national team.
        var d = MiniCareer(1989, "a", "Old Land");
        d.Db.NationByName("Old Land").successor = "";
        d.S.seasonYear = 1991;
        d.EnterSeasonYear();
        Check(d.MyNationTeam == null && !d.CalledUp, "no successor: no national team, no call-up");

        // Played through the 1990 summer: the season after starts with the new nation.
        var e = MiniCareer(1989, "a", "Old Land", 21);
        PlayToYear(e, 1991);
        Check(e.S.player.nation == "New Land", "after the 1990 summer the player plays for New Land, got " + e.S.player.nation);
    }

    /// <summary>Plays whole seasons (staying put where possible) until the season starting in `year`.</summary>
    internal static void PlayToYear(Career c, int year)
    {
        int guard = 0;
        while (c.S.seasonYear < year && c.S.status != CareerStatus.Retired && guard++ < 200)
        {
            c.SimulateRestOfSeason();
            if (c.S.phase != Phase.SeasonReview) continue;
            if (c.StayPut()) continue;
            int pick = c.S.offers.FindIndex(o => o.type != OfferType.Retire);
            c.AcceptOffer(pick >= 0 ? pick : 0);
        }
    }

    static void EraEventsCupsMoneyAwards()
    {
        // Events: a 2006+ event never happens in 1958, even with 1000x the weight.
        var c = MiniCareer(1958);
        PlayToYear(c, 1960);
        Check(!c.S.recentEventIds.Contains("modern"), "a 2006+ event never happens in the 1950s");
        Check(c.S.recentEventIds.Contains("always"), "events still happen in the 1950s");

        Check(MiniCareer(1991).S.cups.First(r => r.cupId == "ec").name == "European Cup", "1991: European Cup");
        Check(MiniCareer(1992).S.cups.First(r => r.cupId == "ec").name == "Champions League", "1992: Champions League");

        // Money: 1960 wages at 1% of today's, fees at 0.2%.
        var m = MiniCareer(1960);
        int modernWage = Career.ProWage(m.Overall, m.Db.Club("b").reputation);
        int w = m.WageAt("b");
        Check(w >= 1 && w <= modernWage * 0.011 + 5, $"1960 wage scaled: {w} vs today's {modernWage}");
        Check(m.S.contract.wage >= 1 && m.S.contract.wage <= 5, "1960 scholarship wage about £1-2, got " + m.S.contract.wage);
        Check(m.MarketValue > 0 && m.MarketValue <= 1_000_000, "1960 market value under £1M: " + m.MarketValue);
        Check(m.ClubBudget(m.Db.Club("a")) <= 25e6 * Math.Pow(1.2, 5) * 0.002 + 1, "1960 club budget scaled: " + m.ClubBudget(m.Db.Club("a")));

        // Ballon d'Or eligibility.
        var b = MiniCareer(1960, "a", "Brazil");
        Check(!b.BallonDorEligible(), "1960: a Brazilian can't win the Ballon d'Or");
        b.S.seasonYear = 1996;
        Check(b.BallonDorEligible(), "1996: a Brazilian at an English club can");
        b.S.clubId = "f";
        Check(!b.BallonDorEligible(), "1996: a Brazilian at a Brazilian club can't");
        b.S.seasonYear = 2010;
        Check(b.BallonDorEligible(), "2010: anyone can");
        var eng = MiniCareer(1960, "a", "England");
        Check(eng.BallonDorEligible(), "1960: an Englishman can");

        // Two World Cup formats show as one trophy.
        Check(eng.WinnableTrophies().Count(t => t.Key == "World Cup") == 1, "World Cup listed once in the cabinet");
    }

    static void DecadeLookups()
    {
        var db = MiniEra();
        db.ApplyEraYear(1955);
        Check(db.Club("a").strength == 80, "1955: club a is 80, got " + db.Club("a").strength);
        Check(db.Club("a").reputation == 70, "1955: club a reputation from its decade (70), got " + db.Club("a").reputation);
        db.ApplyEraYear(1965);
        Check(db.Club("a").strength == 70, "1965: club a is 70, got " + db.Club("a").strength);
        Check(db.Club("a").reputation == 60, "1965: a 0 reputation in the decade keeps the base (60), got " + db.Club("a").reputation);
        db.ApplyEraYear(1940);
        Check(db.Club("a").strength == 80, "1940: the first decade applies before it starts");
        db.ApplyEraYear(1999);
        Check(db.Club("a").strength == 70, "1999: the last decade stays");
        db.ApplyEraYear(1965); db.ApplyEraYear(1955);
        Check(db.Club("a").strength == 80, "applying years is idempotent");
        Check(db.NationByName("England").strength == 80, "1955: England 80");
        db.ApplyEraYear(1961);
        Check(db.NationByName("England").strength == 84, "1961: England 84");
        Check(db.NationByName("Brazil").strength == 85, "a nation with no decades keeps its strength");

        Check(db.MembersAt("l1", 1955).SequenceEqual(new[] { "a", "b", "c", "d" }), "1950s l1 members");
        Check(db.MembersAt("l1", 1972).SequenceEqual(new[] { "b", "c", "d", "e" }), "1970s l1 members (last decade)");
        Check(db.MembersAt("l2", 1960).SequenceEqual(new[] { "f", "g", "h", "i" }), "a league with no decades: all its clubs");
        Check(db.SnapshotOf(1955) == 1950 && db.SnapshotOf(1969) == 1960 && db.SnapshotOf(1940) == 1950, "snapshot of a year");

        var ec = db.Cup("ec");
        Check(ec.NameIn(1991) == "European Cup" && ec.NameIn(1992) == "Champions League", "European Cup renamed in 1992");

        var wc16 = db.Tournaments.First(t => t.id == "wc16");
        var wc24 = db.Tournaments.First(t => t.id == "wc24");
        Check(wc16.HeldIn(1978) && !wc16.HeldIn(1982), "16-team World Cup ends after 1978");
        Check(wc24.HeldIn(1990) && !wc24.HeldIn(1998), "24-team World Cup every 4 years until 1994");

        var old = db.NationByName("Old Land");
        Check(old.ExistsIn(1990) && !old.ExistsIn(1991), "Old Land dissolves after 1990");
        Check(!db.NationByName("New Land").ExistsIn(1990) && db.NationByName("New Land").ExistsIn(1991), "New Land from 1991");
        Check(db.NationsIn(1980).Count == 3 && db.NationsIn(1995).Count == 3, "nations in a year");

        var era = db.Era;
        Check(era != null && era.id == "mini", "era attached");
        Check(Math.Abs(era.WageScale(1960) - 0.01f) < 1e-6 && Math.Abs(era.FeeScale(1995) - 0.1f) < 1e-6 && Math.Abs(era.WageScale(1940) - 0.01f) < 1e-6, "money steps");
        Check(era.BallonDorRuleIn(1960) == "europeans" && era.BallonDorRuleIn(1996) == "european-clubs" && era.BallonDorRuleIn(2010) == "anyone", "Ballon d'Or rules");

        // Modern database: no era, nothing changes.
        var modern = Program.LoadDb(Program.DataDir);
        Check(modern.Era == null && modern.SnapshotOf(2026) == 0, "modern: no era, no snapshot");
        var before = modern.AllClubs.Select(c => c.strength).ToList();
        modern.ApplyEraYear(2026);
        Check(before.SequenceEqual(modern.AllClubs.Select(c => c.strength)), "modern: ApplyEraYear changes nothing");

        // Review focus 5 precondition: separately built databases share no club objects.
        var other = Program.LoadDb(Program.DataDir);
        Check(!modern.AllClubs.Any(c => ReferenceEquals(c, other.Club(c.id))), "two databases share no ClubData");
        Check(!db.AllClubs.Any(c => ReferenceEquals(c, MiniEra().Club(c.id))), "two era databases share no ClubData");
    }
}

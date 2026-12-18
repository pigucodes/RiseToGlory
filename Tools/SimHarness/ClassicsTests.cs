using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Classics: careers in past eras. Engine checks use a tiny in-code era; data checks load the real era folders.</summary>
static partial class ClassicsTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    public static int Run(string dataDir)
    {
        failures = 0;
        EngineTests();
        DataTests(dataDir);
        Console.WriteLine(failures == 0 ? "ClassicsTests: all passed" : $"ClassicsTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    static ClubData MiniClub(string id, int s50, int s60) => new ClubData
    {
        id = id, name = "Club " + id, shortName = id, strength = s50, reputation = 60, academy = 60,
        primaryColour = "#AA0000", secondaryColour = "#FFFFFF",
        decades = new List<DecadeRating>
        {
            new DecadeRating { from = 1950, strength = s50, reputation = 70 },
            new DecadeRating { from = 1960, strength = s60 },
        },
    };

    /// <summary>Two leagues of four clubs (England, Brazil), decades 1950/1960, a nation that dissolves in 1990,
    /// a renamed continental cup and two World Cup formats.</summary>
    internal static GameDatabase MiniEra()
    {
        var l1 = new LeagueFile
        {
            league = new LeagueInfo { id = "l1", name = "First Division", country = "England", tier = 1, academyPathway = true, season = "1958/59", youthLeagueName = "Youth League", reserveLeagueName = "Reserve League" },
            clubs = new List<ClubData> { MiniClub("a", 80, 70), MiniClub("b", 76, 78), MiniClub("c", 74, 74), MiniClub("d", 72, 75), MiniClub("e", 70, 76) },
            decades = new List<LeagueDecade>
            {
                new LeagueDecade { from = 1950, clubIds = new List<string> { "a", "b", "c", "d" } },
                new LeagueDecade { from = 1960, clubIds = new List<string> { "b", "c", "d", "e" } },
            },
        };
        var l2 = new LeagueFile
        {
            league = new LeagueInfo { id = "l2", name = "Brazil League", country = "Brazil", tier = 1, academyPathway = true, season = "1958", youthLeagueName = "Youth", reserveLeagueName = "Reserves" },
            clubs = new List<ClubData> { MiniClub("f", 78, 80), MiniClub("g", 74, 72), MiniClub("h", 70, 70), MiniClub("i", 68, 69) },
        };
        var nations = new NationsFile
        {
            nations = new List<NationData>
            {
                new NationData { name = "England", code = "gb-eng", strength = 80, confederation = "UEFA", decades = new List<NationDecade> { new NationDecade { from = 1950, strength = 80 }, new NationDecade { from = 1960, strength = 84 } } },
                new NationData { name = "Brazil", code = "br", strength = 85, confederation = "CONMEBOL" },
                new NationData { name = "Old Land", code = "su", strength = 82, confederation = "UEFA", untilYear = 1990, successor = "New Land" },
                new NationData { name = "New Land", code = "ru", strength = 78, confederation = "UEFA", fromYear = 1991 },
            },
        };
        var cups = new CupsFile
        {
            cups = new List<CupDef>
            {
                new CupDef { id = "ec", name = "European Cup", trophy = "UCL", leagueIds = new List<string>(), qualifiers = new List<CupQualifier> { new CupQualifier { leagueId = "l1", spots = 1 }, new CupQualifier { leagueId = "l2", spots = 1 } },
                    names = new List<CupName> { new CupName { from = 1992, name = "Champions League" } } },
            },
        };
        var tournaments = new TournamentsFile
        {
            tournaments = new List<TournamentDef>
            {
                new TournamentDef { id = "wc16", name = "World Cup", trophy = "WorldCup", confederations = new List<string> { "UEFA", "CONMEBOL" }, years = new List<int> { 1958, 1962, 1966, 1970, 1974, 1978 }, lastYear = 1978, teams = 4, prestige = 3 },
                new TournamentDef { id = "wc24", name = "World Cup", trophy = "WorldCup", confederations = new List<string> { "UEFA", "CONMEBOL" }, years = new List<int> { 1982 }, every = 4, lastYear = 1994, teams = 4, prestige = 3 },
            },
            internationalWeeks = new List<float> { 0.3f, 0.7f },
        };
        var era = new EraDef
        {
            id = "mini", name = "Mini Era", tagline = "Test", theme = "golden-age", startYear = 1958,
            money = new List<MoneyStep> { new MoneyStep { from = 1950, wages = 0.01f, fees = 0.002f }, new MoneyStep { from = 1990, wages = 0.25f, fees = 0.1f } },
            ballonDor = new List<BallonDorRule> { new BallonDorRule { from = 1950, rule = "europeans" }, new BallonDorRule { from = 1995, rule = "european-clubs" }, new BallonDorRule { from = 2007, rule = "anyone" } },
            headlines = new List<Headline> { new Headline { year = 1960, text = "A new decade dawns." } },
            legends = new List<PlayableLegend> { new PlayableLegend { name = "Test Legend", nation = "Brazil", position = "ST", birthYear = 1940, startYear = 1956, clubId = "f", peak = 95, legendName = "Pelé" } },
        };
        var events = new EventsFile
        {
            events = new List<EventDef>
            {
                new EventDef { id = "modern", title = "Viral", text = "x", weight = 1000, status = "any", minYear = 2006, choices = new List<EventChoice> { new EventChoice { label = "ok", result = "ok" } } },
                new EventDef { id = "always", title = "Always", text = "x", weight = 1, status = "any", choices = new List<EventChoice> { new EventChoice { label = "ok", result = "ok" } } },
            },
        };
        return new GameDatabase(new[] { l1, l2 }, nations, events, cups, tournaments, null, era);
    }
}

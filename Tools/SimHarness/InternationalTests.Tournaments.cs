using System;
using System.Linq;
using System.Text.Json;
using RiseToGlory.Core;

static partial class InternationalTests
{
    /// <summary>A pro who has just finished the given season and is at the season review, signed for years to come.</summary>
    static Career AtReview(GameDatabase db, string nation, int stats, int seasonYear, uint seed, int age = 27)
    {
        var c = Player(db, nation, stats, age, seed: seed);
        c.S.seasonYear = seasonYear;
        c.S.contract.endYear = seasonYear + 4;
        c.RestartSeason();
        c.SimulateRestOfSeason();
        c.S.player.injuryWeeks = 0;
        c.S.player.age = age;
        return c;
    }

    static void PlayTournamentOut(Career c)
    {
        int guard = 0;
        while (c.S.tournament.active && guard++ < 20) c.PlayMatch();
    }

    static void SummerTournaments(GameDatabase db)
    {
        foreach (var t in db.Tournaments)
        {
            int groups = t.teams / t.groupSize, ko = groups * t.advancePerGroup + t.bestThirds;
            Check(ko >= 2 && (ko & (ko - 1)) == 0 && t.bestThirds <= groups, $"{t.name}: knockout of {ko} is a power of two");
        }

        // 1. Elite English pro in a World Cup summer
        var c = AtReview(db, "England", 90, 2029, 21);
        int caps = c.S.international.caps;
        Check(c.StayPut(), "can stay put at the review");
        Check(c.S.tournament.active && c.S.tournament.id == "world-cup" && c.S.phase == Phase.Match, $"World Cup starts (active {c.S.tournament.active}, id {c.S.tournament.id}, phase {c.S.phase})");
        var next = c.NextMatch();
        Check(next != null && (next.home == "nat:gb-eng" || next.away == "nat:gb-eng") && next.competition == "FIFA World Cup", "next match is England's World Cup game");
        PlayTournamentOut(c);
        Check(!c.S.tournament.active && c.S.seasonYear == 2030 && c.S.week == 0 && (c.S.phase == Phase.Training || c.S.phase == Phase.Event),
            $"after the tournament the 2030 season starts (year {c.S.seasonYear}, week {c.S.week}, phase {c.S.phase})");
        Check(c.S.international.caps >= caps + 3, $"three or more tournament caps ({caps} -> {c.S.international.caps})");
        Check(!string.IsNullOrEmpty(c.S.tournament.winner), "the tournament has a winner");
        Check(c.S.lastMatch.valid && c.S.lastMatch.international && c.S.lastMatch.competition == "FIFA World Cup",
            $"the game that ended the tournament is the last match shown (valid {c.S.lastMatch.valid}, international {c.S.lastMatch.international})");

        // 2. Winning it is rare but possible
        int wins = 0;
        for (uint s = 0; s < 40; s++)
        {
            var w = AtReview(db, "England", 90, 2029, 100 + s);
            w.StayPut();
            PlayTournamentOut(w);
            if (w.S.trophies.Any(t => t.name == "FIFA World Cup" && t.icon == "WorldCup" && t.kind == "international")) wins++;
        }
        Console.WriteLine($"  England with a 90-rated player won {wins} of 40 World Cups");
        Check(wins >= 1 && wins <= 25, $"World Cup wins in 40 tries: {wins}");

        // 3. Not called up: the tournament happens without you
        var bench = AtReview(db, "England", 60, 2029, 31);
        bench.StayPut();
        Check(!bench.S.tournament.active && bench.S.seasonYear == 2030, "not called up: straight to next season");
        Check(bench.S.news.Any(n => n.Contains("World Cup")), "news reports the World Cup");

        // 4. Retiring starts no tournament
        var old = AtReview(db, "England", 90, 2029, 41, age: 34);
        int retire = old.S.offers.FindIndex(o => o.type == OfferType.Retire);
        Check(retire >= 0, "retire offer at 34");
        if (retire >= 0) old.AcceptOffer(retire);
        Check(old.S.phase == Phase.Retired && !old.S.tournament.active, "retired, no tournament");

        // 5. Sim during a tournament stops at the new season's first week
        var sim = AtReview(db, "England", 90, 2029, 51);
        sim.StayPut();
        sim.SimulateRestOfSeason();
        Check(!sim.S.tournament.active && sim.S.seasonYear == 2030 && sim.S.week == 0 && sim.S.phase != Phase.SeasonReview,
            $"sim stops at the start of 2030 (year {sim.S.seasonYear}, week {sim.S.week}, phase {sim.S.phase})");

        // 6. Reload mid-tournament
        var save = AtReview(db, "England", 90, 2029, 61);
        save.StayPut();
        save.PlayMatch();
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var copy = JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(save.S, opts), opts);
        var loaded = new Career(db, copy);
        Check(loaded.S.tournament.active && loaded.S.tournament.id == "world-cup" && loaded.S.tournament.matchday == 2, $"reload resumes at matchday 2 (got {loaded.S.tournament.matchday})");
        try { PlayTournamentOut(loaded); Check(loaded.S.seasonYear == 2030, "reloaded tournament finishes"); }
        catch (Exception e) { Check(false, "reloaded tournament threw " + e.Message); }

        // 7. 2027: AFCON for Senegal, nothing for England
        var sen = AtReview(db, "Senegal", 85, 2026, 71);
        sen.StayPut();
        Check(sen.S.tournament.active && sen.S.tournament.id == "afcon", $"Senegal plays the AFCON in 2027 (got {sen.S.tournament.id})");
        var eng = AtReview(db, "England", 85, 2026, 72);
        eng.StayPut();
        Check(!eng.S.tournament.active && eng.S.seasonYear == 2027, "no summer tournament for England in 2027");

        // Tournament games are at neutral venues: the team listed first gets no home advantage
        var venue = AtReview(db, "England", 90, 2029, 91);
        int firstWins = 0, secondWins = 0;
        for (int i = 0; i < 4000; i++)
        {
            venue.NeutralScore(80, 80, out int hg, out int ag);
            if (hg > ag) firstWins++; else if (ag > hg) secondWins++;
        }
        Check(Math.Abs(firstWins - secondWins) < 200, $"neutral venue: first-listed {firstWins} wins v {secondWins}");

        // Old saves have no tournament state at all
        var bare = AtReview(db, "England", 90, 2029, 81);
        bare.S.tournament = null;
        try { bare.StayPut(); PlayTournamentOut(bare); Check(bare.S.seasonYear == 2030, "old save gets its World Cup"); }
        catch (Exception e) { Check(false, "old save threw " + e.Message); }
    }
}

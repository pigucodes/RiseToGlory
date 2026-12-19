using System;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Manager mode: applying for club and national team jobs yourself.</summary>
static class JobTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static Career New(GameDatabase db, string clubId, uint seed = 31) => Career.StartManager(db, "Boss", "England", 42, clubId, 2026, seed);

    static void Weeks(Career c, int n)
    {
        for (int i = 0; i < n && c.S.phase != Phase.SeasonReview; i++)
        {
            if (c.S.phase == Phase.Training) c.Train(c.TrainingOptions()[0].id);
            if (c.S.phase == Phase.Match) c.PlayMatch();
        }
    }

    public static int Run(GameDatabase db)
    {
        failures = 0;

        // ---- Openings
        var c = New(db, "WOL");
        var openings = c.JobOpenings();
        Check(openings.Count(o => !o.national) >= 4, $"club jobs are open ({openings.Count(o => !o.national)})");
        Check(openings.Count(o => o.national) >= 2, $"national jobs are open ({openings.Count(o => o.national)})");
        Check(openings.All(o => o.id != "WOL"), "your own club isn't on the list");
        Check(openings.All(o => !string.IsNullOrEmpty(o.chanceLabel)), "every opening says how likely you are to get it");
        Check(openings.Any(o => !o.national && o.sameLeague), "there's an opening in your own league");

        // ---- A job far above you
        c.M.reputation = 20;
        var big = c.JobOpenings().Where(o => !o.national).OrderByDescending(o => o.reputation).First();
        var no = c.ApplyForJob(big.id);
        Check(!no.hired && !string.IsNullOrEmpty(no.message), "a club far above you turns you down: " + no.message);
        Check(c.JobOpenings().First(o => o.id == big.id).applied, "the application is marked as sent");
        var again = c.ApplyForJob(big.id);
        Check(!again.hired && again.message.Contains("already"), "you can't apply twice: " + again.message);

        // ---- A job in your own league: you take over now
        var c2 = New(db, "WOL", 32);
        Weeks(c2, 6);
        c2.M.reputation = 95;
        var same = c2.JobOpenings().FirstOrDefault(o => !o.national && o.sameLeague);
        Check(same != null, "an opening in your league mid-season");
        if (same != null)
        {
            int week = c2.S.week, year = c2.S.seasonYear;
            var r = c2.ApplyForJob(same.id);
            Check(r.hired && r.startsNow && c2.S.clubId == same.id, $"hired in your league, you take over now: {r.message}");
            Check(c2.S.week == week && c2.S.seasonYear == year && !c2.M.unemployed, "the season carries on where it was");
            Check(c2.M.spells.Count == 1 && c2.M.spells[0].clubId == "WOL" && c2.M.spells[0].ending == "Moved on", "your old job is on the record");
            Check(c2.People.Squad(same.id).Count >= 18 && c2.StartingEleven().Count == 11, "the new squad is yours to pick");
            bool crashed = false;
            try { c2.SimulateRestOfSeason(); } catch (Exception e) { crashed = true; Console.WriteLine(e); }
            Check(!crashed && c2.S.phase == Phase.SeasonReview, "the rest of the season plays out at the new club");
            Check(c2.S.table.All(t => t.played == c2.S.table[0].played), "every league game was still played");
        }

        // ---- A job in another league: you agree now and start in the summer
        var c3 = New(db, "WOL", 33);
        Weeks(c3, 6);
        c3.M.reputation = 95;
        var other = c3.JobOpenings().FirstOrDefault(o => !o.national && !o.sameLeague);
        Check(other != null, "an opening in another league");
        if (other != null)
        {
            var r = c3.ApplyForJob(other.id);
            Check(r.hired && !r.startsNow && c3.S.clubId == "WOL" && c3.M.agreedClubId == other.id, $"hired elsewhere, you start in the summer: {r.message}");
            c3.SimulateRestOfSeason();
            int idx = c3.S.offers.FindIndex(o => o.clubId == other.id);
            Check(idx >= 0 && c3.S.mustChooseOffer, "at the review the agreed job is waiting");
            if (idx >= 0)
            {
                c3.AcceptOffer(idx);
                Check(c3.S.clubId == other.id && c3.S.phase == Phase.Training && string.IsNullOrEmpty(c3.M.agreedClubId), "you start the new season at the new club");
            }
        }

        // ---- Sacked mid-season, you can get back in
        var s = New(db, "TOT", 34);
        for (int i = 0; i < 12 && s.S.phase != Phase.SeasonReview; i++) { s.Train("tactics"); s.M.confidence = 3; s.PlayMatch(); }
        Check(s.M.unemployed, "sacked");
        s.M.reputation = 90;
        var back = s.JobOpenings().FirstOrDefault(o => !o.national && o.sameLeague && o.id != "TOT");
        if (back != null)
        {
            var r = s.ApplyForJob(back.id);
            Check(r.hired && r.startsNow && !s.M.unemployed && s.S.clubId == back.id, "out of work, you can take a job in the league straight away: " + r.message);
        }
        else Check(false, "an opening for a sacked manager");

        // ---- A national team
        var n = New(db, "NEW", 35);
        n.M.reputation = 90;
        var nat = n.JobOpenings().Where(o => o.national).OrderBy(o => o.reputation).First();
        var nr = n.ApplyForJob(nat.id);
        Check(nr.hired && n.M.nationJob == nat.id && n.S.clubId == "NEW", $"hired by a national team alongside your club: {nr.message}");
        Check(n.JobOpenings().All(o => o.id != nat.id), "your national team isn't an opening any more");
        Check(n.ResignNationalJob() && string.IsNullOrEmpty(n.M.nationJob), "you can step down from the national job");

        // ---- Openings change
        var v = New(db, "BRE", 36);
        var first = v.JobOpenings().Where(o => !o.national).Select(o => o.id).ToList();
        Weeks(v, 14);
        var later = v.JobOpenings().Where(o => !o.national).Select(o => o.id).ToList();
        Check(!first.SequenceEqual(later), "jobs open and fill during the season");

        // ---- Saves keep it
        var o2 = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var copy = System.Text.Json.JsonSerializer.Deserialize<CareerState>(System.Text.Json.JsonSerializer.Serialize(c3.S, o2), o2);
        Check(new Career(db, copy).JobOpenings().Count > 0, "openings survive a save");

        Console.WriteLine(failures == 0 ? "JobTests: all passed" : $"JobTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }
}

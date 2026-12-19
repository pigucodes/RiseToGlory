using System;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Classics manager: managing in a past era with its real players, who move as they really did.</summary>
static class ClassicManagerTests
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
        foreach (var eraId in new[] { "golden-age", "maradona-era", "samba-stars" })
        {
            var db = Program.LoadEra(dataDir, eraId);
            if (db == null) { Check(false, eraId + ": era loads"); continue; }
            Check(db.Squads?.EraPeople != null && db.Squads.EraPeople.Count > 3000, $"{eraId}: real players ({db.Squads?.EraPeople?.Count ?? 0})");
            if (db.Squads?.EraPeople == null) continue;
            int start = db.Era.startYear;
            db.ApplyEraYear(start);

            // the strongest club in the top English league at the start
            var league = db.Leagues.First(l => l.league.id == "eng-1");
            var members = db.MembersAt("eng-1", start);
            var clubId = league.clubs.Where(c => members.Contains(c.id)).OrderByDescending(c => c.strength).First().id;
            var c = Career.StartManager(db, "Boss", "England", 40, clubId, start, 9);
            Check(c.IsManager && c.S.eraId == eraId, $"{eraId}: a Classics manager career");
            var squad = c.People.Squad(clubId);
            Check(squad.Count >= 18, $"{eraId}: {clubId} has a squad ({squad.Count})");
            int real = squad.Count(p => db.Squads.EraPersonOf(p.id) != null);
            Check(real >= 11, $"{eraId}: most of {clubId}'s squad are real players ({real} of {squad.Count})");
            var xi = c.StartingEleven();
            Check(xi.Count == 11 && xi.All(kv => kv.Value != null), $"{eraId}: a full eleven");
            float lvl = c.People.BestEleven(clubId);
            int str = db.Club(clubId).strength;
            Check(Math.Abs(lvl - str) <= 7, $"{eraId}: the eleven ({lvl:0.0}) is near the club's strength ({str})");
            Check(c.Money(10_000_000).Length > 0 && c.FeeScale < 1, $"{eraId}: fees in the era's money ({c.Money(10_000_000)} for today's £10m)");

            // a famous player who really joined a club in our leagues a few seasons in (not ours)
            var inPlay = db.Leagues.SelectMany(l => db.MembersAt(l.league.id, start + 4)).ToHashSet();
            var mover = db.Squads.EraPeople.Where(e => e.peak >= 85)
                .Select(e => (e, sp: e.spells.FirstOrDefault(x => x.from >= start + 2 && x.from <= start + 4 && x.clubId != clubId && inPlay.Contains(x.clubId))))
                .FirstOrDefault(t => t.sp != null && start + 4 - t.e.BirthYear <= 33);

            bool crashed = false;
            try
            {
                for (int y = 0; y < 6 && c.S.phase != Phase.Retired; y++)
                {
                    c.SimulateRestOfSeason();
                    if (c.S.tournament != null && c.S.tournament.active) c.SimulateRestOfSeason();
                    if (c.S.phase != Phase.SeasonReview) continue;
                    int idx = c.S.offers.FindIndex(o => o.type == OfferType.Transfer);
                    if (c.M.unemployed) c.AcceptOffer(idx);
                    else c.StayPut();
                    Check(c.People.Squad(c.S.clubId).Count >= 16, $"{eraId} year {y}: your squad has 16+ players");
                    if (mover.e != null && c.S.seasonYear == start + 4 && mover.sp.clubId != c.S.clubId)
                    {
                        var p = c.People.Find(mover.e.id);
                        Check(p != null && (p.clubId == mover.sp.clubId || mover.e.SpellIn(start + 4)?.clubId == p.clubId),
                            $"{eraId}: {mover.e.name} is at {mover.sp.clubId} in {start + 4}, as he really was (found {p?.clubId ?? "nowhere"})");
                    }
                }
            }
            catch (Exception e) { crashed = true; Console.WriteLine(e); }
            Check(!crashed, $"{eraId}: six seasons run without errors");
            Check(c.S.history.Count >= 5, $"{eraId}: six seasons on the record ({c.S.history.Count})");

            // other clubs stay near their strength as the decades move on
            var drift = db.AllClubs.Where(x => c.People.Squad(x.id).Count >= 11 && x.id != c.S.clubId)
                .Select(x => c.People.BestEleven(x.id) - x.strength).ToList();
            if (drift.Count > 0)
                Check(Math.Abs(drift.Average()) <= 6, $"{eraId}: clubs stay near their strength after six seasons (average gap {drift.Average():0.0})");
            Console.WriteLine($"  {eraId}: {clubId}, squad {squad.Count} ({real} real), eleven {lvl:0.0} vs {str}" + (mover.e != null ? $", watched {mover.e.name}" : ""));
        }
        Console.WriteLine(failures == 0 ? "ClassicManagerTests: all passed" : $"ClassicManagerTests: {failures} failure(s)");
        return failures;
    }
}

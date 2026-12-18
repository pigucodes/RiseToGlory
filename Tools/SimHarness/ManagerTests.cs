using System;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Manager mode: picking the team, tactics, transfers, the board, the sack, jobs and national teams.</summary>
static class ManagerTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static Career New(GameDatabase db, string clubId, uint seed = 21) => Career.StartManager(db, "Boss", "England", 42, clubId, 2026, seed);

    static int Points(Career c) => c.S.table.First(r => r.clubId == c.S.clubId).points;

    public static int Run(GameDatabase db)
    {
        failures = 0;

        // ---- A new job
        var c = New(db, "WOL");
        Check(c.IsManager && !c.M.unemployed, "a manager career");
        Check(c.S.phase == Phase.Training, "starts at the first week");
        Check(c.M.budget > 0 && c.M.wageBudget >= c.WageBill("WOL"), $"a budget ({Career.FormatMoney(c.M.budget)}) and room in the wage budget");
        Check(c.M.target >= 1 && c.M.target <= 20, $"the board set a target ({c.M.target})");
        var xi = c.StartingEleven();
        Check(xi.Count == 11 && xi.All(kv => kv.Value != null) && xi.Select(kv => kv.Value.id).Distinct().Count() == 11, "eleven different players");
        Check(xi[0].Key == Position.GK && xi[0].Value.pos == "GK", "a keeper in goal");
        Check(Career.Formations.All(f => Career.Shape(f).Length == 11), "every formation has eleven slots");
        Check(new Career(db, Roundtrip(c.S)).IsManager, "a manager save loads as a manager career");
        Check(!Career.StartNew(db, Career.RollPlayer("P", "England", Position.ST, 16, 3), "AVL", 2026, 3).IsManager, "player careers aren't manager careers");

        // ---- Transfers
        Check(c.TransferWindowOpen, "the window is open in week one");
        int before = c.People.Squad("WOL").Count;
        var free = c.TransferTargets("free", null, 60, 0).FirstOrDefault(p => c.WouldJoin(p, out _) && c.WageDemand(p) < (c.M.wageBudget - c.WageBill("WOL")) / 3);
        Check(free != null, "a free agent who'd join");
        if (free != null)
        {
            var r = c.Bid(free.id, 0);
            Check(r.done && c.People.Squad("WOL").Count == before + 1, "sign a free agent: " + r.message);
        }
        var target = c.TransferTargets("leagues", null, 70, c.M.budget).FirstOrDefault(p => c.WouldJoin(p, out _) && c.AskingFee(p) > 1_000_000 && Fits(c, p));
        Check(target != null, "an affordable player at another club");
        if (target != null)
        {
            long ask = c.AskingFee(target), budget = c.M.budget;
            var low = c.Bid(target.id, ask / 2);
            Check(!low.done && low.counterFee == ask, "a lowball bid is turned down with their price");
            var ok = c.Bid(target.id, ask);
            Check(ok.done && target.clubId == "WOL" && c.M.budget == budget - ask, "pay the asking price and he's yours: " + ok.message);
        }
        var mbappe = c.People.players.FirstOrDefault(p => p.name == "Kylian Mbappé");
        Check(mbappe != null && !New(db, "BAR", 2).WouldJoin(mbappe, out _), "Mbappé won't join a League Two club");
        long b0 = c.M.budget;
        var seller = c.People.Squad("WOL").OrderBy(p => p.ovr).Last();
        var sold = c.Sell(seller.id);
        Check(sold.done && c.M.budget > b0 && seller.clubId != "WOL", "sell a player for a fee: " + sold.message);

        var abroad = c.TransferTargets("abroad", null, 60, c.M.budget, 5000).FirstOrDefault(p => c.WouldJoin(p, out _) && Fits(c, p));
        var abroadBid = abroad == null ? null : c.Bid(abroad.id, c.AskingFee(abroad));
        Check(abroadBid != null && abroadBid.done && c.People.Find(abroad.id)?.clubId == "WOL", $"sign a player from a club abroad: {abroad?.name} {abroadBid?.message} ({c.TransferTargets("abroad", null, 60, c.M.budget).Count} within budget)");

        // ---- A season
        int weeks = c.SimulateRestOfSeason();
        Check(c.S.phase == Phase.SeasonReview, $"a season ends at the review ({c.S.phase})");
        Check(c.S.table.All(r => r.played == c.S.table[0].played), "every league game was played");
        Check(c.M.played >= c.S.table[0].played || c.M.unemployed, $"you managed the games ({c.M.played})");
        Check(c.S.reviewNotes.Any(n => n.Contains("board")), "the board give a verdict");
        Check(!c.TransferWindowOpen || c.S.phase == Phase.SeasonReview, "summer window at the review");

        // Your choices matter: the best eleven beat the worst eleven over a season
        int best = 0, worst = 0, attackGoals = 0, defendGoals = 0;
        for (uint seed = 1; seed <= 3; seed++)
        {
            var good = New(db, "EVE", seed);
            good.SimulateRestOfSeason();
            best += Points(good);
            var bad = New(db, "EVE", seed);
            bad.M.autoPick = false;
            bad.M.lineup = bad.People.Squad("EVE").OrderBy(p => p.ovr).Take(11).Select(p => p.id).ToList();
            bad.SimulateRestOfSeason();
            worst += Points(bad);
            var att = New(db, "EVE", seed + 10); att.M.mentality = "Attacking"; att.SimulateRestOfSeason();
            attackGoals += att.S.table.First(r => r.clubId == "EVE").goalsFor + att.S.table.First(r => r.clubId == "EVE").goalsAgainst;
            var def = New(db, "EVE", seed + 10); def.M.mentality = "Defensive"; def.SimulateRestOfSeason();
            defendGoals += def.S.table.First(r => r.clubId == "EVE").goalsFor + def.S.table.First(r => r.clubId == "EVE").goalsAgainst;
        }
        Check(best > worst + 20, $"picking your best eleven wins more points ({best} vs {worst})");
        Check(attackGoals > defendGoals, $"attacking games have more goals ({attackGoals} vs {defendGoals})");

        // ---- The sack
        var s = New(db, "TOT", 4);
        for (int i = 0; i < 12 && s.S.phase != Phase.SeasonReview; i++) { s.Train("tactics"); s.M.confidence = 3; s.PlayMatch(); }
        Check(s.M.unemployed && s.M.sackings == 1, "a board with no faith sacks you mid-season");
        s.SimulateRestOfSeason();
        Check(s.S.offers.Count(o => o.type == OfferType.Transfer) >= 1, "out of work, someone still offers a job");
        int year = s.S.seasonYear;
        int job = s.S.offers.FindIndex(o => o.type == OfferType.Transfer);
        string newClub = s.S.offers[job].clubId;
        s.AcceptOffer(job);
        Check(!s.M.unemployed && s.S.clubId == newClub && s.S.seasonYear == year + 1 && s.S.phase == Phase.Training, "take a new job and start the new season there");
        Check(s.M.spells.Count == 1 && s.M.spells[0].ending == "Sacked", "the sacking is on your record");

        // ---- A national team
        var n = New(db, "NEW", 5);
        n.M.nationJob = NationTeams.Id(db.NationByName("Scotland").code);
        Check(n.MyNationTeam == n.M.nationJob && n.CalledUp, "the national team is yours for international weeks");
        int internationals = 0;
        while (n.S.phase != Phase.SeasonReview)
        {
            if (n.S.phase == Phase.Training) n.Train("tactics");
            n.PlayMatch();
            if (n.S.lastMatch.international) internationals++;
        }
        Check(internationals >= 3, $"you manage {db.NationByName("Scotland").name} in the international weeks ({internationals})");

        // ---- Ten years
        var t = New(db, "BRE", 6);
        bool crashed = false;
        try
        {
            for (int y = 0; y < 10 && t.S.phase != Phase.Retired; y++)
            {
                t.SimulateRestOfSeason();
                if (t.S.tournament != null && t.S.tournament.active) t.SimulateRestOfSeason();
                if (t.S.phase != Phase.SeasonReview) continue;
                int idx = t.S.offers.FindIndex(o => o.type == OfferType.Transfer);
                if (t.M.unemployed) t.AcceptOffer(idx);
                else t.StayPut();
                Check(t.People.Squad(t.S.clubId).Count >= 18, $"year {y}: your squad has 18+ players");
            }
        }
        catch (Exception e) { crashed = true; Console.WriteLine(e); }
        Check(!crashed, "ten seasons as a manager run without errors");
        Check(t.S.history.Count >= 9, $"ten seasons on the record ({t.S.history.Count})");

        Console.WriteLine(failures == 0 ? "ManagerTests: all passed" : $"ManagerTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    static bool Fits(Career c, SquadPlayer p) => c.WageBill(c.S.clubId) + c.WageDemand(p) <= c.M.wageBudget;

    static CareerState Roundtrip(CareerState s)
    {
        var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        return System.Text.Json.JsonSerializer.Deserialize<CareerState>(System.Text.Json.JsonSerializer.Serialize(s, o), o);
    }
}

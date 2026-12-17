using System;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Transfer value and the agent: what you're worth, and asking your agent to get you a move.</summary>
static class AgentTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    /// <summary>A professional at a club with every attribute set to one value.</summary>
    static Career Pro(GameDatabase db, string clubId, int stats, int age, int reputation, int contractYearsLeft = 3, uint seed = 7)
    {
        var c = Career.StartNew(db, Career.RollPlayer("T", "England", Position.ST, 16, seed), "AVL", 2026, seed);
        foreach (Stat s in Enum.GetValues(typeof(Stat))) c.S.player.attributes.Set(s, stats);
        c.S.player.age = age;
        c.S.player.reputation = reputation;
        c.S.status = CareerStatus.Professional;
        c.S.clubId = clubId;
        c.S.contract = new Contract { clubId = clubId, kind = "Professional", role = "Starter", wage = 10000, endYear = c.S.seasonYear + contractYearsLeft - 1 };
        return c;
    }

    public static int Run(GameDatabase db)
    {
        failures = 0;

        // ---- Transfer value
        long star = Pro(db, "AVL", 85, 25, 70).MarketValue;
        Check(star >= 40_000_000 && star <= 150_000_000, $"85-rated 25-year-old worth £40-150M, got {Career.FormatMoney(star)}");
        Check(Pro(db, "AVL", 75, 25, 50).MarketValue < star, "lower rating, lower value");
        Check(Pro(db, "AVL", 85, 33, 70).MarketValue < star / 2, "a 33-year-old is worth far less");
        Check(Pro(db, "AVL", 85, 25, 70, 1).MarketValue < star, "a contract running out lowers the fee");
        var kid = Career.StartNew(db, Career.RollPlayer("K", "England", Position.ST, 16, 3), "AVL", 2026, 3);
        Check(kid.MarketValue > 0 && kid.MarketValue < 3_000_000, $"16-year-old academy player worth under £3M, got {Career.FormatMoney(kid.MarketValue)}");
        Check(Career.FormatMoney(12_500_000) == "£12.5M", Career.FormatMoney(12_500_000));
        Check(Career.FormatMoney(850_000) == "£850K", Career.FormatMoney(850_000));
        Check(Career.FormatMoney(150_000_000) == "£150M", Career.FormatMoney(150_000_000));

        // ---- The agent
        var elite = Pro(db, "AVL", 99, 26, 20);
        var yes = elite.AskAgent("BCN");
        Check(yes.interested, "elite player: Barcelona say yes: " + yes.message);
        Check(!yes.offerNow && elite.S.agentTargetId == "BCN", "during the season the deal waits for the summer");

        var own = elite.AskAgent("AVL");
        Check(!own.interested, "can't ask your own club");

        var average = Pro(db, "AVL", 62, 24, 30);
        var no = average.AskAgent("RMA");
        Check(!no.interested && no.message.Contains("good enough"), "a 62-rated player isn't good enough for Real Madrid: " + no.message);
        Check(average.AgentApproachesLeft == Career.AgentApproachesPerSeason - 1, "a refusal still uses an approach");

        var tooDear = Pro(db, "AVL", 92, 25, 80);
        var minnow = db.AllClubs.OrderBy(c => c.strength).First();
        var dear = tooDear.AskAgent(minnow.id);
        Check(!dear.interested && dear.message.Contains("afford"), $"{minnow.name} can't afford a 92-rated star: " + dear.message);

        var free = Pro(db, "AVL", 92, 25, 80, 0);   // contract up at the end of this season: no fee
        Check(free.AskAgent(minnow.id).interested, "a free agent is affordable to anyone who wants him");

        var spammer = Pro(db, "AVL", 70, 24, 50);
        var asked = db.AllClubs.Where(c => c.id != "AVL").Take(Career.AgentApproachesPerSeason + 1).ToList();
        for (int i = 0; i < Career.AgentApproachesPerSeason; i++) spammer.AskAgent(asked[i].id);
        var tired = spammer.AskAgent(asked.Last().id);
        Check(!tired.interested && spammer.AgentApproachesLeft == 0, "approaches run out for the season: " + tired.message);

        // The agreed move turns into an offer at the end of the season.
        elite.SimulateRestOfSeason();
        var deal = elite.S.offers.FirstOrDefault(o => o.clubId == "BCN" && o.type == OfferType.Transfer);
        Check(deal != null && deal.headline.Contains("agent"), "agent's deal is waiting at the season review");
        Check(elite.S.agentTargetId == null, "the agent's target is used up");

        // In the summer window the offer comes straight away.
        var summer = elite.AskAgent("RMA");
        Check(summer.interested && summer.offerNow && elite.S.offers.Any(o => o.clubId == "RMA"), "in the season review an interested club offers at once");

        var keen = Pro(db, "AVL", 85, 25, 70).InterestedClubs(6);
        Check(keen.Count > 0 && keen.All(c => c.id != "AVL"), "agent lists clubs who'd want you");

        Console.WriteLine(failures == 0 ? "AgentTests: all passed" : $"AgentTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }
}

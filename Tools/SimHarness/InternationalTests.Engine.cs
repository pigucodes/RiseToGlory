using System;
using System.Linq;
using RiseToGlory.Core;

static partial class InternationalTests
{
    /// <summary>A player of this nation with every attribute at one value; a pro at the club unless academy is set.</summary>
    static Career Player(GameDatabase db, string nation, int stats, int age, string clubId = "AVL", bool academy = false, uint seed = 11)
    {
        var p = Career.RollPlayer("T", nation, Position.ST, 16, seed);
        var c = Career.StartNew(db, p, academy ? clubId : "AVL", 2026, seed);
        foreach (Stat s in Enum.GetValues(typeof(Stat))) c.S.player.attributes.Set(s, stats);
        c.S.player.age = age;
        if (!academy)
        {
            c.S.status = CareerStatus.Professional;
            c.S.clubId = clubId;
            c.S.contract = new Contract { clubId = clubId, kind = "Professional", role = "Starter", wage = 10000, endYear = c.S.seasonYear + 3 };
            c.RestartSeason();
        }
        return c;
    }

    static void NationTeamsWork(GameDatabase db)
    {
        var c = Player(db, "England", 85, 25);
        Check(c.TeamLevel("nat:es") == db.Nation("es").strength, "nation team strength comes from the data");
        Check(c.MyNationTeam == "nat:gb-eng", "England player's nation team");
        string before = c.S.competitionKey;
        c.S.competitionKey = "youth";
        Check(c.TeamName("nat:gb-eng") == "England" && c.ClubName("nat:gb-sct") == "Scotland", "nation names, never with U18: " + c.TeamName("nat:gb-eng"));
        c.S.competitionKey = before;

        int apps = c.S.season.appearances;
        int caps = 0, played = 0;
        for (int i = 0; i < 6; i++)
        {
            var r = c.PlayInternational("nat:gb-eng", "nat:gb-sct", "International friendly", 1.0);
            Check(r.international && r.homeId == "nat:gb-eng" && r.competition == "International friendly", "international match report");
            if (r.minutes > 0) played++;
        }
        caps = c.S.international.caps;
        Check(played > 0 && caps == played, $"a cap for every international played in ({caps} caps, {played} played)");
        Check(c.S.season.appearances == apps, "internationals don't count as club appearances");
    }
}

using System;
using System.Linq;
using RiseToGlory.Core;

static partial class InternationalTests
{
    static void CallUpsAndInternationalWeeks(GameDatabase db)
    {
        var weak = Player(db, "England", 70, 25);
        Check(!weak.CalledUp && weak.InternationalStatus.StartsWith("Needs about"), "70-rated Englishman isn't called up: " + weak.InternationalStatus);
        var star = Player(db, "England", 85, 25);
        Check(star.CalledUp && star.InternationalStatus == "Called up", "85-rated Englishman is called up: " + star.InternationalStatus);
        Check(Player(db, "Scotland", 72, 25).CalledUp, "72-rated Scot is called up");

        Check(star.S.calendar.Count(s => s.international) == 4, $"four international weeks (got {star.S.calendar.Count(s => s.international)})");
        int clubWeeks = star.S.calendar.Count(s => !s.international);
        star.SimulateRestOfSeason();
        Check(star.S.international.caps >= 1, $"called-up player wins caps (got {star.S.international.caps})");
        var lastSeason = star.S.history.Last();
        Check(lastSeason.appearances <= clubWeeks, "club appearances only from club weeks");

        weak.SimulateRestOfSeason();
        Check(weak.S.international.caps == 0, "no caps without a call-up");
        Check(weak.S.news.Any(n => n.Contains("Not called up")), "news says you weren't called up");

        var lost = Player(db, "Atlantis", 85, 25);
        Check(lost.InternationalStatus == "No national team data" && !lost.CalledUp, "unknown nation: " + lost.InternationalStatus);
        try { lost.SimulateRestOfSeason(); Check(lost.S.phase == Phase.SeasonReview, "unknown nation still finishes the season"); }
        catch (Exception e) { Check(false, "unknown nation season threw " + e.Message); }

        var kid = Player(db, "Scotland", 80, 17, "AVL", academy: true);
        Check(kid.S.competitionKey == "youth" && kid.CalledUp, "17-year-old academy player can be called up");
        Check(kid.TeamName(kid.MyNationTeam) == "Scotland", "academy player's nation has no U18 suffix");
        kid.SimulateRestOfSeason();
        Check(kid.S.international.caps >= 1, "academy player wins caps");
    }
}

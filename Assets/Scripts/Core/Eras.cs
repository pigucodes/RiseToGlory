using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>Classics: the rules of a past era. With no era (the present day) every helper is a no-op or returns 1.</summary>
    public partial class Career
    {
        /// <summary>Wages now as a fraction of today's.</summary>
        public float WageScale => Db.Era?.WageScale(S.seasonYear) ?? 1f;

        /// <summary>Transfer fees now as a fraction of today's.</summary>
        public float FeeScale => Db.Era?.FeeScale(S.seasonYear) ?? 1f;

        /// <summary>A weekly wage on today's scale, scaled to the era and rounded to a believable figure.</summary>
        int ScaleWage(int wage)
        {
            if (Db.Era == null) return wage;
            double v = wage * WageScale;
            double step = v < 20 ? 1 : v < 200 ? 5 : v < 2000 ? 10 : 50;
            return Math.Max(1, (int)(Math.Round(v / step) * step));
        }

        /// <summary>Could the player win the Ballon d'Or this season under the era's rules?</summary>
        public bool BallonDorEligible()
        {
            string rule = Db.Era?.BallonDorRuleIn(S.seasonYear) ?? "anyone";
            switch (rule)
            {
                case "europeans":
                    return Db.NationByName(S.player.nation)?.confederation == "UEFA";
                case "european-clubs":
                    var country = Db.LeagueInfo(LeagueIdOf(S.clubId) ?? "")?.country;
                    return Db.NationByName(country)?.confederation == "UEFA";
                default:
                    return true;
            }
        }

        /// <summary>A real great at 16 or 17: their name, nation and position, on course for their real peak.</summary>
        public static PlayerState RollLegend(PlayableLegend l, uint seed)
        {
            if (!Enum.TryParse<Position>(l.position, out var pos)) throw new ArgumentException($"{l.name}: unknown position {l.position}");
            int age = Clamp(l.startYear - l.birthYear, 16, 17);
            var p = RollPlayer(l.name, l.nation, pos, age, seed, l.peak);
            p.potentialLow = Clamp(p.potential - 2, 40, 99);
            p.potentialHigh = Clamp(p.potential + 2, 40, 99);
            return p;
        }

        /// <summary>Starts a Classics career as a real great, at their first club in the season they turned 16 or 17.</summary>
        public static Career StartLegend(GameDatabase db, PlayableLegend l, uint seed)
        {
            var club = db.Club(l.clubId);
            if (club == null || db.LeagueInfo(db.InitialLeagueOf(l.clubId))?.academyPathway != true)
                throw new ArgumentException($"{l.name}: first club {l.clubId} isn't in an academy league of this era");
            var career = StartNew(db, RollLegend(l, seed), l.clubId, l.startYear, seed);
            career.S.legendName = l.legendName ?? "";
            career.AddNews($"{l.name} joins the {club.name} youth side. History is waiting.");
            return career;
        }

        /// <summary>At the start of each season: the decade's levels, new league line-ups when the decade turns,
        /// a dissolved nation handing over to its successor, and the year's real headlines.</summary>
        public void EnterSeasonYear()
        {
            int year = S.seasonYear;
            Db.ApplyEraYear(year);
            if (Db.Era == null) return;

            int snap = Db.SnapshotOf(year);
            if (snap != S.snapshot)
            {
                var keep = new[] { S.clubId, S.parentClubId }.Where(id => !string.IsNullOrEmpty(id)).Distinct()
                    .Select(id => new KeyValuePair<string, string>(id, MembershipOfClub(id)?.leagueId)).ToList();
                foreach (var m in S.leagues)
                {
                    var file = Db.LeagueFile(m.leagueId);
                    if (file != null && file.decades != null && file.decades.Count > 0) m.clubIds = Db.MembersAt(m.leagueId, year);
                }
                foreach (var k in keep)
                {
                    if (k.Value == null) continue;
                    foreach (var m in S.leagues) m.clubIds.Remove(k.Key);
                    S.leagues.First(m => m.leagueId == k.Value).clubIds.Add(k.Key);
                }
                S.snapshot = snap;
            }

            var nation = Db.NationByName(S.player.nation);
            if (nation != null && !nation.ExistsIn(year) && !string.IsNullOrEmpty(nation.successor) && Db.NationByName(nation.successor) != null)
            {
                S.player.nation = nation.successor;
                AddNews($"{nation.name} is now {nation.successor}. You'll play for {nation.successor}.");
            }

            foreach (var h in Db.Era.headlines.Where(h => h.year == year)) AddNews(h.text);
        }
    }
}

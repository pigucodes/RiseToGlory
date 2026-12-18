using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>The agent's answer to "get me a move to this club".</summary>
    public struct AgentAnswer
    {
        public bool interested;
        public bool offerNow;   // true in the summer window: the offer is already in your offers list
        public string message;
    }

    /// <summary>Transfer value and the agent who can approach any club for you.</summary>
    public partial class Career
    {
        public const int AgentApproachesPerSeason = 3;

        // ---------------------------------------------------------------------
        // What you're worth
        // ---------------------------------------------------------------------

        /// <summary>Your transfer value in pounds: rating (and, when young, scouted potential), age, reputation and contract.</summary>
        public long MarketValue
        {
            get
            {
                var p = S.player;
                int ovr = Overall;
                double effective = ovr;
                int potMid = (p.potentialLow + p.potentialHigh) / 2;
                if (potMid > ovr && p.age <= 23)
                    effective += (potMid - ovr) * (p.age <= 19 ? 0.45 : Math.Max(0, 0.3 - (p.age - 20) * 0.07));

                // Steep up to 85, then flatter: a 99-rated star tops out around £200M, which the richest clubs can still afford.
                double v = effective <= 85 ? 15e6 * Math.Pow(1.18, effective - 75) : 15e6 * Math.Pow(1.18, 10) * Math.Pow(1.06, effective - 85);
                v *= AgeFactor(p.age);
                v *= 0.85 + p.reputation / 400.0;
                if (S.status == CareerStatus.Academy) v *= 0.35;   // youth compensation, not a senior fee
                else
                {
                    int yearsLeft = S.contract.endYear - S.seasonYear + 1;
                    v *= yearsLeft <= 1 ? 0.6 : yearsLeft == 2 ? 0.85 : 1.0;
                }
                return FeeScale >= 1 ? RoundFee(v) : RoundEraFee(v * FeeScale);
            }
        }

        /// <summary>What a club would have to pay: nothing once your contract runs out at the end of this season.</summary>
        public long TransferFee => S.status == CareerStatus.Professional && S.contract.endYear <= S.seasonYear ? 0 : MarketValue;

        static double AgeFactor(int age)
        {
            if (age <= 27) return 1.0;
            switch (age)
            {
                case 28: return 0.9;
                case 29: return 0.8;
                case 30: return 0.65;
                case 31: return 0.5;
                case 32: return 0.4;
                case 33: return 0.3;
                case 34: return 0.22;
                default: return 0.15;
            }
        }

        static long RoundFee(double v)
        {
            double step = v < 1e6 ? 25_000 : v < 10e6 ? 100_000 : v < 100e6 ? 500_000 : 1_000_000;
            return Math.Max(25_000, (long)(Math.Round(v / step) * step));
        }

        /// <summary>A past era's fee: the modern floor scaled down too, rounded to two significant figures.</summary>
        long RoundEraFee(double v)
        {
            double x = Math.Max(v, 25_000 * FeeScale);
            double step = Math.Max(1, Math.Pow(10, Math.Floor(Math.Log10(x)) - 1));
            return Math.Max(1, (long)(Math.Round(x / step) * step));
        }

        /// <summary>"£12.5M", "£850K", "£150M".</summary>
        public static string FormatMoney(long pounds)
        {
            if (pounds >= 1_000_000)
            {
                double m = pounds / 1e6;
                return m >= 100 || Math.Abs(m - Math.Round(m)) < 0.05 ? $"£{Math.Round(m):0}M" : $"£{m:0.#}M";
            }
            if (pounds >= 1_000) return $"£{pounds / 1000:0}K";
            return $"£{pounds}";
        }

        /// <summary>The most a club will spend on one player. Bigger clubs and richer leagues spend more.</summary>
        public long ClubBudget(ClubData c)
        {
            float mult = Db.LeagueInfo(MembershipOfClub(c.id)?.leagueId ?? Db.InitialLeagueOf(c.id))?.wageMultiplier ?? 0f;
            // Strength 88 (the very top) about £267M, 80 about £62M, 70 about £10M, 60 about £1.6M.
            return (long)(25e6 * Math.Pow(1.2, c.strength - 75) * (mult > 1f ? mult : 1f) * FeeScale);
        }

        // ---------------------------------------------------------------------
        // The agent
        // ---------------------------------------------------------------------

        /// <summary>The league a club plays in this season (after promotions and relegations).</summary>
        public string LeagueIdOf(string clubId) => MembershipOfClub(clubId)?.leagueId ?? Db.InitialLeagueOf(clubId);

        /// <summary>This season's clubs in a league.</summary>
        public IEnumerable<ClubData> ClubsInLeague(string leagueId) =>
            (Membership(leagueId)?.clubIds ?? new List<string>()).Select(Db.Club).Where(c => c != null);

        public int AgentApproachesLeft => Math.Max(0, AgentApproachesPerSeason - Asked.Count);

        List<string> Asked => S.agentAsked ?? (S.agentAsked = new List<string>());   // saves from before the agent

        /// <summary>Would this club sign you? If not, why not, in the agent's words.</summary>
        public bool ClubWantsYou(string clubId, out string reason)
        {
            var c = Db.Club(clubId);
            var p = S.player;
            int ovr = Overall;
            reason = null;
            if (c == null) { reason = "I can't find that club."; return false; }
            if (clubId == S.clubId) { reason = "You already play for them."; return false; }
            if (!InPlay(clubId)) { reason = $"{c.name} aren't in any of our leagues this season."; return false; }
            if (p.age >= 39) { reason = "No club will sign a player your age."; return false; }

            if (S.status == CareerStatus.Academy && p.age < 18)
            {
                if ((p.age <= 17 ? 44f : 52f) + c.academy * 0.14f > ovr + 2)
                {
                    reason = $"{c.name}'s academy don't think you're good enough yet. Keep developing.";
                    return false;
                }
                return true;
            }

            // Senior football: they must rate you, know you, and afford you.
            float form = S.season.appearances >= 5 ? S.season.AverageRating : p.form;
            int stretch = form >= 7.2f ? 5 : 3;
            if (c.strength > ovr + stretch)
            {
                reason = $"{c.name} don't think you're good enough for them yet. They want players rated around {c.strength - stretch}.";
                return false;
            }
            int standing = Math.Max(p.reputation, (ovr - 60) * 2);
            if (c.reputation > standing + 45)
            {
                reason = $"{c.name} don't know enough about you yet. Build your reputation and I'll try again.";
                return false;
            }
            long fee = TransferFee;
            if (fee > ClubBudget(c))
            {
                reason = $"{c.name} like you but can't afford your fee ({FormatMoney(fee)}).";
                return false;
            }
            return true;
        }

        /// <summary>Clubs that would say yes right now, best first.</summary>
        public List<ClubData> InterestedClubs(int max)
        {
            return ClubsInPlay.Where(c => ClubWantsYou(c.id, out _))
                .OrderByDescending(c => c.strength).ThenByDescending(c => c.reputation)
                .Take(max).ToList();
        }

        /// <summary>Ask your agent to approach a club. Uses one of the season's approaches.
        /// In the summer (season review) an interested club's offer is added at once; during the season it waits for the summer.</summary>
        public AgentAnswer AskAgent(string clubId)
        {
            var c = Db.Club(clubId);
            if (S.status == CareerStatus.Retired || S.phase == Phase.Retired)
                return new AgentAnswer { message = "You've retired. Enjoy it." };
            if (c == null) return new AgentAnswer { message = "I can't find that club." };
            if (clubId == S.clubId) return new AgentAnswer { message = "You already play for them." };
            if (Asked.Contains(clubId))
                return new AgentAnswer { message = $"I've already spoken to {c.name} this season. Their answer won't change until next season." };
            if (AgentApproachesLeft <= 0)
                return new AgentAnswer { message = "I've made all the calls I can this season. Clubs stop listening if I keep pushing. Ask me again next season." };

            Asked.Add(clubId);
            if (!ClubWantsYou(clubId, out var reason)) return new AgentAnswer { message = reason };

            if (S.phase == Phase.SeasonReview)
            {
                if (S.offers.Any(o => o.clubId == clubId && o.type != OfferType.Loan))
                    return new AgentAnswer { interested = true, offerNow = true, message = $"{c.name} have already made you an offer. It's in your list." };
                S.offers.Add(AgentOffer(c));
                return new AgentAnswer { interested = true, offerNow = true, message = $"{c.name} want you. Their offer is on the table now." };
            }

            bool replacing = S.agentTargetId != null && S.agentTargetId != clubId;
            S.agentTargetId = clubId;
            return new AgentAnswer
            {
                interested = true,
                message = $"Good news: {c.name} are interested. The window is shut, so I'll agree terms and their offer will be waiting at the end of the season." +
                          (replacing ? " That replaces the last deal I was working on." : ""),
            };
        }

        Offer AgentOffer(ClubData c)
        {
            var p = S.player;
            if (S.status == CareerStatus.Academy && p.age < 18)
                return MakeAcademyMove(c.id, $"Your agent got you a place in the {c.name} academy.");
            int years = p.age >= 32 ? 1 : p.age >= 29 ? 2 : 4;
            return MakeProOffer(c.id, OfferType.Transfer, years, $"Your agent's deal: {c.name} want to sign you.");
        }

        /// <summary>At the end of the season, a deal the agent agreed during it becomes an offer, if the club still wants you.</summary>
        void AgentDealAtSeasonEnd()
        {
            var id = S.agentTargetId;
            S.agentTargetId = null;
            if (id == null) return;
            var c = Db.Club(id);
            if (c == null || id == S.clubId) return;
            if (!ClubWantsYou(id, out _))
            {
                S.reviewNotes.Add($"Your agent's deal with {c.name} fell through. They've cooled on you.");
                return;
            }
            if (S.offers.Any(o => o.clubId == id && o.type != OfferType.Loan)) return;
            S.offers.Add(AgentOffer(c));
            S.reviewNotes.Add($"Your agent delivered: {c.name} have made you an offer.");
        }
    }
}

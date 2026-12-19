using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>A job you can apply for: a club or a national team.</summary>
    [Serializable]
    public class JobOpening
    {
        public string id;            // a club id, or "nat:<code>" for a national team
        public string name;
        public bool national;
        public bool sameLeague;      // a club in the league you're in: you'd take over straight away
        public string league;        // the club's league, or the nation's confederation
        public int reputation;       // the club's reputation, or the nation's strength
        public float chance;         // 0-1: how likely they are to hire you
        public string chanceLabel;   // "Strong candidate", "In with a chance", "Long shot", "No chance"
        public bool applied;
    }

    public class JobResult
    {
        public bool hired;
        public bool startsNow;
        public string message;
    }

    /// <summary>Manager mode: openings at clubs and national teams, and applying for them yourself.</summary>
    public partial class Career
    {
        /// <summary>The jobs open now. Club jobs open and fill as the season goes on; national jobs too.</summary>
        public List<JobOpening> JobOpenings()
        {
            if (!IsManager) return new List<JobOpening>();
            if (M.openings.Count == 0) RefreshOpenings(true);
            var list = new List<JobOpening>();
            foreach (var id in M.openings)
            {
                if (id == S.clubId || id == M.nationJob || id == M.agreedClubId) continue;
                var o = Opening(id);
                if (o != null) list.Add(o);
            }
            return list.OrderBy(o => o.national).ThenByDescending(o => o.sameLeague).ThenByDescending(o => o.reputation).ToList();
        }

        JobOpening Opening(string id)
        {
            if (NationTeams.IsNation(id))
            {
                var n = NationOf(id);
                if (n == null) return null;
                double ch = 0.5 + (M.reputation + 15 - n.strength) * 0.045 + (n.name == S.player.nation ? 0.1 : 0);
                return Finish(new JobOpening { id = id, name = n.name, national = true, league = n.confederation ?? "", reputation = n.strength }, ch);
            }
            var c = Db.Club(id);
            if (c == null) return null;
            double chance = 0.5 + (M.reputation + 8 - c.reputation) * 0.045 + (M.unemployed ? 0.05 : 0);
            return Finish(new JobOpening
            {
                id = id, name = c.name, league = LeagueNameOf(id), reputation = c.reputation,
                sameLeague = S.competitionClubs.Contains(id) && S.phase != Phase.SeasonReview,
            }, chance);
        }

        JobOpening Finish(JobOpening o, double chance)
        {
            o.chance = (float)Math.Max(0.02, Math.Min(0.95, chance));
            o.chanceLabel = o.chance >= 0.7 ? "Strong candidate" : o.chance >= 0.4 ? "In with a chance" : o.chance >= 0.15 ? "Long shot" : "No chance";
            o.applied = M.applied.Contains(o.id);
            return o;
        }

        /// <summary>Apply for a job. The board decides there and then. A club in your league (or any club in the summer)
        /// starts now; a club in another league mid-season agrees to take you in the summer; a national job runs alongside.</summary>
        public JobResult ApplyForJob(string id)
        {
            var r = new JobResult();
            var o = JobOpenings().FirstOrDefault(x => x.id == id);
            if (o == null) { r.message = "That job isn't open."; return r; }
            if (o.applied) { r.message = $"You've already applied to {o.name}. They've made their decision."; return r; }
            M.applied.Add(id);
            if (!rng.Chance(o.chance))
            {
                r.message = o.chance < 0.15 ? $"{o.name} thank you for your interest, but they're looking for a bigger name."
                    : o.chance < 0.4 ? $"{o.name} interviewed you, but went with someone with more experience."
                    : $"It was close. {o.name} liked your plans, but chose another candidate.";
                return r;
            }

            r.hired = true;
            M.openings.Remove(id);
            if (o.national)
            {
                string before = M.nationJob;
                M.nationJob = id;
                if (!string.IsNullOrEmpty(before)) AddNews($"{S.player.name} leaves {NationOf(before)?.name} for the {o.name} job.");
                AddNews($"{S.player.name} is the new manager of {o.name}.");
                r.startsNow = true;
                r.message = $"{o.name} appoint you as their national team manager. You'll take charge in the international weeks, alongside your club job.";
                return r;
            }
            if (S.phase == Phase.SeasonReview)
            {
                ManagerAcceptOffer(new Offer { type = OfferType.Transfer, clubId = id, kind = "Manager", role = "Manager", years = 3 });
                r.startsNow = true;
                r.message = $"{o.name} appoint you. The new season starts with you in charge.";
                return r;
            }
            if (o.sameLeague)
            {
                TakeOverNow(id);
                r.startsNow = true;
                r.message = $"{o.name} appoint you with immediate effect. You take charge for the rest of the season.";
                return r;
            }
            M.agreedClubId = id;
            AddNews($"{o.name} agree a deal for {S.player.name} to take charge in the summer.");
            r.message = $"{o.name} want you, and you'll take charge in the summer. You finish the season where you are first.";
            return r;
        }

        /// <summary>Step down as national team manager.</summary>
        public bool ResignNationalJob()
        {
            if (string.IsNullOrEmpty(M.nationJob)) return false;
            AddNews($"{S.player.name} steps down as manager of {NationOf(M.nationJob)?.name}.");
            M.nationJob = "";
            return true;
        }

        /// <summary>Take over a club in the same league mid-season: same fixtures and table, a new squad and board.</summary>
        void TakeOverNow(string clubId)
        {
            if (!M.unemployed) EndSpell("Moved on");
            M.unemployed = false;
            S.clubId = clubId;
            M.bids.Clear();
            M.lineup.Clear();
            M.agreedClubId = "";
            foreach (var cup in S.cups) cup.playerClubEntered = cup.alive.Contains(clubId);
            AddNews($"{S.player.name} is the new manager of {ClubName(clubId)}.");
            NewJobTerms(clubId, true);
            ManagerTopUp();
        }

        /// <summary>Jobs open and fill: a full set at the start and every summer, a few changes every few weeks.</summary>
        void RefreshOpenings(bool full)
        {
            var taken = new HashSet<string> { S.clubId, M.nationJob ?? "", M.agreedClubId ?? "" };
            var clubs = ClubsInPlay.Where(c => !taken.Contains(c.id)).ToList();
            if (full)
            {
                M.openings.Clear();
                M.applied.Clear();
            }
            else
            {
                // one or two jobs get filled, one or two open up
                var clubOpen = M.openings.Where(id => !NationTeams.IsNation(id)).ToList();
                int fill = Math.Min(clubOpen.Count, rng.Range(1, 3));
                for (int i = 0; i < fill; i++) M.openings.Remove(clubOpen[rng.Range(0, clubOpen.Count)]);
            }
            int clubTarget = full ? 7 : M.openings.Count(id => !NationTeams.IsNation(id)) + rng.Range(1, 3);
            var mine = clubs.Where(c => S.competitionClubs.Contains(c.id) && !M.openings.Contains(c.id)).ToList();
            if (mine.Count > 0 && !M.openings.Any(id => S.competitionClubs.Contains(id)))
                M.openings.Add(mine[rng.Range(0, mine.Count)].id);
            // mostly clubs around your level, a few above, the odd giant
            var pool = clubs.Where(c => !M.openings.Contains(c.id)).ToList();
            int guard = 0;
            while (M.openings.Count(id => !NationTeams.IsNation(id)) < clubTarget && pool.Count > 0 && guard++ < 200)
            {
                double roll = rng.Value();
                int lo = roll < 0.7 ? M.reputation - 20 : roll < 0.92 ? M.reputation : M.reputation + 20;
                int hi = roll < 0.7 ? M.reputation + 12 : roll < 0.92 ? M.reputation + 25 : 100;
                var band = pool.Where(c => c.reputation >= lo && c.reputation <= hi).ToList();
                var pick = band.Count > 0 ? band[rng.Range(0, band.Count)] : pool[rng.Range(0, pool.Count)];
                M.openings.Add(pick.id);
                pool.Remove(pick);
            }
            if (full || rng.Chance(0.25))
            {
                M.openings.RemoveAll(NationTeams.IsNation);
                var nations = Db.NationList.Where(n => n.ExistsIn(S.seasonYear) && NationTeams.Id(n.code) != M.nationJob).ToList();
                rng.Shuffle(nations);
                foreach (var n in nations.OrderBy(n => Math.Abs(n.strength - (M.reputation + 5)) + rng.Range(0, 25)).Take(3))
                    M.openings.Add(NationTeams.Id(n.code));
            }
        }

        /// <summary>An agreed summer move waits at the review.</summary>
        void AgreedJobAtReview()
        {
            if (string.IsNullOrEmpty(M.agreedClubId)) return;
            var c = Db.Club(M.agreedClubId);
            if (c == null) { M.agreedClubId = ""; return; }
            S.offers.RemoveAll(o => o.clubId == c.id);
            S.offers.Insert(0, new Offer { type = OfferType.Transfer, clubId = c.id, kind = "Manager", role = "Manager", years = 3, wage = ManagerWage(c),
                headline = $"Take charge of {c.name}, as agreed.", detail = $"{LeagueNameOf(c.id)}  ·  budget about {Money(TransferBudget(c))}" });
            S.mustChooseOffer = true;
        }
    }
}

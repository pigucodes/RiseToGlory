using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>Real squads in a player career: your teammates, your rival for the shirt, who scores, and clubs whose
    /// level follows their squad as players age, retire and move.</summary>
    public partial class Career
    {
        /// <summary>The career's real players, or null in a world without squads (the Classics eras).</summary>
        public PeopleState People => S.people != null && S.people.players.Count > 0 ? S.people : null;

        /// <summary>Start the squads for a new career, or for a save from before real squads.</summary>
        void EnsurePeople()
        {
            if (People != null || Db.Squads == null) return;
            if ((Db.Era != null || !string.IsNullOrEmpty(S.eraId)) && Db.Squads.EraPeople == null) return;
            S.people = Core.People.Start(Db, S.seasonYear);
        }

        /// <summary>Your club's squad, best first. Empty without squads.</summary>
        public List<SquadPlayer> Teammates(string clubId = null)
        {
            var p = People;
            if (p == null) return new List<SquadPlayer>();
            return p.Squad(clubId ?? S.clubId).OrderByDescending(x => x.ovr).ToList();
        }

        /// <summary>The teammate you're up against for your place: the best player at your position. Null in the academy,
        /// on international duty or without squads.</summary>
        public SquadPlayer Rival
        {
            get
            {
                if (People == null || S.status == CareerStatus.Academy || S.competitionKey == "youth" || S.competitionKey == "reserve") return null;
                return Core.People.Rival(People, S.clubId, S.player.position);
            }
        }

        /// <summary>How the club's level has moved since the career began, from its squad (0 without squads).</summary>
        float SquadShift(string clubId)
        {
            var p = People;
            if (p == null) return 0f;
            float base0 = p.BaseLevel(clubId);
            if (base0 <= 0) return 0f;
            float shift = p.BestEleven(clubId) - base0;
            if (Db.Era != null) return Math.Max(-5f, Math.Min(5f, shift * 0.5f));   // the era data already moves club levels by decade
            return Math.Max(-10f, Math.Min(10f, shift));
        }

        /// <summary>Who scored a goal for this side that wasn't the career player's. Null without squads.</summary>
        string ScorerName(string clubId)
        {
            var p = People;
            if (p == null || NationTeams.IsNation(clubId)) return null;
            var squad = p.Squad(clubId);
            if (squad.Count == 0) return null;
            var who = Core.People.Scorer(squad, rng);
            if (who == null) return null;
            who.goals++;
            return who.Surname;
        }

        /// <summary>Squad appearances for the season table (rough: the best fourteen play).</summary>
        void CountAppearances(string clubId)
        {
            var p = People;
            if (p == null || NationTeams.IsNation(clubId)) return;
            foreach (var x in p.Squad(clubId).OrderByDescending(x => x.ovr).Take(14)) x.apps++;
        }

        /// <summary>The summer: squads age, change and move, then the career's club levels follow.</summary>
        void PeopleNewSeason()
        {
            var p = People;
            if (p == null) return;
            bool managing = IsManager && !S.manager.unemployed;
            Core.People.NewSeason(p, Db, rng, S.seasonYear, managing ? S.clubId : null);
            if (managing)
            {
                foreach (var x in p.Squad(S.clubId)) x.injury = 0;
                ManagerTopUp();
            }
            foreach (var line in p.transferNews.Take(4)) AddNews(line);
        }
    }
}

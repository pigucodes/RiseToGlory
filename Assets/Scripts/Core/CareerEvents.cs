using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>Events as cards: text slots, effect previews and how often they come.</summary>
    public partial class Career
    {
        /// <summary>How often events come, set from the settings: 0 off, 0.5 rare, 1 normal, 2 often.</summary>
        public static float EventFrequency = 1f;

        /// <summary>The kinds of event; each has its own colour and picture on its card.</summary>
        public static readonly string[] EventCategories = { "training", "club", "media", "personal", "injury", "rival", "fans", "money", "international" };

        /// <summary>Fills an event's text slots: {surname}, {club}, {rival}, {teammate}, {nation}, {manager}.
        /// The teammate is fixed for the week, so the same name shows on the card and in the result.</summary>
        public string EventText(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
            var p = S.player;
            string surname = (p.name ?? "").Split(' ').Last();
            string club = Club?.shortName;
            if (string.IsNullOrEmpty(club)) club = Club?.name ?? "the club";
            return text
                .Replace("{surname}", surname)
                .Replace("{club}", club)
                .Replace("{rival}", Rival?.name ?? "your rival")
                .Replace("{teammate}", EventTeammate())
                .Replace("{nation}", p.nation ?? "your country")
                .Replace("{manager}", "the manager");
        }

        string EventTeammate()
        {
            var mates = Teammates().Where(t => t.id != Rival?.id).OrderBy(t => t.id).ToList();
            if (mates.Count == 0) return "a teammate";
            int i = Math.Abs(S.seasonYear * 53 + S.week * 31 + (S.pendingEventId ?? "").Length * 7) % mates.Count;
            return mates[i].name;
        }

        /// <summary>What a choice will do, as short chips: "+1 Finishing", "Morale +3", "30% injury risk".</summary>
        public List<string> EffectChips(EventEffects fx)
        {
            var chips = new List<string>();
            if (fx == null) return chips;
            var p = S.player;
            foreach (var sc in fx.stats ?? new List<StatChange>())
            {
                Stat stat;
                if (sc.stat == "key") stat = Ratings.KeyStat(p.position);
                else if (!Ratings.TryParseStat(sc.stat, out stat)) continue;
                chips.Add($"{Signed(sc.amount)} {Ratings.Name(stat, p.position)}");
            }
            if (fx.morale != 0) chips.Add($"Morale {Signed(fx.morale)}");
            if (fx.fitness != 0) chips.Add($"Fitness {Signed(fx.fitness)}");
            if (fx.reputation != 0) chips.Add($"Reputation {Signed(fx.reputation)}");
            if (fx.form != 0) chips.Add(fx.form > 0 ? "Form up" : "Form down");
            if (fx.injuryWeeks > 0)
                chips.Add(fx.injuryChance > 0 ? $"{Math.Round(fx.injuryChance * 100)}% injury risk" : $"Out for {fx.injuryWeeks} week{(fx.injuryWeeks == 1 ? "" : "s")}");
            return chips;
        }
    }
}

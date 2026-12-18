using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>A goal in the player's match: when, which side, and whether the player scored (1) or assisted (2).</summary>
    public class GoalMoment
    {
        public int minute;
        public bool forUs;
        public int who;
        public string scorer;   // a real teammate or opponent (null without squads)
    }

    /// <summary>
    /// Builds the live ticker for the player's match: kick-off, chances, saves, the player's own actions,
    /// goals and the final whistle, with the score and the player's live rating after each moment.
    /// Flavour events use their own random generator (seeded from the game state without advancing it),
    /// so the ticker never changes results, ratings or balance.
    /// </summary>
    public partial class Career
    {
        void BuildTicks(MatchReport report, bool playerHome, List<GoalMoment> goals, bool injured)
        {
            var fx = new Random(unchecked((int)(S.rng.s * 2654435761u) ^ (S.week * 7919) ^ S.seasonYear));
            var p = S.player;
            string us = TeamName(S.clubId);
            string them = TeamName(playerHome ? report.awayId : report.homeId);
            bool onPitchAtAll = report.minutes > 0;
            int on = report.onMinute, off = report.offMinute;
            bool OnPitch(int m) => onPitchAtAll && m >= on && m <= off;

            // Raw moments before scores and ratings are filled in. order breaks ties within a minute.
            var raw = new List<(int minute, int order, TickEvent e, double impact)>();
            void Add(int minute, TickKind kind, string text, bool forUs, bool mine = false, bool good = true, double impact = 0, int order = 1)
                => raw.Add((minute, order, new TickEvent { minute = minute, kind = kind, text = text, forUs = forUs, mine = mine, good = good }, impact));

            // ---- Structure ----
            string start = report.selection == Selection.Starter ? "Kick-off. You're in the starting XI."
                : report.selection == Selection.Substitute ? "Kick-off. You start on the bench."
                : report.selection == Selection.Injured ? "Kick-off. You're watching from the stands, injured."
                : "Kick-off. You're not in the squad today.";
            Add(0, TickKind.KickOff, start, true, order: 0);
            Add(45, TickKind.HalfTime, "Half-time.", true, order: 9);

            if (report.selection == Selection.Substitute && onPitchAtAll)
                Add(on, TickKind.SubOn, p.position == Position.GK ? "The keeper is hurt. You come on in goal!" : "You come off the bench.", true, true, order: 0);
            if (report.selection == Selection.Starter && off < 90) Add(off, TickKind.SubOff, "You're substituted.", true, true, order: 8);

            // ---- Goals ----
            bool defensive = Ratings.IsDefensive(p.position);
            foreach (var g in goals)
            {
                if (g.forUs)
                {
                    if (g.who == 1) Add(g.minute, TickKind.Goal, Pick(fx, YouScore), true, true, impact: 1.0);
                    else if (g.who == 2) Add(g.minute, TickKind.Goal, string.Format(Pick(fx, YouAssist), us), true, true, impact: 0.7);
                    else Add(g.minute, TickKind.Goal, g.scorer == null ? string.Format(Pick(fx, TeamGoal), us) : string.Format(Pick(fx, TeamGoalBy), us, g.scorer), true, impact: OnPitch(g.minute) ? 0.1 : 0);
                }
                else
                {
                    bool blame = OnPitch(g.minute) && defensive;
                    Add(g.minute, TickKind.Goal, g.scorer == null ? string.Format(Pick(fx, TeamGoal), them) : string.Format(Pick(fx, TeamGoalBy), them, g.scorer), false, impact: blame ? (p.position == Position.GK ? -0.35 : -0.2) : OnPitch(g.minute) ? -0.05 : 0);
                }
            }

            // ---- Near misses for both sides ----
            int forGoals = goals.Count(g => g.forUs), against = goals.Count - forGoals;
            // Chances never share a minute with a goal or another chance
            var taken = new HashSet<int>(goals.Select(g => g.minute)) { 45, 90 };
            int FreeMinute()
            {
                for (int tries = 0; tries < 40; tries++)
                {
                    int m = RandomMinute(fx);
                    if (!taken.Contains(m)) { taken.Add(m); return m; }
                }
                return RandomMinute(fx);
            }
            int ourChances = 2 + fx.Next(4) + Math.Max(0, forGoals - against);
            int theirChances = 2 + fx.Next(4) + Math.Max(0, against - forGoals);
            for (int i = 0; i < ourChances; i++)
                Add(FreeMinute(), TickKind.Chance, string.Format(Pick(fx, TeamChance), us), true);
            for (int i = 0; i < theirChances; i++)
            {
                int m = FreeMinute();
                if (p.position == Position.GK && OnPitch(m))
                    Add(m, TickKind.Save, Pick(fx, YouSave), true, true, impact: 0.25);
                else
                    Add(m, TickKind.Chance, string.Format(Pick(fx, TheirChance), them), false);
            }

            // ---- The player's own moments ----
            if (onPitchAtAll)
            {
                double goodShare = Math.Max(0.25, Math.Min(0.92, (report.rating - 5.0) / 3.5));
                int count = (int)Math.Round(report.minutes / 90.0 * (2 + fx.Next(3)));
                for (int i = 0; i < count; i++)
                {
                    int m = on + 1 + fx.Next(Math.Max(1, off - on - 1));
                    if (taken.Contains(m)) continue;
                    taken.Add(m);
                    bool good = fx.NextDouble() < goodShare;
                    string text = Pick(fx, good ? GoodActions(p.position) : BadActions(p.position));
                    Add(m, TickKind.Action, text, good, true, good, good ? 0.2 : -0.2);
                }
            }

            if (injured)
                Add(Math.Max(on + 1, off - 1), TickKind.Injury, "You pull up holding your leg. That doesn't look good.", false, true, false, 0, order: 7);

            string ft = forGoals > against ? "Full time. A win!" : forGoals < against ? "Full time. A defeat." : report.cup ? "Full time. All square." : "Full time. Honours even.";
            Add(90, TickKind.FullTime, ft, forGoals >= against, order: 9);

            // ---- Order, then fill in running scores and the live rating ----
            raw = raw.OrderBy(r => r.minute).ThenBy(r => r.order).ToList();
            double totalImpact = raw.Sum(r => r.impact);
            double final = report.rating;
            int h = 0, a = 0;
            double cum = 0;
            report.ticks = new List<TickEvent>();
            foreach (var r in raw)
            {
                var e = r.e;
                if (e.kind == TickKind.Goal)
                {
                    bool homeScored = e.forUs == playerHome;
                    if (homeScored) h++; else a++;
                }
                e.home = h;
                e.away = a;
                cum += r.impact;
                e.rating = LiveRating(e.minute, cum, totalImpact, final, on, off, onPitchAtAll);
                report.ticks.Add(e);
            }
        }

        /// <summary>The rating shown at a minute: drifts from 6.0 towards the final rating as the player's minutes pass,
        /// with the player's moments pushing it up or down along the way. Always ends on the final rating.</summary>
        static float LiveRating(int minute, double cumImpact, double totalImpact, double final, int on, int off, bool played)
        {
            if (!played || minute < on) return 0f;
            double span = Math.Max(1, off - on);
            double f = Math.Max(0, Math.Min(1, (minute - on) / span));
            double r = 6.0 + (final - 6.0) * f + (cumImpact - totalImpact * f) * 0.5;
            if (minute >= off) r = final;
            return (float)Math.Round(Math.Max(3.5, Math.Min(10.0, r)), 1);
        }

        void AddPenaltyTick(MatchReport report, bool won, int ourPens, int theirPens)
        {
            if (report.ticks == null || report.ticks.Count == 0) return;
            var last = report.ticks[report.ticks.Count - 1];
            report.ticks.Add(new TickEvent
            {
                minute = 90,
                kind = TickKind.Penalties,
                forUs = won,
                text = won ? $"Penalties: {TeamName(S.clubId)} win the shoot-out {ourPens}-{theirPens}!" : $"Penalties: {TeamName(S.clubId)} lose the shoot-out {theirPens}-{ourPens}.",
                home = last.home,
                away = last.away,
                rating = last.rating,
            });
        }

        static int RandomMinute(Random r) => 2 + r.Next(88);
        static string Pick(Random r, string[] pool) => pool[r.Next(pool.Length)];

        static readonly string[] YouScore =
        {
            "GOAL! YOU SCORE! A cool finish into the bottom corner!",
            "GOAL! YOU SCORE! Rifled in from the edge of the box!",
            "GOAL! YOU SCORE! A towering header, the keeper had no chance!",
            "GOAL! YOU SCORE! You round the keeper and slot it home!",
            "GOAL! YOU SCORE! First time, top corner. What a strike!",
            "GOAL! YOU SCORE! A poacher's finish from six yards!",
        };

        static readonly string[] YouAssist =
        {
            "GOAL! {0} score. Your pinpoint cross does the damage!",
            "GOAL! {0} score. Your through ball splits the defence!",
            "GOAL! {0} score, and it's your clever pass that made it!",
            "GOAL! {0} score. You square it and it's an easy tap-in!",
        };

        static readonly string[] TeamGoalBy =
        {
            "GOAL! {0} score. {1} drives it low into the corner.",
            "GOAL! {0} score from a corner. {1} bundles it in at the back post.",
            "GOAL! {0} score. {1} rises highest and heads it in.",
            "GOAL! {0} score. {1}'s shot takes a deflection and wrong-foots the keeper.",
            "GOAL! {0} score on the counter-attack. {1} finishes it off.",
            "GOAL! {0} score from the penalty spot. {1} sends the keeper the wrong way.",
            "GOAL! {0} score. {1} curls it into the top corner.",
        };

        static readonly string[] TeamGoal =
        {
            "GOAL! {0} score. A low drive finds the corner.",
            "GOAL! {0} score from a corner. Bundled in at the back post.",
            "GOAL! {0} score with a header.",
            "GOAL! {0} score. A deflection wrong-foots the keeper.",
            "GOAL! {0} score on the counter-attack.",
            "GOAL! {0} score from the penalty spot.",
        };

        static readonly string[] TeamChance =
        {
            "{0} go close. The shot flashes just wide.",
            "Big chance for {0}, but the keeper saves!",
            "{0} hit the woodwork!",
            "Header from {0}, but it drifts over the bar.",
            "{0} have a shot blocked on the line.",
        };

        static readonly string[] TheirChance =
        {
            "{0} go close. That was nearly a goal.",
            "{0} hit the post!",
            "Shot from {0}, tipped over the bar.",
            "{0} waste a good chance, firing over.",
            "Danger! {0} break, but the cross is cleared.",
        };

        static readonly string[] YouSave =
        {
            "What a save from you! Fingertips round the post.",
            "You stand tall and block the one-on-one.",
            "You dive full stretch to keep it out!",
            "A sharp reflex save from you at the near post.",
        };

        static string[] GoodActions(Position pos)
        {
            switch (pos)
            {
                case Position.GK: return new[] { "You claim a dangerous cross with confidence.", "You sweep up a through ball outside your box.", "A long, accurate throw from you starts a counter." };
                case Position.CB: return new[] { "A perfectly timed tackle from you.", "You win a towering header in your own box.", "You throw yourself in front of a goal-bound shot.", "A crucial interception from you." };
                case Position.LB: case Position.RB: return new[] { "You bomb forward and whip in a cross.", "A last-ditch tackle from you stops the winger.", "You win the ball back high up the pitch.", "A smart overlap from you stretches the defence." };
                case Position.CDM: return new[] { "You break up the play in midfield.", "A crunching but fair tackle from you.", "You read it perfectly and intercept.", "You spray a lovely long pass out wide." };
                case Position.CM: return new[] { "You thread a lovely pass through the lines.", "You drive forward with the ball and win a free kick.", "A long-range effort from you, just over.", "You win the midfield battle again." };
                case Position.CAM: return new[] { "A clever reverse pass from you opens them up.", "You dance past two defenders.", "Your curling effort is tipped wide.", "You find space between the lines." };
                case Position.LW: case Position.RW: return new[] { "You skin the full-back and get a cross in.", "You cut inside and force a save.", "A burst of pace from you wins a corner.", "You beat your man with a lovely trick." };
                default: return new[] { "Your shot is well saved.", "You hold the ball up brilliantly.", "You turn your marker and fire just wide.", "A clever run from you drags a defender away." };
            }
        }

        static string[] BadActions(Position pos)
        {
            switch (pos)
            {
                case Position.GK: return new[] { "You spill a routine shot. Scrambled clear.", "Your clearance goes straight out of play.", "You come for a cross and miss it." };
                case Position.CB: case Position.LB: case Position.RB: return new[] { "You're caught out of position.", "You give away a needless free kick.", "Your clearance is sliced into the stands." };
                case Position.CDM: case Position.CM: return new[] { "You give the ball away cheaply.", "A misplaced pass from you.", "You're beaten too easily in midfield." };
                default: return new[] { "You lose the ball on the edge of the box.", "You fire well over from a good position.", "Your heavy touch lets the chance go." };
            }
        }
    }
}

using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RiseToGlory.Game
{
    /// <summary>Career records: the legacy rating against real greats, totals, clubs, best seasons and milestones.</summary>
    public class RecordsScreen : ScreenBase
    {
        Career C => App.Career;
        CareerState S => C.S;

        public override void Build(RectTransform root)
        {
            var page = Ui.Fill(Ui.Rect(root, "Records"), 16);
            Ui.Column(page, 14);

            var bar = Ui.Box(page, new Color(Ui.Bg.r, Ui.Bg.g, Ui.Bg.b, 0.85f), "TopBar");
            Ui.Row(bar, 18, 12).padding = new RectOffset(18, 12, 12, 14);
            Ui.Size(bar, -1, 84);
            Ui.Pin(Ui.KitStripe(bar.transform, C.Club, 5).rectTransform, bottom: true, thickness: 5);
            Ui.Size(Ui.Display(bar.transform, "Career Records", 38, Ui.Accent, TextAlignmentOptions.Left, true, true), 340);
            var who = Ui.Rect(bar.transform, "Who");
            Ui.Column(who, 0, 0, TextAnchor.MiddleLeft);
            Ui.Size(who, -1, -1, 1);
            Ui.Display(who, S.player.name, 30, Ui.Text, TextAlignmentOptions.Left, true, true);
            Ui.Label(who, S.phase == Phase.Retired ? $"Retired at {S.player.age}" : $"Age {S.player.age}  ·  {Ratings.PositionName(S.player.position)}  ·  {S.player.nation}", 17, Ui.Muted);
            Ui.Size(Ui.Button(bar.transform, "Back  (Esc)", Back, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var body = Ui.Rect(page, "Body");
            Ui.Row(body, 14, 0, TextAnchor.UpperLeft).childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);
            BuildLegacy(body);
            BuildTotals(body);
            BuildMilestones(body);
        }

        // ------------------------------------------------------------------ legacy and the greats

        void BuildLegacy(Transform parent)
        {
            var panel = Ui.Panel(parent, "Legacy", null, 8, 20);
            Ui.Size(panel, 560, -1, 0, 1);
            var st = C.LegacyStanding();
            bool retired = S.phase == Phase.Retired;
            Ui.Header(panel.transform, retired ? "Legacy" : "Legacy so far", null, Ui.Text, 20);

            var top = Ui.Rect(panel.transform, "Top");
            Ui.Row(top, 18, 0, TextAnchor.MiddleLeft);
            Ui.Size(top, -1, 120);
            var box = Ui.Box(top, new Color(Ui.Bg.r, Ui.Bg.g, Ui.Bg.b, 0.9f), "Rating");
            Ui.Size(box, 132, 120);
            Ui.Fill(Ui.Display(box.transform, $"{st.rating}", 88, Ui.Accent, TextAlignmentOptions.Center, true, true).rectTransform);
            box.gameObject.AddComponent<Tooltip>().text = "Legacy rating, 1-99: senior club games and goals, caps, and major honours (titles, cups, the Champions League, the World Cup, Ballon d'Ors). The greats are scored the same way.";
            var words = Ui.Rect(top, "Words");
            Ui.Column(words, 2, 0, TextAnchor.MiddleLeft);
            Ui.Size(words, -1, -1, 1);
            Ui.Display(words, Legacy.Title(st.rating), 32, Ui.Text, TextAlignmentOptions.Left, true, true);
            Ui.Label(words, st.rank == 1 ? $"Above every one of the {st.of} greats." : $"Ranks {Career.Ordinal(st.rank)} among {st.of} greats.", 19, Ui.Muted);

            string between = st.above != null && st.below != null ? $"Between <b>{st.above.name}</b> ({Rate(st.above)}) and <b>{st.below.name}</b> ({Rate(st.below)})."
                : st.above != null ? $"Next up: <b>{st.above.name}</b> ({Rate(st.above)})."
                : st.below != null ? $"Ahead of <b>{st.below.name}</b> ({Rate(st.below)}) and everyone else." : "";
            Ui.Label(panel.transform, between, 19);
            if (st.mostLike != null)
                Ui.Label(panel.transform, $"Your career looks most like <b><color={Ui.ColourTag(Ui.Accent)}>{st.mostLike.name}</color></b>'s.", 19);

            // The ladder of greats, with you slotted in
            var list = Ui.Scroll(panel.transform, 2);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            var ladder = App.Db.Legends.Select(l => new { l, r = Rate(l) }).OrderByDescending(x => x.r).ToList();
            bool placed = false;
            int n = 0;
            foreach (var x in ladder)
            {
                if (!placed && st.rating >= x.r) { YouRow(list, ++n, st.rating); placed = true; }
                LegendRow(list, ++n, x.l, x.r);
            }
            if (!placed) YouRow(list, ++n, st.rating);
        }

        static int Rate(LegendData l) => Legacy.Rating(Legacy.Of(l));

        void YouRow(Transform list, int place, int rating)
        {
            var row = Ui.Box(list, Ui.Panel2, "You");
            Ui.Pin(Ui.Box(row.transform, Ui.Accent, "Edge").rectTransform, left: true, thickness: 4);
            LadderRow(row.transform, place, $"{S.player.name} (you)", Legacy.Group(S.player.position), rating, Ui.Accent, true);
        }

        void LegendRow(Transform list, int place, LegendData l, int rating)
        {
            var row = Ui.Box(list, new Color(1, 1, 1, place % 2 == 0 ? 0.025f : 0f), l.name);
            bool real = !string.IsNullOrEmpty(S.legendName) && S.legendName == l.name;
            LadderRow(row.transform, place, real ? l.name + " (real)" : l.name, l.position, rating, Ui.Text, false);
            row.gameObject.AddComponent<Tooltip>().text =
                $"<b>{l.name}</b>  ({l.nation})\n{l.apps} club games, {l.goals} goals  ·  {l.caps} caps, {l.intlGoals} goals\n" +
                Honours(l.leagueTitles, "league title") + Honours(l.domesticCups, "domestic cup") + Honours(l.championsLeagues, "Champions League / Libertadores") +
                Honours(l.worldCups, "World Cup") + Honours(l.continentalTitles, "continental title") + Honours(l.ballonDors, "Ballon d'Or");
        }

        static string Honours(int n, string what) => n <= 0 ? "" : $"{n} {what}{(n > 1 ? "s" : "")}\n";

        static void LadderRow(Transform row, int place, string name, string group, int rating, Color colour, bool bold)
        {
            var g = Ui.Row(row.GetComponent<RectTransform>(), 8, 4);
            g.padding = new RectOffset(10, 10, 3, 3);
            Ui.Size(Ui.Display(row, $"{place}", 20, Ui.Muted, TextAlignmentOptions.Center), 36);
            var label = Ui.Label(row, name, 19, colour, bold ? FontStyles.Bold : FontStyles.Normal);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            Ui.Size(label, -1, -1, 1);
            Ui.Size(Ui.Display(row, group, 16, Ui.Muted, TextAlignmentOptions.Center), 50);
            Ui.Size(Ui.Display(row, $"{rating}", 22, colour, TextAlignmentOptions.Center, true, true), 50);
        }

        // ------------------------------------------------------------------ totals, clubs, best seasons

        void BuildTotals(Transform parent)
        {
            var panel = Ui.Panel(parent, "Totals", null, 8, 20);
            Ui.Size(panel, -1, -1, 1, 1);
            var a = C.LegacyInputs();
            var spells = C.ClubSpells();
            int assists = spells.Where(s => !s.youth).Sum(s => s.assists);
            int peak = S.history.Count > 0 ? Mathf.Max(S.history.Max(h => h.overallEnd), C.Overall) : C.Overall;
            int senior = S.trophies.Count(t => t.kind != "youth");

            Ui.Header(panel.transform, "Senior career", null, Ui.Text, 20);
            var strip = Ui.Rect(panel.transform, "Strip");
            Ui.Row(strip, 0, 0).childForceExpandWidth = true;
            Ui.Size(strip, -1, 78);
            Stat(strip, "Games", a.apps); Stat(strip, "Goals", a.goals); Stat(strip, "Assists", assists);
            Stat(strip, "Caps", a.caps); Stat(strip, "Intl goals", a.intlGoals); Stat(strip, "Trophies", senior);
            Stat(strip, "Hat-tricks", S.hatTricks); Stat(strip, "Peak OVR", peak);

            Ui.Header(panel.transform, "Clubs", null, Ui.Text, 20);
            var list = Ui.Scroll(panel.transform, 2);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            Ui.Label(list, $"<mspace=0.55em><b>{"Club",-26} {"Years",-11} {"Apps",5} {"G",5} {"A",5}</b></mspace>", 18, Ui.Muted);
            foreach (var s in spells)
            {
                string years = s.firstYear == s.lastYear ? $"{s.firstYear}/{(s.firstYear + 1) % 100:00}" : $"{s.firstYear}-{(s.lastYear + 1) % 100:00}";
                string name = C.ClubName(s.clubId) + (s.youth ? " (academy)" : "");
                if (name.Length > 26) name = name.Substring(0, 25) + ".";
                Ui.Label(list, $"<mspace=0.55em>{name,-26} {years,-11} {s.apps,5} {s.goals,5} {s.assists,5}</mspace>", 18, s.youth ? Ui.Muted : Ui.Text);
            }

            var seniorSeasons = S.history.Where(h => !h.youth && h.appearances > 0).ToList();
            if (seniorSeasons.Count > 0)
            {
                Ui.Header(panel.transform, "Best seasons", null, Ui.Text, 20);
                var goals = seniorSeasons.OrderByDescending(h => h.goals).First();
                var rating = seniorSeasons.Where(h => h.appearances >= 10).OrderByDescending(h => h.averageRating).FirstOrDefault() ?? goals;
                Ui.Label(panel.transform, $"Most goals: <b>{goals.goals}</b> in {goals.seasonYear}/{(goals.seasonYear + 1) % 100:00} for {C.ClubName(goals.clubId)}", 19);
                Ui.Label(panel.transform, $"Best average rating: <b>{rating.averageRating:0.00}</b> in {rating.seasonYear}/{(rating.seasonYear + 1) % 100:00} for {C.ClubName(rating.clubId)}", 19);
            }
        }

        static void Stat(Transform parent, string name, int value)
        {
            var col = Ui.Rect(parent, name);
            Ui.Column(col, 0, 0, TextAnchor.MiddleCenter);
            Ui.Display(col, $"{value}", 38, Ui.Text, TextAlignmentOptions.Center, true, true);
            Ui.Display(col, name, 15, Ui.Muted, TextAlignmentOptions.Center);
        }

        // ------------------------------------------------------------------ milestones

        void BuildMilestones(Transform parent)
        {
            var panel = Ui.Panel(parent, "Milestones", null, 6, 20);
            Ui.Size(panel, 460, -1, 0, 1);
            var ms = S.milestones ?? new System.Collections.Generic.List<Milestone>();
            Ui.Header(panel.transform, $"Milestones ({ms.Count})", null, Ui.Text, 20);
            if (ms.Count == 0)
            {
                Ui.Label(panel.transform, "None yet. Your debut, first goal and first cap will land here.", 18, Ui.Muted);
                return;
            }
            var list = Ui.Scroll(panel.transform, 6);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            foreach (var m in Enumerable.Reverse(ms))
            {
                var row = Ui.Box(list, Ui.Panel2, "Milestone");
                Ui.Column(row, 0, 8);
                Ui.Label(row.transform, m.text, 19, Ui.Text);
                Ui.Label(row.transform, $"{m.seasonYear}/{(m.seasonYear + 1) % 100:00}  ·  age {m.age}", 15, Ui.Muted);
            }
        }

        void Back() => App.Refresh();

        public override bool OnBack() { Back(); return true; }
        public override bool OnContinue() { Back(); return true; }
        public override void OnRawKey(string key) { if (key == "r") Back(); }
    }
}

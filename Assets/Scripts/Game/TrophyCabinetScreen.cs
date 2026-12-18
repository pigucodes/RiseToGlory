using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RiseToGlory.Game
{
    /// <summary>Shelves of every trophy the player has won, plus silhouettes of the ones still to win.</summary>
    public class TrophyCabinetScreen : ScreenBase
    {
        const int PerShelf = 6;
        static readonly Color Wood = Ui.Hex("#4A3322");
        static readonly Color WoodEdge = Ui.Hex("#2A1C12");
        static readonly Color Backboard = Ui.Hex("#07100B");
        // The shelves look the same in every theme, so text on them keeps light colours that read on the board.
        static readonly Color ShelfText = Ui.Hex(RiseToGlory.Core.Palette.Chalk);
        static readonly Color ShelfMuted = Ui.Hex(RiseToGlory.Core.Palette.ChalkDim);
        static readonly Color ShelfAccent = Ui.Hex(RiseToGlory.Core.Palette.Signal);

        Career C => App.Career;
        CareerState S => C.S;

        class Group
        {
            public string name;
            public string icon;
            public string kind;
            public List<TrophyRecord> wins = new List<TrophyRecord>();
        }

        public override void Build(RectTransform root)
        {
            var page = Ui.Fill(Ui.Rect(root, "Cabinet"), 16);
            Ui.Column(page, 14);

            // Top bar
            var bar = Ui.Box(page, new Color(Ui.Bg.r, Ui.Bg.g, Ui.Bg.b, 0.85f), "TopBar");
            Ui.Row(bar, 18, 12).padding = new RectOffset(18, 12, 12, 14);
            Ui.Size(bar, -1, 84);
            var stripe = Ui.KitStripe(bar.transform, C.Club, 5);
            Ui.Pin(stripe.rectTransform, bottom: true, thickness: 5);
            Ui.Size(Ui.Display(bar.transform, "Trophy Cabinet", 38, Ui.Accent, TextAlignmentOptions.Left, true, true), 320);
            int senior = S.trophies.Count(t => t.kind != "youth");
            int youth = S.trophies.Count - senior;
            string sub = S.trophies.Count == 0 ? "Nothing yet. Every legend starts somewhere."
                : $"{senior} senior trophies" + (youth > 0 ? $"  ·  {youth} youth titles" : "");
            var who = Ui.Rect(bar.transform, "Who");
            Ui.Column(who, 0, 0, TextAnchor.MiddleLeft);
            Ui.Size(who, -1, -1, 1);
            Ui.Display(who, S.player.name, 30, Ui.Text, TextAlignmentOptions.Left, true, true);
            Ui.Label(who, sub, 17, Ui.Muted);
            Ui.Size(Ui.Button(bar.transform, "Back  (Esc)", Back, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var scroll = Ui.Scroll(page, 18);
            Ui.Size(scroll.parent.parent, -1, -1, 1, 1);

            // Trophies from older saves have no icon stored: look it up by competition name
            var iconByName = new Dictionary<string, string>();
            foreach (var w in C.WinnableTrophies()) iconByName[w.Key] = w.Value;
            string IconOf(TrophyRecord t) => !string.IsNullOrEmpty(t.icon) ? t.icon : iconByName.TryGetValue(t.name, out var i) ? i : "Medal";

            var groups = S.trophies
                .GroupBy(t => t.name)
                .Select(g => new Group { name = g.Key, icon = IconOf(g.First()), kind = g.First().kind, wins = g.OrderBy(t => t.seasonYear).ToList() })
                .OrderBy(g => KindOrder(g.kind))
                .ThenByDescending(g => g.wins.Count)
                .ThenBy(g => g.wins[0].seasonYear)
                .ToList();

            if (groups.Count == 0)
            {
                var empty = Ui.Panel(scroll, "Empty", Backboard, 8, 30);
                Ui.Label(empty.transform, "Your cabinet is empty.", 28, ShelfText, FontStyles.Bold, TextAlignmentOptions.Center);
                Ui.Label(empty.transform, "Win a league title or a cup and it will take pride of place here.", 20, ShelfMuted, FontStyles.Normal, TextAlignmentOptions.Center);
            }
            else
            {
                for (int i = 0; i < groups.Count; i += PerShelf)
                    Shelf(scroll, groups.Skip(i).Take(PerShelf).ToList());
            }

            // Still to win
            var won = new HashSet<string>(groups.Select(g => g.name));
            // Awards are named per league ("Premier League Golden Boot"): any one of them ticks off the award
            var wonAwardIcons = new HashSet<string>(groups.Where(g => g.kind == "award").Select(g => g.icon));
            var missing = C.WinnableTrophies().Where(t => !won.Contains(t.Key) && !wonAwardIcons.Contains(t.Value)).ToList();
            if (missing.Count > 0)
            {
                Ui.Header(scroll, "Still to win", null, Ui.Text, 20);
                var row = Ui.Rect(scroll, "Missing");
                var grid = row.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(170, 196);
                grid.spacing = new Vector2(12, 12);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 9;
                int rows = (missing.Count + 8) / 9;
                Ui.Size(row, -1, rows * 196 + (rows - 1) * 12);
                foreach (var m in missing)
                {
                    var cell = Ui.Box(row, Ui.Tint(0.03f), "Locked");
                    Ui.Column(cell, 4, 8, TextAnchor.UpperCenter);
                    Ui.Icon(cell.transform, Ui.TrophySprite(m.Value), 140, new Color(0, 0, 0, 0.55f));
                    Ui.Label(cell.transform, m.Key, 16, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center);
                }
            }
        }

        void Shelf(Transform parent, List<Group> items)
        {
            var shelf = Ui.Box(parent, Backboard, "Shelf");
            Ui.Column(shelf, 0, 0);
            Ui.Size(shelf, -1, 390);

            // A floodlight pooling down onto the shelf from above.
            var glow = Ui.Box(shelf.transform, new Color(1f, 0.97f, 0.85f, 0.10f), "Floodlight");
            glow.sprite = Art.Glow();
            glow.raycastTarget = false;
            glow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Fill(glow.rectTransform);

            var row = Ui.Rect(shelf.transform, "Items");
            var h = Ui.Row(row, 16, 0, TextAnchor.LowerCenter);
            h.padding = new RectOffset(24, 24, 16, 0);
            h.childForceExpandWidth = false;
            Ui.Size(row, -1, -1, 1, 1);

            foreach (var g in items) Item(row, g);

            // Wooden plank with a darker front edge
            var plank = Ui.Box(shelf.transform, Wood, "Plank");
            Ui.Size(plank, -1, 14);
            var edge = Ui.Box(shelf.transform, WoodEdge, "Edge");
            Ui.Size(edge, -1, 8);
        }

        void Item(Transform parent, Group g)
        {
            var cell = Ui.Rect(parent, g.name);
            Ui.Column(cell, 2, 0, TextAnchor.LowerCenter);
            Ui.Size(cell, 250, 350);

            // Count badge sits above the trophy so it never covers it
            string badge = g.wins.Count > 1 ? $"<color={Ui.ColourTag(ShelfAccent)}><b>x{g.wins.Count}</b></color>" : " ";
            Ui.Size(Ui.Display(cell, badge, 30, ShelfAccent, TextAlignmentOptions.Center, false, true), 250, 32);

            float size = g.kind == "youth" ? 170 : 230;
            var icon = Ui.Icon(cell, Ui.TrophySprite(g.icon), size);
            icon.raycastTarget = true;
            icon.gameObject.AddComponent<Tooltip>().text = TooltipText(g);

            Ui.Size(Ui.Display(cell, g.name, 22, ShelfText, TextAlignmentOptions.Center), 250, 28);
            bool summer = g.kind == "international";   // dated by the summer it's played in
            string seasons = summer
                ? string.Join(", ", g.wins.Select(t => $"{t.seasonYear + 1}"))
                : string.Join(", ", g.wins.Select(t => $"{t.seasonYear % 100:00}/{(t.seasonYear + 1) % 100:00}"));
            if (seasons.Length > 34) seasons = summer
                ? $"{g.wins.Count} times, last {g.wins.Last().seasonYear + 1}"
                : $"{g.wins.Count} times, last {g.wins.Last().seasonYear}/{(g.wins.Last().seasonYear + 1) % 100:00}";
            Ui.Size(Ui.Label(cell, seasons, 15, ShelfMuted, FontStyles.Normal, TextAlignmentOptions.Center), 250, 24);
        }

        string TooltipText(Group g)
        {
            // Summer tournaments are dated by the summer they're played in
            var lines = g.wins.Select(t => t.kind == "international"
                ? $"{t.seasonYear + 1}  {C.ClubName(t.clubId)}"
                : $"{t.seasonYear}/{(t.seasonYear + 1) % 100:00}  {C.ClubName(t.clubId)}");
            return $"<b>{g.name}</b>  x{g.wins.Count}\n" + string.Join("\n", lines);
        }

        static int KindOrder(string kind)
        {
            switch (kind)
            {
                case "international": return 0;
                case "continental": return 1;
                case "league": return 2;
                case "cup": return 3;
                default: return 4;
            }
        }

        void Back() => App.Refresh();

        public override bool OnBack()
        {
            Back();
            return true;
        }

        public override bool OnContinue()
        {
            Back();
            return true;
        }

        public override bool OnTrophies()
        {
            Back();
            return true;
        }
    }
}

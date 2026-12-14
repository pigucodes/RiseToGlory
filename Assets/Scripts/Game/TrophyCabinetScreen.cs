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
        static readonly Color Wood = Ui.Hex("#5A3E2B");
        static readonly Color WoodEdge = Ui.Hex("#3B2819");
        static readonly Color Backboard = Ui.Hex("#11161D");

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
            var bar = Ui.Box(page, Ui.PanelColor, "TopBar");
            Ui.Row(bar, 18, 12);
            Ui.Size(bar, -1, 74);
            Ui.Size(Ui.Label(bar.transform, "TROPHY CABINET", 28, Ui.Accent, FontStyles.Bold), 320);
            int senior = S.trophies.Count(t => t.kind != "youth");
            int youth = S.trophies.Count - senior;
            string sub = S.trophies.Count == 0 ? "Nothing yet. Every legend starts somewhere."
                : $"{senior} senior trophies" + (youth > 0 ? $"  ·  {youth} youth titles" : "");
            Ui.Size(Ui.Label(bar.transform, $"{S.player.name}\n<size=18><color={Ui.ColourTag(Ui.Muted)}>{sub}</color></size>", 24), -1, -1, 1);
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
                Ui.Label(empty.transform, "Your cabinet is empty.", 28, Ui.Text, FontStyles.Bold, TextAlignmentOptions.Center);
                Ui.Label(empty.transform, "Win a league title or a cup and it will take pride of place here.", 20, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center);
            }
            else
            {
                for (int i = 0; i < groups.Count; i += PerShelf)
                    Shelf(scroll, groups.Skip(i).Take(PerShelf).ToList());
            }

            // Still to win
            var won = new HashSet<string>(groups.Select(g => g.name));
            var missing = C.WinnableTrophies().Where(t => !won.Contains(t.Key)).ToList();
            if (missing.Count > 0)
            {
                Ui.Label(scroll, "Still to win", 22, Ui.Muted, FontStyles.Bold);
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
                    var cell = Ui.Box(row, new Color(1, 1, 1, 0.03f), "Locked");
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
            string badge = g.wins.Count > 1 ? $"<color={Ui.ColourTag(Ui.Accent)}><b>x{g.wins.Count}</b></color>" : " ";
            Ui.Size(Ui.Label(cell, badge, 26, Ui.Accent, FontStyles.Bold, TextAlignmentOptions.Center), 250, 32);

            float size = g.kind == "youth" ? 170 : 230;
            var icon = Ui.Icon(cell, Ui.TrophySprite(g.icon), size);
            icon.raycastTarget = true;
            icon.gameObject.AddComponent<Tooltip>().text = TooltipText(g);

            Ui.Size(Ui.Label(cell, $"<b>{g.name}</b>", 19, Ui.Text, FontStyles.Normal, TextAlignmentOptions.Center), 250, 28);
            string seasons = string.Join(", ", g.wins.Select(t => $"{t.seasonYear % 100:00}/{(t.seasonYear + 1) % 100:00}"));
            if (seasons.Length > 34) seasons = $"{g.wins.Count} times, last {g.wins.Last().seasonYear}/{(g.wins.Last().seasonYear + 1) % 100:00}";
            Ui.Size(Ui.Label(cell, seasons, 15, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center), 250, 24);
        }

        string TooltipText(Group g)
        {
            var lines = g.wins.Select(t => $"{t.seasonYear}/{(t.seasonYear + 1) % 100:00}  {C.ClubName(t.clubId)}");
            return $"<b>{g.name}</b>  x{g.wins.Count}\n" + string.Join("\n", lines);
        }

        static int KindOrder(string kind)
        {
            switch (kind)
            {
                case "continental": return 0;
                case "league": return 1;
                case "cup": return 2;
                default: return 3;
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

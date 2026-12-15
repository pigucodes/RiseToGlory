using System;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Every version, newest first, from Data/changelog.json. Esc goes back.</summary>
    public class ChangelogScreen : ScreenBase
    {
        readonly Action back;

        public ChangelogScreen(Action back) { this.back = back; }

        public override void Build(RectTransform root)
        {
            var log = App.Changelog;
            var page = Ui.Fill(Ui.Rect(root, "Changelog"), 0);
            var col = Ui.Column(page, 16, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(150, 150, 70, 60);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 0);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "What's new", 72, Ui.Text, TextAlignmentOptions.Left, true, true);
            Ui.Label(titles, $"Rise to Glory {Changelog.Label(log)}. Things will change, break and get rebalanced.", 20, Ui.Muted);
            Ui.Size(Ui.Button(header, "Back  (Esc)", back, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var holder = Ui.Rect(page, "Holder");
            Ui.Row(holder, 0, 0, TextAnchor.UpperLeft).childForceExpandHeight = true;
            Ui.Size(holder, -1, -1, 1, 1);
            var list = Ui.Scroll(holder, 18);
            Ui.Size(list.parent.parent, 1100, -1, 0, 1);   // scroll view: keep a readable line length

            bool first = true;
            foreach (var v in log.versions)
            {
                var card = Ui.Panel(list, $"v{v.version}", first ? Ui.Panel2 : null, 8, 22);
                card.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().padding.left = 30;
                var edge = Ui.Box(card.transform, first ? Ui.Accent : Ui.Hex(Palette.Track), "Edge");
                edge.raycastTarget = false;
                Ui.Pin(edge.rectTransform, left: true, thickness: 5);

                var top = Ui.Rect(card.transform, "Top");
                Ui.Row(top, 16, 0, TextAnchor.LowerLeft);
                Ui.Size(Ui.Display(top, $"v{v.version}", 34, first ? Ui.Accent : Ui.Text, TextAlignmentOptions.Left, true, true), 150);
                Ui.Size(Ui.Display(top, v.title, 26, Ui.Text, TextAlignmentOptions.Left), -1, -1, 1);
                Ui.Size(Ui.Label(top, first ? $"{v.date}  ·  current" : v.date, 17, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Right), 220);

                foreach (var line in v.changes)
                    Ui.Label(card.transform, $"<color={Ui.ColourTag(Ui.Muted)}>—</color>  {line}", 19);
                first = false;
            }
        }

        public override bool OnBack() { back(); return true; }
    }
}

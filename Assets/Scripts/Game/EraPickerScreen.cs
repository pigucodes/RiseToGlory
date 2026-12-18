using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Pick an era, then how to enter it: your own new player, or one of its greats.</summary>
    public class EraPickerScreen : ScreenBase
    {
        readonly int slot;
        string chosen;

        public EraPickerScreen(int slot, string chosen = null)
        {
            this.slot = slot;
            this.chosen = chosen;
        }

        public override void Build(RectTransform root)
        {
            App.UseEra(chosen ?? "");
            App.UseTheme(Themes.ClassicsMenu);   // the shelf of eras; each era's look starts once you're in it
            var page = Ui.Fill(Ui.Rect(root, "Eras"), 0);
            var col = Ui.Column(page, 18, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(150, 150, 80, 80);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var title = Ui.Display(header, "Choose an era", 72, Ui.Accent, TextAlignmentOptions.Left, true, true);
            Ui.Size(title, -1, -1, 1);
            Ui.Size(Ui.Button(header, "Back  (Esc)", () => App.Show(new ClassicsScreen()), Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var row = Ui.Rect(page, "EraCards");
            var r = Ui.Row(row, 20, 0, TextAnchor.UpperLeft);
            r.childForceExpandHeight = true;
            Ui.Size(row, -1, 420);
            for (int i = 0; i < GameData.EraIds.Length; i++)
            {
                string id = GameData.EraIds[i];
                var db = App.DatabaseFor(id);
                var era = db?.Era;
                bool selected = chosen == id;
                var card = Ui.Panel(row, id, selected ? Ui.Panel2 : (Color?)null, 8, 24);
                Ui.Size(card, -1, -1, 1, 1);
                if (selected) Ui.Pin(Ui.Box(card.transform, Ui.Accent, "Edge").rectTransform, left: true, thickness: 5);
                if (era == null)
                {
                    Ui.Display(card.transform, id, 34, Ui.Muted);
                    Ui.Label(card.transform, "This era's data is missing.", 18, Ui.Bad);
                    continue;
                }
                Ui.Display(card.transform, $"{i + 1}", 26, Ui.Muted);
                Ui.Display(card.transform, era.name, 44, selected ? Ui.Accent : Ui.Text, TextAlignmentOptions.Left, true, true);
                Ui.Label(card.transform, $"From {era.startYear}", 20, Ui.Muted);
                Ui.Label(card.transform, era.tagline, 19, Ui.Text);
                var greats = string.Join(", ", era.legends.Take(5).Select(l => l.name));
                Ui.Label(card.transform, "Greats: " + greats, 17, Ui.Muted);
                Ui.Size(Ui.Button(card.transform, selected ? "Chosen" : "Choose", () => Choose(id), selected ? Ui.ButtonPrimary : Ui.ButtonColor, 48, 20, null, Sound.Select), -1, 48);
            }

            if (chosen == null || App.Db.Era == null)
            {
                Ui.Label(page, "1-3  choose an era      Esc  back", 17, Ui.Muted);
                return;
            }
            Ui.Header(page, App.Db.Era.name, "How do you want to enter it?", Ui.Accent, 22);
            var choices = Ui.Rect(page, "Ways");
            Ui.Row(choices, 20);
            Ui.Size(Ui.Button(choices, "Create your own player", () => App.Show(new CreatePlayerScreen(slot, false, chosen)), Ui.ButtonPrimary, 64, 24,
                "A new player who starts in " + App.Db.Era.startYear + ", alongside and against the era's greats.", Sound.Confirm), 520, 64);
            Ui.Size(Ui.Button(choices, "Play as a legend", () => App.Show(new LegendPickerScreen(slot, chosen)), Ui.ButtonColor, 64, 24,
                "Start as one of the era's greats, at their first club. The rest is up to you.", Sound.Select), 420, 64);
        }

        void Choose(string id)
        {
            chosen = id;
            App.Show(this);
        }

        public override bool OnNumber(int n)
        {
            if (n < 1 || n > GameData.EraIds.Length) return false;
            Choose(GameData.EraIds[n - 1]);
            return true;
        }

        public override bool OnBack()
        {
            App.Show(new ClassicsScreen());
            return true;
        }
    }
}

using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Classics: careers in past eras, in three slots of their own (8-10). An empty slot leads to the era picker.</summary>
    public class ClassicsScreen : ScreenBase
    {
        int pendingDelete = -1;

        public override void Build(RectTransform root)
        {
            App.UseEra("");
            App.UseTheme(Themes.ClassicsMenu);
            var page = Ui.Fill(Ui.Rect(root, "Classics"), 0);
            var col = Ui.Column(page, 16, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(150, 150, 50, 40);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 0);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Classics", 96, Ui.Accent, TextAlignmentOptions.Left, true, true);
            Ui.Label(titles, "Play a career in football's past: your own player among the greats, or one of the greats themselves.", 20, Ui.Muted);
            Ui.Size(Ui.Button(header, "Back  (Esc)", App.ShowMainMenu, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            Ui.Header(page, "Classics careers", "Three slots, kept apart from your other careers.", Ui.Accent, 22);
            var holder = Ui.Rect(page, "Holder");
            Ui.Row(holder, 0, 0, TextAnchor.UpperLeft);
            var cards = Ui.Rect(holder, "Cards");
            Ui.Column(cards, 12);
            Ui.Size(cards, 1100);
            SlotCards.Build(cards, SaveSystem.FirstClassicSlot, SaveSystem.ClassicSlots, pendingDelete, Ui.Accent, Open, Delete);

            Ui.Header(page, "Classics managers", "Run a club in a past era, with its real players.", Ui.Accent, 22);
            var holder2 = Ui.Rect(page, "Holder2");
            Ui.Row(holder2, 0, 0, TextAnchor.UpperLeft);
            var cards2 = Ui.Rect(holder2, "Cards");
            Ui.Column(cards2, 12);
            Ui.Size(cards2, 1100);
            SlotCards.Build(cards2, SaveSystem.FirstClassicManagerSlot, SaveSystem.ClassicManagerSlots, pendingDelete, Ui.Accent, Open, Delete);
            Ui.Label(page, "1-6  open a slot      Esc  back", 17, Ui.Muted);
        }

        void Open(int slot)
        {
            pendingDelete = -1;
            if (SaveSystem.HasSave(slot)) { if (!App.LoadCareer(slot)) Sfx.Play(Sound.Bad); }
            else App.Show(new EraPickerScreen(slot));
        }

        void Delete(int slot)
        {
            if (pendingDelete == slot) { SaveSystem.Delete(slot); pendingDelete = -1; }
            else pendingDelete = slot;
            App.Show(this);
        }

        public override bool OnNumber(int n)
        {
            if (n >= 1 && n <= SaveSystem.ClassicSlots) Open(SaveSystem.FirstClassicSlot + n - 1);
            else if (n > SaveSystem.ClassicSlots && n <= SaveSystem.ClassicSlots + SaveSystem.ClassicManagerSlots)
                Open(SaveSystem.FirstClassicManagerSlot + n - 1 - SaveSystem.ClassicSlots);
            else return false;
            return true;
        }

        public override bool OnBack()
        {
            if (pendingDelete >= 0) { pendingDelete = -1; App.Show(this); return true; }
            App.ShowMainMenu();
            return true;
        }
    }
}

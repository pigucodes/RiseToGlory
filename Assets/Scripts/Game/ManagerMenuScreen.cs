using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Manager mode: three slots of its own (11-13). An empty slot leads to the new manager screen.</summary>
    public class ManagerMenuScreen : ScreenBase
    {
        int pendingDelete = -1;

        public override void Build(RectTransform root)
        {
            App.UseEra("");
            var page = Ui.Fill(Ui.Rect(root, "Manager"), 0);
            var col = Ui.Column(page, 16, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(150, 150, 90, 90);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 0);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Manager", 96, Ui.Accent, TextAlignmentOptions.Left, true, true);
            Ui.Label(titles, "Take charge of a real club with its real players. Pick the team, buy and sell, keep the board happy, and get hired by bigger clubs and national teams.", 20, Ui.Muted);
            Ui.Size(Ui.Button(header, "Back  (Esc)", App.ShowMainMenu, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            Ui.Header(page, "Manager careers", "Three slots, kept apart from your player careers.", Ui.Accent, 22);
            var holder = Ui.Rect(page, "Holder");
            Ui.Row(holder, 0, 0, TextAnchor.UpperLeft);
            var cards = Ui.Rect(holder, "Cards");
            Ui.Column(cards, 12);
            Ui.Size(cards, 1100);
            SlotCards.Build(cards, SaveSystem.FirstManagerSlot, SaveSystem.ManagerSlots, pendingDelete, Ui.Accent, Open, Delete);
            Ui.Label(page, "1-3  open a slot      Esc  back", 17, Ui.Muted);
        }

        void Open(int slot)
        {
            pendingDelete = -1;
            if (SaveSystem.HasSave(slot)) { if (!App.LoadCareer(slot)) Sfx.Play(Sound.Bad); }
            else App.Show(new NewManagerScreen(slot, null));
        }

        void Delete(int slot)
        {
            if (pendingDelete == slot) { SaveSystem.Delete(slot); pendingDelete = -1; }
            else pendingDelete = slot;
            App.Show(this);
        }

        public override bool OnNumber(int n)
        {
            if (n < 1 || n > SaveSystem.ManagerSlots) return false;
            Open(SaveSystem.FirstManagerSlot + n - 1);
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

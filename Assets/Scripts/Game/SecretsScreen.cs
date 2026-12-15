using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Opened with the Konami code on the main menu. Three secret careers (slots 5-7) whose starting
    /// stats you choose; they never appear on the main menu.</summary>
    public class SecretsScreen : ScreenBase
    {
        /// <summary>The secrets menu's own colour: a floodlit purple, so it never reads as the normal game.</summary>
        public static readonly Color Colour = Ui.Hex("#B78CFF");

        int pendingDelete = -1;

        public override void Build(RectTransform root)
        {
            var page = Ui.Fill(Ui.Rect(root, "Secrets"), 0);
            var col = Ui.Column(page, 16, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(150, 150, 90, 90);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 0);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Secrets", 96, Colour, TextAlignmentOptions.Left, true, true);
            Ui.Label(titles, "Up, up, down, down, left, right, left, right, B, A. You found it. Build the player you always wanted.", 20, Ui.Muted);
            Ui.Size(Ui.Button(header, "Back  (Esc)", App.ShowMainMenu, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            Ui.Header(page, "Secret careers", "Choose your starting stats. These careers only live here.", Colour, 22);
            var holder = Ui.Rect(page, "Holder");
            Ui.Row(holder, 0, 0, TextAnchor.UpperLeft);
            var cards = Ui.Rect(holder, "Cards");
            Ui.Column(cards, 12);
            Ui.Size(cards, 1100);
            SlotCards.Build(cards, SaveSystem.FirstSecretSlot, SaveSystem.SecretSlots, pendingDelete, Colour, Open, Delete);
        }

        void Open(int slot)
        {
            pendingDelete = -1;
            if (SaveSystem.HasSave(slot)) { if (!App.LoadCareer(slot)) Sfx.Play(Sound.Bad); }
            else App.Show(new CreatePlayerScreen(slot, true));
        }

        void Delete(int slot)
        {
            if (pendingDelete == slot) { SaveSystem.Delete(slot); pendingDelete = -1; }
            else pendingDelete = slot;
            App.Show(this);
        }

        public override bool OnNumber(int n)
        {
            if (n < 1 || n > SaveSystem.SecretSlots) return false;
            Open(SaveSystem.FirstSecretSlot + n - 1);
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

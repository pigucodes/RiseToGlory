using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Title lockup on the left, five career cards on the right. Space continues the latest career,
    /// 1-5 open a slot. Somewhere in here, a famous old cheat code still works.</summary>
    public class MainMenuScreen : ScreenBase
    {
        int pendingDelete = -1;
        readonly KonamiDetector konami = new KonamiDetector();

        public override void Build(RectTransform root)
        {
            var page = Ui.Fill(Ui.Rect(root, "Menu"), 0);
            var row = Ui.Row(page, 80, 0, TextAnchor.MiddleLeft);
            row.padding = new RectOffset(150, 150, 90, 90);
            row.childForceExpandHeight = true;

            // Left: the lockup and the small stuff.
            var left = Ui.Rect(page, "Title");
            var col = Ui.Column(left, 14, 0, TextAnchor.MiddleLeft);
            col.childForceExpandWidth = false;
            Ui.Size(left, 640, -1, 0, 1);
            Ui.Size(Ui.Display(left, "Football career", 26, Ui.Muted), -1, 30);
            Ui.Size(Ui.Display(left, "Rise to", 150, Ui.Text, TextAlignmentOptions.Left, true, true), -1, 180);
            Ui.Size(Ui.Display(left, "Glory", 150, Ui.Accent, TextAlignmentOptions.Left, true, true), -1, 180);
            Ui.Size(Ui.Rule(left, 0.35f, 2), 480, 2);
            Ui.Size(Ui.Rect(left, "Gap"), -1, 12);
            Ui.Size(Ui.Button(left, "Manager  (M)", () => App.Show(new ManagerMenuScreen()), Ui.ButtonColor, 56, 22,
                "Manage a real club: pick the team, buy and sell real players, win the league, get sacked.", Sound.Select), 480);
            Ui.Size(Ui.Button(left, "Classics  (C)", () => App.Show(new ClassicsScreen()), Ui.ButtonColor, 56, 22,
                "Careers in football's past: the Golden Age, the Maradona era, the Samba stars.", Sound.Select), 480);
            Ui.Size(Ui.Button(left, "Settings", () => App.ShowSettings(App.ShowMainMenu), Ui.ButtonColor, 56, 22, null, Sound.Select), 480);
            Ui.Size(Ui.Button(left, "What's new", App.ShowChangelog, Ui.ButtonColor, 56, 22, null, Sound.Select), 480);
            Ui.Size(Ui.Button(left, "Quit", App.Quit, Ui.ButtonColor, 56, 22, null, Sound.Back), 480);
            Ui.Size(Ui.Rect(left, "Gap"), -1, 12);
            Ui.Label(left, "Space  continue latest      1-5  open a slot", 17, Ui.Muted);

            // Right: the careers.
            var right = Ui.Rect(page, "Careers");
            Ui.Column(right, 12, 0, TextAnchor.MiddleLeft);
            Ui.Size(right, -1, -1, 1);
            Ui.Header(right, "Careers", Latest() >= 0 ? "Pick up where you left off, or start a new one." : "Pick a slot to start your first career.", Ui.Text, 22);
            SlotCards.Build(right, 0, SaveSystem.NormalSlots, pendingDelete, Ui.Accent, Open, Delete);
        }

        void Open(int slot)
        {
            pendingDelete = -1;
            if (SaveSystem.HasSave(slot)) { if (!App.LoadCareer(slot)) Sfx.Play(Sound.Bad); }
            else App.Show(new CreatePlayerScreen(slot));
        }

        void Delete(int slot)
        {
            if (pendingDelete == slot)
            {
                SaveSystem.Delete(slot);
                pendingDelete = -1;
            }
            else pendingDelete = slot;
            App.Show(this);
        }

        /// <summary>The normal slot saved most recently, or -1.</summary>
        static int Latest()
        {
            return SaveSlots.Latest(SaveSystem.NormalSlots, SaveSystem.LastSaved, s => SaveSystem.Peek(s) != null);
        }

        public override bool OnContinue()
        {
            int s = Latest();
            return s >= 0 && App.LoadCareer(s);
        }

        public override bool OnNumber(int n)
        {
            if (n < 1 || n > SaveSystem.NormalSlots) return false;
            Open(n - 1);
            return true;
        }

        public override bool OnBack()
        {
            if (pendingDelete < 0) return false;
            pendingDelete = -1;
            App.Show(this);
            return true;
        }

        public override void OnRawKey(string key)
        {
            if (key == "c") { App.Show(new ClassicsScreen()); return; }
            if (key == "m") { App.Show(new ManagerMenuScreen()); return; }
            if (!konami.Push(key)) return;
            Sfx.Play(Sound.Fanfare);
            App.Show(new SecretsScreen());
        }
    }
}

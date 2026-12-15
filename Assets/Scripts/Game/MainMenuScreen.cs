using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    public class MainMenuScreen : ScreenBase
    {
        bool confirmNew;

        public override void Build(RectTransform root)
        {
            // A big left-aligned lockup over the pitch markings, menu stacked underneath like a broadcast title card.
            var holder = Ui.Rect(root, "Menu");
            holder.anchorMin = holder.anchorMax = new Vector2(0, 0.5f);
            holder.pivot = new Vector2(0, 0.5f);
            holder.anchoredPosition = new Vector2(160, 0);
            holder.sizeDelta = new Vector2(760, 760);
            Ui.Column(holder, 14, 0, TextAnchor.MiddleLeft).childForceExpandWidth = false;

            Ui.Size(Ui.Display(holder, "Football career", 26, Ui.Muted), -1, 30);
            var title = Ui.Display(holder, "Rise to", 150, Ui.Text, TextAlignmentOptions.Left, true, true);
            title.lineSpacing = -30;
            Ui.Size(title, -1, 140);
            Ui.Size(Ui.Display(holder, "Glory", 150, Ui.Accent, TextAlignmentOptions.Left, true, true), -1, 140);
            Ui.Size(Ui.Rule(holder, 0.35f, 2), 520, 2);
            Ui.Size(Ui.Rect(holder, "Gap"), -1, 18);

            var save = SaveSystem.HasSave() ? SaveSystem.Load() : null;
            if (save != null)
            {
                var club = App.Db.Club(save.clubId);
                string sub = save.status == RiseToGlory.Core.CareerStatus.Retired
                    ? $"{save.player.name} (retired)"
                    : $"{save.player.name}, {save.player.age}, {club?.shortName}";
                Ui.Size(Ui.Button(holder, $"Continue  <size=18><alpha=#99>{sub}</alpha></size>", () => App.LoadCareer(), Ui.ButtonPrimary, 64, 26), 520);
            }

            string newLabel = confirmNew ? "Overwrite current save?  Click again to confirm" : "New Career";
            Ui.Size(Ui.Button(holder, newLabel, () =>
            {
                if (save != null && !confirmNew) { confirmNew = true; App.Show(this); return; }
                App.Show(new CreatePlayerScreen());
            }, save == null ? Ui.ButtonPrimary : (confirmNew ? Ui.Warn : Ui.ButtonColor), 64, 26), 520);

            int pct = Mathf.RoundToInt(Sfx.Volume * 100);
            Ui.Size(Ui.Button(holder, $"Sound: {(pct == 0 ? "Off" : pct + "%")}", () =>
            {
                float[] steps = { 0f, 0.25f, 0.5f, 0.7f, 1f };
                int i = System.Array.FindIndex(steps, s => Mathf.Abs(s - Sfx.Volume) < 0.01f);
                Sfx.Volume = steps[(i + 1) % steps.Length];
                Sfx.Play(Sound.Confirm);
                App.Show(this);
            }, Ui.ButtonColor, 56, 22, "Sound effects volume", Sound.Select), 520);
            Ui.Size(Ui.Button(holder, "Quit", App.Quit, Ui.ButtonColor, 56, 22, null, Sound.Back), 520);
            Ui.Size(Ui.Rect(holder, "Gap"), -1, 20);
            Ui.Label(holder, "Space / Enter  continue      1-9  pick an option      Esc  back", 17, Ui.Muted);
        }

        public override bool OnContinue() => SaveSystem.HasSave() && App.LoadCareer();
    }
}

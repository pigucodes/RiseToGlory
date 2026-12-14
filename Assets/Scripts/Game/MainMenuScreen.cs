using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    public class MainMenuScreen : ScreenBase
    {
        bool confirmNew;

        public override void Build(RectTransform root)
        {
            var holder = Ui.Rect(root, "Menu");
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = new Vector2(620, 640);
            Ui.Column(holder, 16, 0, TextAnchor.MiddleCenter);

            Ui.Label(holder, "RISE TO GLORY", 76, Ui.Accent, FontStyles.Bold, TextAlignmentOptions.Center);
            Ui.Label(holder, "Football Career Simulator", 26, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center);
            Ui.Size(Ui.Rect(holder, "Gap"), -1, 30);

            var save = SaveSystem.HasSave() ? SaveSystem.Load() : null;
            if (save != null)
            {
                var club = App.Db.Club(save.clubId);
                string sub = save.status == RiseToGlory.Core.CareerStatus.Retired
                    ? $"{save.player.name} (retired)"
                    : $"{save.player.name}, {save.player.age}, {club?.shortName}";
                Ui.Button(holder, $"Continue  <size=18><color={Ui.ColourTag(Ui.Muted)}>{sub}</color></size>", () => App.LoadCareer(), Ui.ButtonPrimary, 64, 26);
            }

            string newLabel = confirmNew ? "Overwrite current save?  Click again to confirm" : "New Career";
            Ui.Button(holder, newLabel, () =>
            {
                if (save != null && !confirmNew) { confirmNew = true; App.Show(this); return; }
                App.Show(new CreatePlayerScreen());
            }, save == null ? Ui.ButtonPrimary : (confirmNew ? Ui.Warn : Ui.ButtonColor), 64, 26);

            Ui.Button(holder, "Quit", App.Quit, Ui.ButtonColor, 56, 22);
            Ui.Size(Ui.Rect(holder, "Gap"), -1, 20);
            Ui.Label(holder, "Space / Enter = continue   ·   1-9 = pick an option", 18, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center);
        }

        public override void OnContinue()
        {
            if (SaveSystem.HasSave()) App.LoadCareer();
        }
    }
}

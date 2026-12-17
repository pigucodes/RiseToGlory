using System;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Change how your player looks: skin tone, hair, facial hair. Edits the look it's given. Esc goes back.</summary>
    public class LookScreen : ScreenBase
    {
        readonly PlayerLook look;
        readonly ClubData kit;
        readonly Action back;

        public LookScreen(PlayerLook look, ClubData kit, Action back)
        {
            this.look = look;
            this.kit = kit;
            this.back = back;
        }

        public override void Build(RectTransform root)
        {
            var page = Ui.Fill(Ui.Rect(root, "Look"), 0);
            var col = Ui.Column(page, 20, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(150, 150, 60, 50);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 0);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Your look", 72, Ui.Text, TextAlignmentOptions.Left, true, true);
            Ui.Label(titles, "How your player appears on the hub. It doesn't change any stats.", 20, Ui.Muted);
            Ui.Size(Ui.Button(header, "Done  (Esc)", back, Ui.ButtonPrimary, 50, 20, null, Sound.Confirm), 200);

            var body = Ui.Rect(page, "Body");
            Ui.Row(body, 30, 0, TextAnchor.UpperLeft);
            Ui.Size(body, -1, -1, 1, 1);

            // The portrait, big
            var frame = Ui.Panel(body, "Frame", Ui.Panel2, 0, 20);
            Ui.Size(frame, 460, 460);
            Ui.Icon(frame.transform, Art.Portrait(look, kit), 420);

            // The choices
            var opts = Ui.Panel(body, "Options", null, 10, 26);
            Ui.Size(opts, -1, -1, 1);
            Ui.Label(opts.transform, "Skin tone", 18, Ui.Muted);
            Swatches(opts.transform, PlayerLook.SkinTones, PlayerLook.SkinNames, look.skin, i => look.skin = i);
            Ui.Label(opts.transform, "Hair", 18, Ui.Muted);
            var styles = PlayerLook.HairStyles;
            int half = (styles.Length + 1) / 2;
            Ui.Choice(opts.transform, styles.Take(half).ToArray(), look.hairStyle < half ? look.hairStyle : -1, i => Set(() => look.hairStyle = i), 44, 18);
            Ui.Choice(opts.transform, styles.Skip(half).ToArray(), look.hairStyle >= half ? look.hairStyle - half : -1, i => Set(() => look.hairStyle = half + i), 44, 18);
            Ui.Label(opts.transform, "Hair colour", 18, Ui.Muted);
            Swatches(opts.transform, PlayerLook.HairColours, PlayerLook.HairColourNames, look.hairColour, i => look.hairColour = i);
            Ui.Label(opts.transform, "Facial hair", 18, Ui.Muted);
            Ui.Choice(opts.transform, PlayerLook.FacialHair, look.facialHair, i => Set(() => look.facialHair = i), 44, 18);
            Ui.Size(Ui.Rect(opts.transform, "Gap"), -1, 8);
            Ui.Button(opts.transform, "Surprise me", () =>
            {
                var r = PlayerLook.Random((uint)Environment.TickCount);
                look.skin = r.skin; look.hairStyle = r.hairStyle; look.hairColour = r.hairColour; look.facialHair = r.facialHair;
                App.Show(this);
            }, Ui.ButtonColor, 46, 19, null, Sound.Select);
        }

        void Set(Action change)
        {
            change();
            App.Show(this);
        }

        /// <summary>A row of colour buttons; the chosen one is underlined.</summary>
        void Swatches(Transform parent, string[] hexes, string[] names, int selected, Action<int> pick)
        {
            var row = Ui.Rect(parent, "Swatches");
            Ui.Row(row, 10);
            Ui.Size(row, -1, 52);
            for (int i = 0; i < hexes.Length; i++)
            {
                int idx = i;
                var b = Ui.Button(row, "", () => Set(() => pick(idx)), Ui.Hex(hexes[i]), 52, 18, names[i], Sound.Select);
                Ui.Size(b, 72, 52);
                if (i == selected)
                {
                    var mark = Ui.Box(b.transform, Ui.Text, "Chosen");
                    mark.raycastTarget = false;
                    Ui.Pin(mark.rectTransform, bottom: true, thickness: 5);
                }
            }
        }

        public override bool OnBack() { back(); return true; }
    }
}

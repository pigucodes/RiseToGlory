using System;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>The era's greats you can start as: their nation, position, first club and the season they turned 16 or 17.</summary>
    public class LegendPickerScreen : ScreenBase
    {
        readonly int slot;
        readonly string eraId;
        PlayableLegend pending;

        public LegendPickerScreen(int slot, string eraId)
        {
            this.slot = slot;
            this.eraId = eraId;
        }

        public override void Build(RectTransform root)
        {
            App.UseEra(eraId);
            var era = App.Db.Era;
            var page = Ui.Fill(Ui.Rect(root, "Legends"), 0);
            var col = Ui.Column(page, 16, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(150, 150, 80, 80);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 0);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Play as a legend", 72, Ui.Accent, TextAlignmentOptions.Left, true, true);
            Ui.Label(titles, (era?.name ?? eraId) + ". Start where they started. Where it goes from there is yours.", 20, Ui.Muted);
            Ui.Size(Ui.Button(header, "Back  (Esc)", Back, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);
            if (era == null) return;

            var list = Ui.Scroll(page, 8);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            foreach (var l in era.legends)
            {
                var legend = l;
                var club = App.Db.Club(l.clubId);
                bool chosen = pending == l;
                var row = Ui.Box(list, chosen ? Ui.Panel2 : new Color(1, 1, 1, 0.03f), l.name);
                Ui.Row(row, 18, 0, TextAnchor.MiddleLeft).padding = new RectOffset(20, 16, 8, 8);
                Ui.Size(row, -1, 84);
                if (club != null) Ui.Crest(row.transform, club, 60);
                Ui.Flag(row.transform, Ui.FlagSprite(App.Db.FlagCode(l.nation)), 32);
                var info = Ui.Rect(row.transform, "Info");
                Ui.Column(info, 0, 0, TextAnchor.MiddleLeft);
                Ui.Size(info, -1, -1, 1);
                Ui.Display(info, l.name, 30, chosen ? Ui.Accent : Ui.Text, TextAlignmentOptions.Left, true, true);
                Ui.Label(info, $"{l.nation}  ·  {l.position}  ·  {club?.name ?? l.clubId}  ·  {l.startYear}/{(l.startYear + 1) % 100:00}", 18, Ui.Muted);
                Ui.Size(Ui.Button(row.transform, chosen ? $"Start as {l.name}" : "Choose", () => Pick(legend), chosen ? Ui.ButtonPrimary : Ui.ButtonColor, 48, 19,
                    chosen ? $"Start as {l.name}, {club?.name ?? l.clubId}, {l.startYear}." : null, chosen ? Sound.Confirm : Sound.Select), chosen ? 300 : 160, 48);
            }
        }

        void Pick(PlayableLegend l)
        {
            if (pending != l) { pending = l; App.Show(this); return; }
            App.StartCareer(Career.StartLegend(App.Db, l, (uint)Environment.TickCount), slot);
        }

        void Back() => App.Show(new EraPickerScreen(slot, eraId));

        public override bool OnContinue()
        {
            if (pending == null) return false;
            Pick(pending);
            return true;
        }

        public override bool OnBack() { Back(); return true; }
    }
}

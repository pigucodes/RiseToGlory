using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Manager mode: formation, mentality and the eleven. Click a player to put him in or take him out.
    /// Esc goes back.</summary>
    public class TacticsScreen : ScreenBase
    {
        Career C => App.Career;
        CareerState S => C.S;
        ManagerState M => C.M;

        public override void Build(RectTransform root)
        {
            var page = Ui.Fill(Ui.Rect(root, "Tactics"), 0);
            var col = Ui.Column(page, 14, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(90, 90, 44, 36);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            if (C.Club != null) Ui.Crest(header, C.Club, 72);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 2);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Team & tactics", 60, Ui.Text, TextAlignmentOptions.Left, true, true);
            var xi = C.StartingEleven();
            Ui.Label(titles, $"Your eleven rates <b><color={Ui.ColourTag(Ui.Accent)}>{C.ManagedLevel(S.clubId):0.0}</color></b>" +
                $"  <color={Ui.ColourTag(Ui.Muted)}>·  out-of-position players lose a few points  ·  {C.Club?.name}</color>", 21);
            Ui.Size(Ui.Button(header, "Back  (Esc)", () => App.Refresh(), Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var body = Ui.Rect(page, "Body");
            Ui.Row(body, 16, 0, TextAnchor.UpperLeft).childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            // Left: shape, mentality and the eleven in their slots
            var left = Ui.Panel(body, "Shape", null, 8, 20);
            Ui.Size(left, 620, -1, 0, 1);
            Ui.Header(left.transform, "Formation", null, Ui.Text, 18);
            Ui.Choice(left.transform, Career.Formations, System.Array.IndexOf(Career.Formations, M.formation),
                i => { M.formation = Career.Formations[i]; App.Show(this); }, 40, 16);
            Ui.Header(left.transform, "Mentality", "Attacking: more goals at both ends. Defensive: fewer.", Ui.Text, 18);
            Ui.Choice(left.transform, Career.Mentalities, System.Array.IndexOf(Career.Mentalities, M.mentality),
                i => { M.mentality = Career.Mentalities[i]; App.Show(this); }, 40, 16);
            var auto = Ui.Rect(left.transform, "Auto");
            Ui.Row(auto, 10);
            Ui.Size(Ui.Label(auto, "Pick the best eleven every week", 19), -1, -1, 1);
            Ui.Switch(auto, M.autoPick, on => { M.autoPick = on; if (!on) M.lineup = xi.Where(kv => kv.Value != null).Select(kv => kv.Value.id).ToList(); App.Show(this); });

            Ui.Header(left.transform, "Starting eleven", M.autoPick ? "Picked for you." : $"{M.lineup.Count} of 11 picked.", Ui.Text, 18);
            var slots = Ui.Scroll(left.transform, 3);
            Ui.Size(slots.parent.parent, -1, -1, 1, 1);
            foreach (var kv in xi)
            {
                var row = Ui.Box(slots, Ui.Panel2, "Slot");
                Ui.Row(row, 10, 5);
                Ui.Size(Ui.Label(row.transform, kv.Key.ToString(), 17, Ui.Accent, FontStyles.Bold), 52);
                var p = kv.Value;
                Ui.Size(Ui.Label(row.transform, p == null ? "<color=#888>nobody</color>" : $"{p.name}  <color={Ui.ColourTag(Ui.Muted)}>{p.pos}</color>", 19), -1, -1, 1);
                int r = Career.RatingIn(p, kv.Key);
                Ui.Size(Ui.Label(row.transform, $"{r}", 20, p != null && r < p.ovr ? Ui.Warn : Ui.StatColour(r), FontStyles.Bold, TextAlignmentOptions.Right), 44);
            }

            // Right: the whole squad; click to pick or drop
            var right = Ui.Panel(body, "Squad", null, 6, 20);
            Ui.Size(right, -1, -1, 1, 1);
            Ui.Header(right.transform, "Squad", M.autoPick ? "Turn off auto-pick to choose your own eleven." : "Click a player to put him in or take him out of the eleven.", Ui.Text, 18);
            var list = Ui.Scroll(right.transform, 3);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            var inXi = new HashSet<string>(xi.Where(kv => kv.Value != null).Select(kv => kv.Value.id));
            foreach (var p in C.Teammates().OrderBy(p => p.pos == "GK" ? 0 : 1).ThenByDescending(p => p.ovr))
            {
                var id = p.id;
                bool picked = inXi.Contains(id);
                var row = Ui.Button(list, "", () => Toggle(id), picked ? Ui.Panel3 : Ui.Panel2, 36, 16, null, Sound.Select);
                row.interactable = !M.autoPick && p.injury == 0;
                Ui.Row(row.transform, 10, 4);
                Ui.Size(Ui.Label(row.transform, p.pos, 16, Ui.Muted, FontStyles.Bold), 48);
                Ui.Flag(row.transform, Ui.FlagSprite(App.Db.FlagCode(p.nation)), 16);
                string tag = p.injury > 0 ? $"  <color={Ui.ColourTag(Ui.Bad)}>injured {p.injury}w</color>" : picked ? $"  <color={Ui.ColourTag(Ui.Accent)}>XI</color>" : "";
                Ui.Size(Ui.Label(row.transform, p.name + tag, 18), -1, -1, 1);
                Ui.Size(Ui.Label(row.transform, $"{p.AgeIn(S.seasonYear)}", 16, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Right), 36);
                Ui.Size(Ui.Label(row.transform, $"{p.apps}/{p.goals}", 16, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Right), 60);
                Ui.Size(Ui.Label(row.transform, $"{p.ovr}", 19, Ui.StatColour(p.ovr), FontStyles.Bold, TextAlignmentOptions.Right), 40);
            }
        }

        void Toggle(string id)
        {
            if (M.autoPick) return;
            if (M.lineup.Count == 0 || !M.lineup.All(x => C.Teammates().Any(p => p.id == x)))
                M.lineup = C.StartingEleven().Where(kv => kv.Value != null).Select(kv => kv.Value.id).ToList();
            if (M.lineup.Contains(id)) M.lineup.Remove(id);
            else if (M.lineup.Count < 11) M.lineup.Add(id);
            else Sfx.Play(Sound.Bad);   // eleven already picked: take someone out first
            App.Show(this);
        }

        public override bool OnBack() { App.Refresh(); return true; }
    }
}

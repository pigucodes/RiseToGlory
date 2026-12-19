using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>A new manager: name, nationality and any club to start at. With an era id it starts a Classics
    /// manager career in that era. Enter starts.</summary>
    public class NewManagerScreen : ScreenBase
    {
        readonly int slot;
        readonly string eraId;
        string managerName = "";
        int nationIndex = -1;
        int leagueIndex;
        string clubId;

        public NewManagerScreen(int slot, string eraId)
        {
            this.slot = slot;
            this.eraId = eraId ?? "";
        }

        int StartYear()
        {
            if (App.Db.Era != null) return App.Db.Era.startYear;
            var season = App.Db.TopLeague.league.season;
            return season != null && season.Length >= 4 && int.TryParse(season.Substring(0, 4), out var y) ? y : 2026;
        }

        List<string> NationNames => App.Db.Era != null ? App.Db.NationsIn(StartYear()).Select(n => n.name).ToList() : App.Db.Nations;

        public override void Build(RectTransform root)
        {
            App.UseEra(eraId);
            if (App.Db.Era != null) App.Db.ApplyEraYear(StartYear());
            var nations = NationNames;
            if (nationIndex < 0) nationIndex = Mathf.Max(0, nations.IndexOf("England"));

            var page = Ui.Fill(Ui.Rect(root, "NewManager"), 0);
            var col = Ui.Column(page, 14, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(110, 110, 50, 40);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 2);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, App.Db.Era != null ? $"New manager  ·  {App.Db.Era.name}" : "New manager", 60, Ui.Text, TextAlignmentOptions.Left, true, true);
            Ui.Label(titles, "Any club will have you to start with. Bigger clubs give bigger budgets and less patience.", 20, Ui.Muted);
            Ui.Size(Ui.Button(header, "Back  (Esc)", OnBackAction, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var body = Ui.Rect(page, "Body");
            Ui.Row(body, 16, 0, TextAnchor.UpperLeft).childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            var form = Ui.Panel(body, "Form", null, 10, 22);
            Ui.Size(form, 520, -1, 0, 1);
            Ui.Label(form.transform, "Name", 18, Ui.Muted);
            var nameInput = Ui.Input(form.transform, "e.g. Sam Hartley");
            nameInput.text = managerName;
            nameInput.onValueChanged.AddListener(v => managerName = v);
            nameInput.onEndEdit.AddListener(_ => App.Show(this));
            Ui.Label(form.transform, "Nationality", 18, Ui.Muted);
            var nation = Ui.Dropdown(form.transform, nations, 50, nations.Select(n => Ui.FlagSprite(App.Db.FlagCode(n))).ToList());
            nation.value = nationIndex;
            nation.onValueChanged.AddListener(i => { nationIndex = i; App.Show(this); });

            var club = clubId == null ? null : App.Db.Club(clubId);
            Ui.Size(Ui.Rect(form.transform, "Gap"), -1, -1, 0, 1);
            if (club != null)
            {
                var pick = Ui.Rect(form.transform, "Pick");
                Ui.Row(pick, 14);
                Ui.Crest(pick, club, 64);
                Ui.Size(Ui.Label(pick, $"<b>{club.name}</b>\n<size=17><color={Ui.ColourTag(Ui.Muted)}>Rated {club.strength}  ·  reputation {club.reputation}</color></size>", 22), -1, -1, 1);
            }
            bool ready = !string.IsNullOrWhiteSpace(managerName) && club != null;
            var start = Ui.Button(form.transform, ready ? "Take the job  (Enter)" : "Name yourself and pick a club", Start, ready ? Ui.ButtonPrimary : Ui.Panel3, 64, 24, null, Sound.Confirm);
            start.interactable = ready;

            // Right: leagues and clubs
            var right = Ui.Panel(body, "Clubs", null, 8, 20);
            Ui.Size(right, -1, -1, 1, 1);
            var leagues = App.Db.Leagues.Where(l => App.Db.MembersAt(l.league.id, StartYear()).Count > 0).ToList();
            leagueIndex = Mathf.Clamp(leagueIndex, 0, Mathf.Max(0, leagues.Count - 1));
            int half = (leagues.Count + 1) / 2;
            var names = leagues.Select(l => l.league.name).ToArray();
            Ui.Choice(right.transform, names.Take(half).ToArray(), leagueIndex < half ? leagueIndex : -1, i => { leagueIndex = i; App.Show(this); }, 40, 15);
            if (leagues.Count > half)
                Ui.Choice(right.transform, names.Skip(half).ToArray(), leagueIndex >= half ? leagueIndex - half : -1, i => { leagueIndex = half + i; App.Show(this); }, 40, 15);
            var list = Ui.Scroll(right.transform, 4);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            if (leagues.Count == 0) return;
            var league = leagues[leagueIndex];
            var inLeague = new HashSet<string>(App.Db.MembersAt(league.league.id, StartYear()));
            foreach (var c in league.clubs.Where(c => inLeague.Contains(c.id)).OrderByDescending(c => c.strength))
            {
                var id = c.id;
                var row = Ui.Button(list, "", () => { clubId = id; App.Show(this); }, id == clubId ? Ui.Panel3 : Ui.Panel2, 52, 18, null, Sound.Select);
                Ui.Row(row.transform, 12, 6);
                Ui.Crest(row.transform, c, 40);
                Ui.Size(Ui.Label(row.transform, c.name, 20), -1, -1, 1);
                Ui.Size(Ui.Label(row.transform, $"{c.strength}", 20, Ui.StatColour(c.strength), FontStyles.Bold, TextAlignmentOptions.Right), 50);
                Ui.Size(Ui.Label(row.transform, $"rep {c.reputation}", 16, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Right), 80);
            }
        }

        void Start()
        {
            if (string.IsNullOrWhiteSpace(managerName) || clubId == null) return;
            var nations = NationNames;
            string nation = nations.Count > 0 ? nations[Mathf.Clamp(nationIndex, 0, nations.Count - 1)] : "England";
            var career = Career.StartManager(App.Db, managerName.Trim(), nation, 40, clubId, StartYear(), (uint)Environment.TickCount);
            App.StartCareer(career, slot);
        }

        void OnBackAction()
        {
            if (string.IsNullOrEmpty(eraId)) App.Show(new ManagerMenuScreen());
            else App.Show(new EraPickerScreen(slot, eraId));
        }

        public override bool OnContinue() { Start(); return true; }
        public override bool OnBack() { OnBackAction(); return true; }
    }
}

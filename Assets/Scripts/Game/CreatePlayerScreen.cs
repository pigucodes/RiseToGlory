using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RiseToGlory.Game
{
    public class CreatePlayerScreen : ScreenBase
    {
        // Kept across rebuilds of this screen
        string playerName = "";
        int nationIndex;
        Position position = Position.ST;
        int age = 16;
        string academyId;
        int leagueIndex;          // which academy league (country) the list shows
        uint seed = (uint)Environment.TickCount;
        PlayerState preview;
        PlayerLook look;          // appearance, kept across re-rolls

        // Which save slot this career goes into; secret careers (slots 5-7) get a stat editor.
        readonly int slot;
        readonly bool secret;
        Attributes custom;        // edited stats (secret mode), copied from the roll
        int customPotential;

        readonly string eraId;   // Classics era, or "" for the present day

        public CreatePlayerScreen(int slot = 0, bool secret = false, string eraId = "")
        {
            this.slot = slot;
            this.secret = secret;
            this.eraId = eraId ?? "";
        }

        /// <summary>Nations you can be from: every nation today, or those that existed when the era starts.</summary>
        System.Collections.Generic.List<string> NationNames => App.Db.Era != null
            ? App.Db.NationsIn(StartYear()).Select(n => n.name).ToList()
            : App.Db.Nations;

        static readonly Position[] Positions = (Position[])Enum.GetValues(typeof(Position));

        public override void Build(RectTransform root)
        {
            App.UseEra(eraId);
            if (App.Db.Era != null) App.Db.ApplyEraYear(StartYear());   // the start year's ratings, whatever save ran last
            if (preview == null) Roll();
            if (look == null) look = PlayerLook.Random(seed);

            var page = Ui.Fill(Ui.Rect(root, "CreatePlayer"), 40);
            Ui.Column(page, 20);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var title = Ui.Display(header, secret ? "Secret Career" : App.Db.Era != null ? $"{App.Db.Era.name}, {App.Db.Era.startYear}" : "New Career", 56, secret ? SecretsScreen.Colour : Ui.Accent, TextAlignmentOptions.Left, true, true);
            Ui.Size(title, -1, -1, 1);
            Ui.Size(Ui.Button(header, "Back  (Esc)", Back, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var body = Ui.Rect(page, "Body");
            Ui.Row(body, 24, 0, TextAnchor.UpperLeft).childControlHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            BuildForm(body);
            BuildAcademies(body);
        }

        void BuildForm(Transform parent)
        {
            var form = Ui.Panel(parent, "Form", null, 12, 24);
            Ui.Size(form, 760, -1, 0, 1);

            Ui.Header(form.transform, "Player", null, Ui.Text, 22);

            Ui.Label(form.transform, "Name", 18, Ui.Muted);
            var nameInput = Ui.Input(form.transform, "e.g. Jamie Walker");
            nameInput.text = playerName;
            nameInput.onValueChanged.AddListener(v => playerName = v);
            nameInput.onEndEdit.AddListener(_ => App.Show(this));

            var twoCol = Ui.Rect(form.transform, "Row");
            Ui.Row(twoCol, 16).childForceExpandWidth = true;

            var nationCol = Ui.Rect(twoCol, "Nation");
            Ui.Column(nationCol, 6);
            Ui.Label(nationCol, "Nationality", 18, Ui.Muted);
            var nations = NationNames;
            var nation = Ui.Dropdown(nationCol, nations, 50, nations.Select(n => Ui.FlagSprite(App.Db.FlagCode(n))).ToList());
            nation.value = nationIndex;
            nation.onValueChanged.AddListener(i => { nationIndex = i; App.Show(this); });

            var posCol = Ui.Rect(twoCol, "Position");
            Ui.Column(posCol, 6);
            Ui.Label(posCol, "Position", 18, Ui.Muted);
            var pos = Ui.Dropdown(posCol, Positions.Select(p => $"{p}  -  {Ratings.PositionName(p)}").ToList());
            pos.value = Array.IndexOf(Positions, position);
            pos.onValueChanged.AddListener(i => { position = Positions[i]; Roll(); App.Show(this); });

            Ui.Label(form.transform, "Age", 18, Ui.Muted);
            var ageRow = Ui.Rect(form.transform, "Age");
            Ui.Column(ageRow, 0);
            Ui.Choice(ageRow, new[] { "16", "17" }, age == 16 ? 0 : 1, i => { age = 16 + i; Roll(); App.Show(this); }, 48, 22);

            // Preview card
            var card = Ui.Panel(form.transform, "Preview", Ui.Panel2, 10, 20);
            card.GetComponent<VerticalLayoutGroup>().padding.left = 26;
            var cardEdge = Ui.Box(card.transform, Ui.Accent, "Edge");
            cardEdge.raycastTarget = false;
            Ui.Pin(cardEdge.rectTransform, left: true, thickness: 6);
            var top = Ui.Rect(card.transform, "Top");
            Ui.Row(top, 20);
            PortraitButton(top, 120);
            var ovrCol = Ui.Rect(top, "Ovr");
            Ui.Column(ovrCol, 0, 0, TextAnchor.MiddleCenter);
            Ui.Size(ovrCol, 140);
            var shown = secret ? custom : preview.attributes;
            var ovr = Ui.Display(ovrCol, $"{Ratings.Overall(shown, position)}", 84, Ui.Accent, TextAlignmentOptions.Center, true, true);
            ovr.characterSpacing = -2;
            Ui.Display(ovrCol, position.ToString(), 22, Ui.Text, TextAlignmentOptions.Center, true, true);
            var names = NationNames;
            Ui.Flag(top, Ui.FlagSprite(App.Db.FlagCode(names.Count > 0 ? names[Mathf.Clamp(nationIndex, 0, names.Count - 1)] : null)), 40);
            var info = Ui.Label(top,
                $"<b>{(string.IsNullOrWhiteSpace(playerName) ? "Your player" : playerName)}</b>\n" +
                $"<color={Ui.ColourTag(Ui.Muted)}>{Ratings.PositionName(position)} · age {age}</color>\n" +
                (secret ? $"Potential: <b>{customPotential}</b>" : $"Scouted potential: <b>{preview.potentialLow}-{preview.potentialHigh}</b>"), 22);
            Ui.Size(info, -1, -1, 1);

            if (secret)
            {
                StatEditor(card.transform, ovr);
                Ui.Size(Ui.Rect(form.transform, "Spacer"), -1, -1, 0, 1);
                StartButton(form.transform);
                return;
            }

            var stats = Ui.Rect(card.transform, "Stats");
            var grid = stats.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(220, 34);
            grid.spacing = new Vector2(12, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            Ui.Size(stats, -1, 80);
            foreach (var s in Ratings.FaceStats(position))
            {
                int v = preview.attributes.Get(s);
                Ui.Label(stats, $"<color={Ui.ColourTag(Ui.StatColour(v))}><b>{v}</b></color>  {Ratings.Name(s, position)}", 22);
            }

            var buttons = Ui.Rect(card.transform, "Buttons");
            Ui.Row(buttons, 10).childForceExpandWidth = true;
            Ui.Size(buttons, -1, 46);
            Ui.Size(Ui.Button(buttons, "Re-roll attributes", () => { seed = seed * 747796405u + 2891336453u; Roll(); App.Show(this); }, Ui.ButtonColor, 46, 20,
                "Generate a different version of this player. Potential is hidden. Scouts only give a range."), 0, 46, 1);
            Ui.Size(Ui.Button(buttons, "Customise look", OpenLook, Ui.ButtonColor, 46, 20, "Skin tone, hair and facial hair.", Sound.Select), 0, 46, 1);

            Ui.Size(Ui.Rect(form.transform, "Spacer"), -1, -1, 0, 1);
            StartButton(form.transform);
        }

        ClubData KitClub => academyId != null ? App.Db.Club(academyId) : null;

        void OpenLook() => App.Show(new LookScreen(look, KitClub, () => App.Show(this)));

        /// <summary>The portrait in the academy's shirt; click it to change the look.</summary>
        void PortraitButton(Transform parent, float size)
        {
            var b = Ui.Button(parent, "", OpenLook, Ui.Panel3, size, 18, "Customise your look", Sound.Select);
            Ui.Size(b, size, size);
            Ui.Fill(Ui.Icon(b.transform, Art.Portrait(look, KitClub), size).rectTransform);
        }

        void StartButton(Transform parent)
        {
            bool ready = !string.IsNullOrWhiteSpace(playerName) && academyId != null;
            var start = Ui.Button(parent, ready ? "Start Career  (Space)" : "Enter a name and pick an academy", StartCareer, ready ? Ui.ButtonPrimary : Ui.ButtonColor, 64, 24);
            start.interactable = ready;
        }

        /// <summary>Secret mode: a slider (1-99) for each attribute that counts for the position, plus potential.
        /// The overall above updates as you drag.</summary>
        void StatEditor(Transform card, TextMeshProUGUI ovr)
        {
            var grid = Ui.Rect(card, "Editor");
            Ui.Column(grid, 6);
            var faces = Ratings.FaceStats(position).ToList();
            for (int i = 0; i < faces.Count; i += 2)
            {
                var line = Ui.Rect(grid, "Line");
                Ui.Row(line, 18).childForceExpandWidth = true;
                Ui.Size(line, -1, 34);
                for (int j = i; j < Math.Min(i + 2, faces.Count); j++)
                {
                    var stat = faces[j];   // copy: the loop variable is shared by every closure
                    EditRow(line, Ratings.Name(stat, position), custom.Get(stat), 1, 99, v =>
                    {
                        custom.Set(stat, v);
                        ovr.text = $"{Ratings.Overall(custom, position)}";
                    }, stat);
                }
            }
            var potLine = Ui.Rect(grid, "Potential");
            Ui.Row(potLine, 18).childForceExpandWidth = true;
            Ui.Size(potLine, -1, 34);
            EditRow(potLine, "Potential", customPotential, 40, 99, v => customPotential = v, null);
            Ui.Size(Ui.Rect(potLine, "Pad"), 0, 34, 1);
            Ui.Label(card, "Potential is raised to at least your overall when the career starts, so you can still grow.", 16, Ui.Muted);
        }

        static void EditRow(Transform parent, string name, int value, int min, int max, Action<int> set, Stat? stat)
        {
            var row = Ui.Rect(parent, name);
            Ui.Row(row, 8);
            Ui.Size(row, 0, 34, 1);
            Ui.Size(Ui.Label(row, name, 18), 110);
            var num = Ui.Display(row, $"{value}", 22, stat.HasValue ? Ui.StatColour(value) : Ui.Text, TextAlignmentOptions.Right, true, true);
            Ui.Size(num, 40);
            Ui.Slider(row, value, min, max, true, v =>
            {
                int iv = Mathf.RoundToInt(v);
                set(iv);
                num.text = $"{iv}";
                if (stat.HasValue) num.color = Ui.StatColour(iv);
            }, 26);
        }

        void Back()
        {
            if (secret) App.Show(new SecretsScreen());
            else if (eraId != "") App.Show(new EraPickerScreen(slot, eraId));
            else App.ShowMainMenu();
        }

        public override bool OnBack() { Back(); return true; }

        void BuildAcademies(Transform parent)
        {
            var panel = Ui.Panel(parent, "Academies", null, 10, 24);
            Ui.Size(panel, -1, -1, 1, 1);
            Ui.Header(panel.transform, "Choose your academy", null, Ui.Text, 22);
            Ui.Label(panel.transform, "Elite academies develop you faster, but competition for places is fierce. Smaller academies mean more games. Other clubs in the same country can poach you, and if you fall short you can be released.", 19, Ui.Muted);

            var leagues = App.Db.PathwayLeagues;
            leagueIndex = Mathf.Clamp(leagueIndex, 0, leagues.Count - 1);
            if (leagues.Count > 1)
                Ui.Choice(panel.transform, leagues.Select(l => l.league.name).ToArray(), leagueIndex, i =>
                {
                    if (i == leagueIndex) return;
                    leagueIndex = i;
                    academyId = null;   // an academy from the old list is no longer on screen
                    App.Show(this);
                }, 46, 19);
            var league = leagues[leagueIndex];

            var list = Ui.Scroll(panel.transform, 6);
            var header = Ui.Rect(list, "Header");
            Ui.Row(header, 10, 0);
            Ui.Size(Ui.Label(header, "Club", 18, Ui.Muted), -1, -1, 1);
            Ui.Size(Ui.Label(header, "Academy", 18, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center), 120);
            Ui.Size(Ui.Label(header, "U18 level", 18, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center), 120);
            Ui.Size(Ui.Label(header, "First team", 18, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center), 120);

            int myOvr = Ratings.Overall(preview.attributes, position);
            var inLeague = new HashSet<string>(App.Db.MembersAt(league.league.id, StartYear()));   // an era: that year's line-up
            foreach (var c in league.clubs.Where(c => inLeague.Contains(c.id)).OrderByDescending(c => c.academy))
            {
                var club = c;
                bool selected = academyId == c.id;
                var row = Ui.Box(list, selected ? Ui.Panel2 : new Color(1, 1, 1, 0.03f), c.id);
                if (selected)
                {
                    var edge = Ui.Box(row.transform, Ui.Accent, "Selected");
                    edge.raycastTarget = false;
                    Ui.Pin(edge.rectTransform, left: true, thickness: 4);
                }
                Ui.Row(row, 10, 10);
                Ui.Size(row, -1, 54);
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = row;
                Ui.AddSounds(btn, Sound.Select);
                btn.onClick.AddListener(() => { academyId = club.id; App.Show(this); });
                int u18 = Mathf.RoundToInt(44f + c.academy * 0.14f);
                row.gameObject.AddComponent<Tooltip>().text =
                    $"<b>{c.name}</b>\nAcademy rating {c.academy}. A typical starter in the {league.league.youthLeagueName} here is about {u18} OVR (you're {myOvr}).\nFirst-team level {c.strength}.";

                Ui.Crest(row.transform, c, 36);
                Ui.Size(Ui.Label(row.transform, "<b>" + c.name + "</b>", 22), -1, -1, 1);
                Ui.Size(Ui.Label(row.transform, $"{c.academy}", 22, Ui.StatColour(c.academy), FontStyles.Bold, TextAlignmentOptions.Center), 120);
                Ui.Size(Ui.Label(row.transform, $"{u18}", 22, u18 > myOvr + 2 ? Ui.Warn : Ui.Text, FontStyles.Normal, TextAlignmentOptions.Center), 120);
                Ui.Size(Ui.Label(row.transform, $"{c.strength}", 22, Ui.Text, FontStyles.Normal, TextAlignmentOptions.Center), 120);
            }
        }

        void Roll(bool resetCustom = true)
        {
            var names = NationNames;
            string nation = names.Count > 0 ? names[Mathf.Clamp(nationIndex, 0, names.Count - 1)] : "England";
            preview = Career.RollPlayer(playerName, nation, position, age, seed);
            if (resetCustom || custom == null)
            {
                custom = new Attributes();
                for (int i = 0; i < Ratings.StatCount; i++) custom.Set((Stat)i, preview.attributes.Get((Stat)i));
                customPotential = preview.potential;
            }
        }

        void StartCareer()
        {
            if (string.IsNullOrWhiteSpace(playerName) || academyId == null) return;
            Roll(false); // pick up final name and nation with the same seed: same attributes
            preview.name = playerName.Trim();
            if (secret) Career.ApplyCustomStats(preview, custom, customPotential);
            preview.look = look.Clamped();
            var career = Career.StartNew(App.Db, preview, academyId, StartYear(), seed ^ (uint)Environment.TickCount);
            App.StartCareer(career, slot);
        }

        int StartYear()
        {
            if (App.Db.Era != null) return App.Db.Era.startYear;
            var season = App.Db.TopLeague.league.season;
            return season != null && season.Length >= 4 && int.TryParse(season.Substring(0, 4), out var y) ? y : 2026;
        }

        public override bool OnContinue()
        {
            if (string.IsNullOrWhiteSpace(playerName) || academyId == null) return false;
            StartCareer();
            return true;
        }
    }
}

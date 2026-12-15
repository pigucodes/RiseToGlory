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
        uint seed = (uint)Environment.TickCount;
        PlayerState preview;

        static readonly Position[] Positions = (Position[])Enum.GetValues(typeof(Position));

        public override void Build(RectTransform root)
        {
            if (preview == null) Roll();

            var page = Ui.Fill(Ui.Rect(root, "CreatePlayer"), 40);
            Ui.Column(page, 20);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var title = Ui.Display(header, "New Career", 56, Ui.Accent, TextAlignmentOptions.Left, true, true);
            Ui.Size(title, -1, -1, 1);
            Ui.Size(Ui.Button(header, "Back", App.ShowMainMenu, Ui.ButtonColor, 50, 20, null, Sound.Back), 160);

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
            var nation = Ui.Dropdown(nationCol, App.Db.Nations, 50, App.Db.Nations.Select(n => Ui.FlagSprite(App.Db.FlagCode(n))).ToList());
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
            Ui.Row(ageRow, 12).childForceExpandWidth = true;
            foreach (var a in new[] { 16, 17 })
            {
                int value = a;
                Ui.Button(ageRow, $"{a}", () => { age = value; Roll(); App.Show(this); }, age == a ? Ui.Accent : Ui.ButtonColor, 48, 22, null, Sound.Select);
            }

            // Preview card
            var card = Ui.Panel(form.transform, "Preview", Ui.Panel2, 10, 20);
            card.GetComponent<VerticalLayoutGroup>().padding.left = 26;
            var cardEdge = Ui.Box(card.transform, Ui.Accent, "Edge");
            cardEdge.raycastTarget = false;
            Ui.Pin(cardEdge.rectTransform, left: true, thickness: 6);
            var top = Ui.Rect(card.transform, "Top");
            Ui.Row(top, 20);
            var ovrCol = Ui.Rect(top, "Ovr");
            Ui.Column(ovrCol, 0, 0, TextAnchor.MiddleCenter);
            Ui.Size(ovrCol, 140);
            var ovr = Ui.Display(ovrCol, $"{Ratings.Overall(preview.attributes, position)}", 84, Ui.Accent, TextAlignmentOptions.Center, true, true);
            ovr.characterSpacing = -2;
            Ui.Display(ovrCol, position.ToString(), 22, Ui.Text, TextAlignmentOptions.Center, true, true);
            Ui.Flag(top, Ui.FlagSprite(App.Db.FlagCode(App.Db.Nations.Count > 0 ? App.Db.Nations[Mathf.Clamp(nationIndex, 0, App.Db.Nations.Count - 1)] : null)), 40);
            var info = Ui.Label(top,
                $"<b>{(string.IsNullOrWhiteSpace(playerName) ? "Your player" : playerName)}</b>\n" +
                $"<color={Ui.ColourTag(Ui.Muted)}>{Ratings.PositionName(position)} · age {age}</color>\n" +
                $"Scouted potential: <color={Ui.ColourTag(Ui.Accent)}>{preview.potentialLow}-{preview.potentialHigh}</color>", 22);
            Ui.Size(info, -1, -1, 1);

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

            Ui.Button(card.transform, "Re-roll attributes", () => { seed = seed * 747796405u + 2891336453u; Roll(); App.Show(this); }, Ui.ButtonColor, 46, 20,
                "Generate a different version of this player. Potential is hidden. Scouts only give a range.");

            Ui.Size(Ui.Rect(form.transform, "Spacer"), -1, -1, 0, 1);

            bool ready = !string.IsNullOrWhiteSpace(playerName) && academyId != null;
            var start = Ui.Button(form.transform, ready ? "Start Career  (Space)" : "Enter a name and pick an academy", StartCareer, ready ? Ui.ButtonPrimary : Ui.ButtonColor, 64, 24);
            start.interactable = ready;
        }

        void BuildAcademies(Transform parent)
        {
            var panel = Ui.Panel(parent, "Academies", null, 10, 24);
            Ui.Size(panel, -1, -1, 1, 1);
            Ui.Header(panel.transform, "Choose your academy", null, Ui.Text, 22);
            Ui.Label(panel.transform, "Elite academies develop you faster, but competition for places is fierce. Smaller academies mean more games. Other clubs can poach you, and if you fall short you can be released.", 19, Ui.Muted);

            var list = Ui.Scroll(panel.transform, 6);
            var header = Ui.Rect(list, "Header");
            Ui.Row(header, 10, 0);
            Ui.Size(Ui.Label(header, "Club", 18, Ui.Muted), -1, -1, 1);
            Ui.Size(Ui.Label(header, "Academy", 18, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center), 120);
            Ui.Size(Ui.Label(header, "U18 level", 18, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center), 120);
            Ui.Size(Ui.Label(header, "First team", 18, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center), 120);

            int myOvr = Ratings.Overall(preview.attributes, position);
            foreach (var c in App.Db.TopLeague.clubs.OrderByDescending(c => c.academy))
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
                    $"<b>{c.name}</b>\nAcademy rating {c.academy}. A typical U18 starter here is about {u18} OVR (you're {myOvr}).\nFirst-team level {c.strength}.";

                Ui.Crest(row.transform, c, 36);
                Ui.Size(Ui.Label(row.transform, "<b>" + c.name + "</b>", 22), -1, -1, 1);
                Ui.Size(Ui.Label(row.transform, $"{c.academy}", 22, Ui.StatColour(c.academy), FontStyles.Bold, TextAlignmentOptions.Center), 120);
                Ui.Size(Ui.Label(row.transform, $"{u18}", 22, u18 > myOvr + 2 ? Ui.Warn : Ui.Text, FontStyles.Normal, TextAlignmentOptions.Center), 120);
                Ui.Size(Ui.Label(row.transform, $"{c.strength}", 22, Ui.Text, FontStyles.Normal, TextAlignmentOptions.Center), 120);
            }
        }

        void Roll()
        {
            string nation = App.Db.Nations.Count > 0 ? App.Db.Nations[Mathf.Clamp(nationIndex, 0, App.Db.Nations.Count - 1)] : "England";
            preview = Career.RollPlayer(playerName, nation, position, age, seed);
        }

        void StartCareer()
        {
            if (string.IsNullOrWhiteSpace(playerName) || academyId == null) return;
            Roll(); // pick up final name and nation with the same seed: same attributes
            preview.name = playerName.Trim();
            var career = Career.StartNew(App.Db, preview, academyId, StartYear(), seed ^ (uint)Environment.TickCount);
            App.StartCareer(career);
        }

        int StartYear()
        {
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

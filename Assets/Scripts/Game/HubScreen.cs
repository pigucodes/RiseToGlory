using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>The main dashboard: player card, this week's action, league table, news.</summary>
    public class HubScreen : ScreenBase
    {
        Career C => App.Career;
        CareerState S => C.S;

        public override void Build(RectTransform root)
        {
            var page = Ui.Fill(Ui.Rect(root, "Hub"), 16);
            Ui.Column(page, 14);

            BuildTopBar(page);

            var body = Ui.Rect(page, "Body");
            var row = Ui.Row(body, 14, 0, TextAnchor.UpperLeft);
            row.childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            BuildPlayerCard(body);
            BuildCentre(body);
            BuildRight(body);
        }

        // ------------------------------------------------------------------ top bar

        void BuildTopBar(Transform parent)
        {
            var club = C.Club;
            var bar = Ui.Box(parent, Ui.PanelColor, "TopBar");
            Ui.Row(bar, 18, 12);
            Ui.Size(bar, -1, 74);

            Ui.Size(Ui.Label(bar.transform, "RISE TO GLORY", 28, Ui.Accent, FontStyles.Bold), 280);

            var clubBox = Ui.Box(bar.transform, club != null ? Ui.Hex(club.primaryColour) : Ui.Panel2, "Club");
            Ui.Row(clubBox, 0, 8, TextAnchor.MiddleCenter);
            Ui.Size(clubBox, 420, 50);
            var clubColour = club != null ? Ui.Hex(club.primaryColour) : Ui.Panel2;
            string loan = string.IsNullOrEmpty(S.parentClubId) ? "" : $"  <size=16>(loan from {C.ClubName(S.parentClubId)})</size>";
            if (club != null) Ui.Crest(clubBox.transform, club, 42);
            Ui.Size(Ui.Label(clubBox.transform, $"<b>{C.TeamName(S.clubId)}</b>{loan}", 24, Ui.ReadableOn(clubColour), FontStyles.Normal, TextAlignmentOptions.Center), -1, -1, 1);

            string when = S.phase == Phase.Retired ? "Retired"
                : S.phase == Phase.SeasonReview ? $"{C.SeasonLabel}  ·  End of season"
                : $"{C.SeasonLabel}  ·  Week {S.week + 1} of {S.rounds}";
            Ui.Size(Ui.Label(bar.transform, $"{when}\n<size=18><color={Ui.ColourTag(Ui.Muted)}>{S.competitionName}</color></size>", 24), -1, -1, 1);

            string cabinet = S.trophies.Count > 0 ? $"Trophies ({S.trophies.Count})" : "Trophies";
            Ui.Size(Ui.Button(bar.transform, cabinet, App.ShowTrophies, Ui.ButtonColor, 50, 20, "Open your trophy cabinet  (T)", Sound.Select), 190);
            Ui.Size(Ui.Button(bar.transform, "Save & Menu", () => { App.SaveNow(); App.ShowMainMenu(); }, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);
        }

        public override bool OnTrophies()
        {
            App.ShowTrophies();
            return true;
        }

        // ------------------------------------------------------------------ player card

        void BuildPlayerCard(Transform parent)
        {
            var p = S.player;
            var card = Ui.Panel(parent, "PlayerCard", null, 10, 20);
            Ui.Size(card, 440, -1, 0, 1);

            var top = Ui.Rect(card.transform, "Top");
            Ui.Row(top, 16);
            var ovrBox = Ui.Box(top, Ui.Panel2, "Ovr");
            Ui.Column(ovrBox, 0, 8, TextAnchor.MiddleCenter);
            Ui.Size(ovrBox, 120, 120);
            Ui.Label(ovrBox.transform, $"{C.Overall}", 60, Ui.Accent, FontStyles.Bold, TextAlignmentOptions.Center);
            Ui.Label(ovrBox.transform, p.position.ToString(), 20, Ui.Muted, FontStyles.Bold, TextAlignmentOptions.Center);
            ovrBox.gameObject.AddComponent<Tooltip>().text = "Overall rating. Calculated from your attributes, weighted by position.";

            var infoCol = Ui.Rect(top, "Info");
            Ui.Column(infoCol, 2);
            Ui.Size(infoCol, -1, -1, 1);
            Ui.Label(infoCol, $"<b>{p.name}</b>", 28);
            Ui.Label(infoCol, Ratings.PositionName(p.position), 20);
            var nationRow = Ui.Rect(infoCol, "Nation");
            Ui.Row(nationRow, 8);
            Ui.Flag(nationRow, Ui.FlagSprite(App.Db.FlagCode(p.nation)), 20);
            Ui.Size(Ui.Label(nationRow, $"<color={Ui.ColourTag(Ui.Muted)}>{p.nation}  ·  Age {p.age}</color>", 20), -1, -1, 1);
            Ui.Label(infoCol, $"Potential <color={Ui.ColourTag(Ui.Accent)}>{p.potentialLow}-{p.potentialHigh}</color>", 20);

            Section(card.transform, "Attributes");
            foreach (var s in Ratings.FaceStats(p.position))
            {
                int v = p.attributes.Get(s);
                var r = Ui.Rect(card.transform, s.ToString());
                Ui.Row(r, 10);
                Ui.Size(Ui.Label(r, Ratings.Name(s, p.position), 20), 130);
                Ui.Size(Ui.Label(r, $"{v}", 22, Ui.StatColour(v), FontStyles.Bold, TextAlignmentOptions.Right), 44);
                Ui.Bar(r, v / 99f, Ui.StatColour(v), 10);
                float w = Ratings.Weight(p.position, s);
                r.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0);
                r.gameObject.AddComponent<Tooltip>().text = w > 0
                    ? $"{Ratings.Name(s, p.position)}: {Mathf.RoundToInt(w * 100)}% of your overall as a {p.position}."
                    : $"{Ratings.Name(s, p.position)}: doesn't count towards your overall as a {p.position}.";
            }

            Section(card.transform, "Condition");
            Meter(card.transform, "Fitness", p.fitness, p.fitness < 45 ? Ui.Bad : p.fitness < 70 ? Ui.Warn : Ui.Good,
                "Low fitness hurts training, selection and match performance, and raises injury risk. Rest to recover.");
            Meter(card.transform, "Morale", p.morale, p.morale < 40 ? Ui.Bad : p.morale < 65 ? Ui.Warn : Ui.Good,
                "Happy players develop faster. Playing time and good performances lift morale.");
            Meter(card.transform, "Reputation", p.reputation, Ui.Accent,
                "How well known you are. Bigger clubs only come in for players with a reputation.");
            Ui.Label(card.transform, $"Form  <b><color={Ui.ColourTag(FormColour(p.form))}>{p.form:0.0}</color></b>" +
                (p.injuryWeeks > 0 ? $"     <color={Ui.ColourTag(Ui.Bad)}>Injured: {p.injuryWeeks} wk</color>" : ""), 20);

            Section(card.transform, "Contract");
            var k = S.contract;
            Ui.Label(card.transform,
                $"{C.ClubName(k.clubId)}  ·  {k.kind}\n" +
                $"<color={Ui.ColourTag(Ui.Muted)}>{k.role}  ·  £{k.wage:N0}/wk  ·  until {k.endYear + 1}</color>", 19);
        }

        static void Section(Transform parent, string title)
        {
            var t = Ui.Label(parent, title.ToUpperInvariant(), 16, Ui.Muted, FontStyles.Bold);
            t.margin = new Vector4(0, 8, 0, 0);
        }

        static void Meter(Transform parent, string name, int value, Color colour, string tip)
        {
            var r = Ui.Rect(parent, name);
            Ui.Row(r, 10);
            Ui.Size(Ui.Label(r, name, 20), 130);
            Ui.Size(Ui.Label(r, $"{value}", 20, colour, FontStyles.Bold, TextAlignmentOptions.Right), 44);
            Ui.Bar(r, value / 100f, colour, 10);
            r.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0);
            r.gameObject.AddComponent<Tooltip>().text = tip;
        }

        static Color FormColour(float f) => f >= 7.2f ? Ui.Good : f >= 6.5f ? Ui.Text : f >= 6.0f ? Ui.Warn : Ui.Bad;

        // ------------------------------------------------------------------ centre

        void BuildCentre(Transform parent)
        {
            var centre = Ui.Rect(parent, "Centre");
            Ui.Column(centre, 14);
            Ui.Size(centre, -1, -1, 1, 1);

            BuildSeasonStrip(centre);

            var main = Ui.Panel(centre, "Main", null, 12, 22);
            Ui.Size(main, -1, -1, 1, 1);

            switch (S.phase)
            {
                case Phase.Training: BuildTraining(main.transform); break;
                case Phase.Event: BuildEvent(main.transform); break;
                case Phase.Match: BuildPreMatch(main.transform); break;
                case Phase.SeasonReview: BuildReview(main.transform); break;
                case Phase.Retired: BuildRetired(main.transform); break;
            }
        }

        void BuildSeasonStrip(Transform parent)
        {
            var st = S.season;
            var strip = Ui.Box(parent, Ui.PanelColor, "SeasonStats");
            var row = Ui.Row(strip, 0, 10);
            row.childForceExpandWidth = true;
            Ui.Size(strip, -1, 84);
            StatBox(strip.transform, "Apps", $"{st.appearances}");
            StatBox(strip.transform, "Starts", $"{st.starts}");
            StatBox(strip.transform, "Goals", $"{st.goals}");
            StatBox(strip.transform, "Assists", $"{st.assists}");
            StatBox(strip.transform, "Avg rating", st.appearances > 0 ? $"{st.AverageRating:0.00}" : "-");
            StatBox(strip.transform, "POTM", $"{st.motm}");
            StatBox(strip.transform, "Position", S.phase == Phase.Retired ? "-" : Career.Ordinal(C.LeaguePosition()));
        }

        static void StatBox(Transform parent, string name, string value)
        {
            var col = Ui.Rect(parent, name);
            Ui.Column(col, 0, 0, TextAnchor.MiddleCenter);
            Ui.Label(col, value, 30, Ui.Text, FontStyles.Bold, TextAlignmentOptions.Center);
            Ui.Label(col, name, 16, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Center);
        }

        void BuildTraining(Transform main)
        {
            var nm = C.NextMatch();
            Heading(main, "This week", nm == null
                ? "No fixture this week."
                : $"Next: {CompetitionTag(nm)}<b>{C.TeamName(nm.home)}</b> vs <b>{C.TeamName(nm.away)}</b>  ({(nm.home == S.clubId ? "home" : "away")})  ·  opposition level {Mathf.RoundToInt(C.TeamLevel(nm.home == S.clubId ? nm.away : nm.home))}");

            if (S.lastMatch.valid) MatchCard(main, S.lastMatch);

            Ui.Label(main, "Choose this week's training", 22, Ui.Text, FontStyles.Bold);
            var opts = C.TrainingOptions();
            var grid = Ui.Rect(main, "Options");
            var g = grid.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            g.cellSize = new Vector2(330, 74);
            g.spacing = new Vector2(10, 10);
            g.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            Ui.Size(grid, -1, 74 * ((opts.Count + 2) / 3) + 10 * ((opts.Count - 1) / 3));
            for (int i = 0; i < opts.Count; i++)
            {
                var o = opts[i];
                string stats = o.stats.Length > 0 ? string.Join(", ", o.stats.Select(s => Ratings.Name(s, S.player.position))) : "";
                string tip = $"<b>{o.name}</b>\n{o.description}" + (stats.Length > 0 ? $"\nImproves: {stats}" : "") + (o.fitnessCost > 0 ? $"\nFitness cost: {o.fitnessCost}" : "");
                var colour = o.rest || o.rehab ? Ui.Panel3 : Ui.ButtonColor;
                Ui.Button(grid, $"<size=16><color={Ui.ColourTag(Ui.Muted)}>[{i + 1}]</color></size>  {o.name}" + (stats.Length > 0 && stats.Length < 40 ? $"\n<size=16><color={Ui.ColourTag(Ui.Muted)}>{stats}</color></size>" : ""),
                    () => DoTrain(o.id), colour, 74, 21, tip);
            }

            if (S.player.fitness < 45)
                Ui.Label(main, "You're exhausted. Consider resting this week.", 19, Ui.Warn);

            NewsBlock(main);
        }

        void BuildEvent(Transform main)
        {
            TrainingSummary(main);
            var e = C.PendingEvent();
            if (e == null) { C.ResolveEvent(0); App.Refresh(); return; }

            var box = Ui.Panel(main, "Event", Ui.Panel2, 12, 22);
            Ui.Label(box.transform, e.title, 30, Ui.Accent, FontStyles.Bold);
            Ui.Label(box.transform, e.text, 22);
            for (int i = 0; i < e.choices.Count; i++)
            {
                int idx = i;
                Ui.Button(box.transform, $"[{i + 1}]  {e.choices[i].label}", () => DoEvent(idx), Ui.ButtonColor, 54, 21);
            }
            Ui.Size(Ui.Rect(main, "Spacer"), -1, -1, 0, 1);
        }

        void BuildPreMatch(Transform main)
        {
            TrainingSummary(main);
            if (!string.IsNullOrEmpty(S.lastEventTitle))
            {
                var box = Ui.Panel(main, "EventResult", Ui.Panel2, 6, 16);
                Ui.Label(box.transform, S.lastEventTitle, 22, Ui.Accent, FontStyles.Bold);
                Ui.Label(box.transform, S.lastEventResult, 20);
            }

            var nm = C.NextMatch();
            Ui.Size(Ui.Rect(main, "Spacer"), -1, -1, 0, 1);
            string label = nm == null ? "Continue  (Space)"
                : nm.cup ? $"Play {nm.competition} {nm.round} vs {C.TeamName(nm.home == S.clubId ? nm.away : nm.home)}  (Space)"
                : $"Play match vs {C.TeamName(nm.home == S.clubId ? nm.away : nm.home)}  (Space)";
            Ui.Button(main, label, DoMatch, nm != null && nm.cup ? Ui.Hex("#8957E5") : Ui.ButtonPrimary, 70, 26);
        }

        static string CompetitionTag(Career.UpcomingMatch nm)
        {
            if (!nm.cup) return "";
            return $"<color={Ui.ColourTag(Ui.Accent)}>{nm.competition} · {nm.round}</color>  ";
        }

        void TrainingSummary(Transform main)
        {
            var t = S.lastTraining;
            if (!t.valid) return;
            var box = Ui.Panel(main, "Training", Ui.Panel2, 6, 16);
            Ui.Label(box.transform, $"Training: {t.focus}", 22, Ui.Text, FontStyles.Bold);
            Ui.Label(box.transform, string.Join("   ", t.lines), 20, t.overallAfter > t.overallBefore ? Ui.Good : Ui.Text);
        }

        void MatchCard(Transform parent, MatchReport m)
        {
            var box = Ui.Panel(parent, "LastMatch", Ui.Panel2, 6, 16);
            if (m.selection == Selection.NoFixture)
            {
                Ui.Label(box.transform, m.summary, 20, Ui.Muted);
                return;
            }
            string comp = m.cup ? $"<color={Ui.ColourTag(Ui.Accent)}>{m.competition}{(string.IsNullOrEmpty(m.cupRound) ? "" : " · " + m.cupRound)}</color>  " : "";
            string pens = m.penalties ? (m.penaltiesWon ? "  (won on penalties)" : "  (lost on penalties)") : "";
            var scoreRow = Ui.Rect(box.transform, "Score");
            Ui.Row(scoreRow, 10, 0);
            Ui.Size(scoreRow, -1, 40);
            Ui.Size(Ui.Label(scoreRow, $"{comp}Last match:", 22), -1, -1, 0);
            Ui.Crest(scoreRow, App.Db.Club(m.homeId), 34);
            Ui.Size(Ui.Label(scoreRow, $"<b>{C.TeamName(m.homeId)} {m.homeGoals}-{m.awayGoals} {C.TeamName(m.awayId)}</b>", 22), -1, -1, 0);
            Ui.Crest(scoreRow, App.Db.Club(m.awayId), 34);
            if (pens.Length > 0) Ui.Size(Ui.Label(scoreRow, pens.Trim(), 20, Ui.Muted), -1, -1, 0);
            Ui.Size(Ui.Rect(scoreRow, "Fill"), -1, -1, 1);
            var colour = m.minutes == 0 ? Ui.Muted : m.rating >= 7.5f ? Ui.Good : m.rating >= 6.5f ? Ui.Text : Ui.Warn;
            Ui.Label(box.transform, m.summary, 20, colour);

            var feed = Ui.Scroll(box.transform, 2);
            Ui.Size(feed.parent.parent, -1, 150, 1, 0);
            foreach (var line in m.feed)
            {
                bool mine = line.Contains("YOU") || line.Contains("Your") || line.Contains("You ");
                Ui.Label(feed, line, 18, mine ? Ui.Accent : Ui.Muted);
            }
        }

        void NewsBlock(Transform main)
        {
            Ui.Size(Ui.Rect(main, "Spacer"), -1, -1, 0, 1);
            if (S.news.Count == 0) return;
            Section(main, "News");
            foreach (var n in S.news.Take(4)) Ui.Label(main, n, 17, Ui.Muted);
        }

        void BuildReview(Transform main)
        {
            Heading(main, "End of season review", $"{C.SeasonLabel}  ·  {S.competitionName}");
            foreach (var n in S.reviewNotes) Ui.Label(main, "·  " + n, 21);

            Section(main, S.offers.Count > 0 ? "Your options" : "No offers");
            var list = Ui.Scroll(main, 8);
            for (int i = 0; i < S.offers.Count; i++)
            {
                var o = S.offers[i];
                int idx = i;
                var row = Ui.Box(list, Ui.Panel2, "Offer");
                Ui.Row(row, 14, 14);
                var club = App.Db.Club(o.clubId);
                if (club != null) Ui.Crest(row.transform, club, 56);
                var flagCode = o.type == OfferType.Retire ? null : C.LeagueFlagOf(o.clubId);
                var flag = string.IsNullOrEmpty(flagCode) ? null : Ui.FlagSprite(flagCode);
                if (flag != null) Ui.Flag(row.transform, flag, 28);
                Ui.Size(Ui.Label(row.transform, $"<b>{o.headline}</b>\n<size=18><color={Ui.ColourTag(Ui.Muted)}>{o.detail}</color></size>", 21), -1, -1, 1);
                var colour = o.type == OfferType.Retire ? Ui.Bad : Ui.ButtonPrimary;
                Ui.Size(Ui.Button(row.transform, $"[{i + 1}] {(o.type == OfferType.Retire ? "Retire" : "Accept")}", () => DoOffer(idx), colour, 52, 20, null, o.type == OfferType.Retire ? Sound.Back : Sound.Confirm), 180);
            }

            if (!S.mustChooseOffer)
                Ui.Button(main, $"Stay at {C.ClubName(S.clubId)} and start next season  (Space)", () => DoStay(), Ui.ButtonColor, 62, 22, null, Sound.Confirm);
            else
                Ui.Label(main, "You need to choose one of the options above.", 19, Ui.Warn);
        }

        void BuildRetired(Transform main)
        {
            var p = S.player;
            Heading(main, "Career over", $"{p.name} retired at {p.age}.");
            int apps = S.history.Sum(h => h.appearances), goals = S.history.Sum(h => h.goals), assists = S.history.Sum(h => h.assists);
            int peak = S.history.Count > 0 ? S.history.Max(h => h.overallEnd) : C.Overall;
            Ui.Label(main, $"{apps} appearances  ·  {goals} goals  ·  {assists} assists  ·  peak overall {peak}", 24, Ui.Accent, FontStyles.Bold);
            var senior = S.trophies.Where(t => t.kind != "youth").ToList();
            Ui.Label(main, senior.Count == 0 ? "No senior trophies." : "Trophies: " + string.Join(", ", senior.GroupBy(t => t.name).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key)), 20, Ui.Text);
            HistoryTable(main);
            Ui.Button(main, "Trophy cabinet  (T)", App.ShowTrophies, Ui.ButtonColor, 56, 22, null, Sound.Select);
            Ui.Button(main, "Main menu", App.ShowMainMenu, Ui.ButtonColor, 56, 22, null, Sound.Back);
        }

        void HistoryTable(Transform parent)
        {
            var list = Ui.Scroll(parent, 2);
            Ui.Label(list, $"<mspace=0.55em><b>{"Season",-7}  {"Age",3}   {"Club",-26} {"Competition",-22} {"Apps",4} {"G",4} {"A",4}  {"Avg",5}  {"OVR",3}</b></mspace>", 18, Ui.Muted);
            foreach (var h in S.history)
            {
                string club = C.ClubName(h.clubId) + (h.onLoan ? " (loan)" : "");
                Ui.Label(list, $"<mspace=0.55em>{h.seasonYear}/{(h.seasonYear + 1) % 100:00}  {h.age,3}   {club,-26} {h.competition,-22} {h.appearances,4} {h.goals,4} {h.assists,4}  {h.averageRating,5:0.00}  {h.overallEnd,3}</mspace>", 18);
            }
        }

        static void Heading(Transform parent, string title, string sub)
        {
            Ui.Label(parent, title, 32, Ui.Text, FontStyles.Bold);
            if (!string.IsNullOrEmpty(sub)) Ui.Label(parent, sub, 20, Ui.Muted);
        }

        // ------------------------------------------------------------------ right column

        void BuildRight(Transform parent)
        {
            var panel = Ui.Panel(parent, "Table", null, 4, 18);
            Ui.Size(panel, 500, -1, 0, 1);
            Ui.Label(panel.transform, S.competitionName, 24, Ui.Text, FontStyles.Bold);

            var header = Ui.Rect(panel.transform, "Header");
            TableRowLayout(header, "#", "Team", "P", "GD", "Pts", Ui.Muted, 17, false, null, true);

            var list = Ui.Scroll(panel.transform, 0);
            var table = C.SortedTable();
            for (int i = 0; i < table.Count; i++)
            {
                var r = table[i];
                bool me = r.clubId == S.clubId;
                var rowBox = Ui.Box(list, me ? Ui.Panel3 : (i % 2 == 0 ? Ui.PanelColor : Ui.Panel2), r.clubId);
                TableRowLayout(rowBox.transform, $"{i + 1}", C.ClubName(r.clubId), $"{r.played}", $"{r.goalsFor - r.goalsAgainst:+0;-0;0}", $"{r.points}", me ? Ui.Accent : Ui.Text, 19, me, App.Db.Club(r.clubId), true);
            }

            var cupLines = C.CupStatusLines();
            if (cupLines.Count > 0 && S.phase != Phase.Retired)
            {
                Section(panel.transform, "Cups");
                foreach (var line in cupLines)
                    Ui.Label(panel.transform, line, 17, line.EndsWith("Winners!") ? Ui.Accent : line.Contains("Out in") ? Ui.Muted : Ui.Text);
            }

            if (S.trophies.Count > 0 && S.phase != Phase.Retired)
            {
                Section(panel.transform, $"Trophies ({S.trophies.Count})");
                Ui.Label(panel.transform, string.Join(", ", S.trophies.GroupBy(t => t.name).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key)), 16, Ui.Accent);
            }

            if (S.history.Count > 0 && S.phase != Phase.Retired)
            {
                Section(panel.transform, "Career");
                foreach (var h in S.history.AsEnumerable().Reverse().Take(4))
                    Ui.Label(panel.transform, $"{h.seasonYear}/{(h.seasonYear + 1) % 100:00}  {C.ClubName(h.clubId)}{(h.onLoan ? " (loan)" : "")}: {h.appearances} apps, {h.goals} g, {h.assists} a, {h.averageRating:0.00}", 16, Ui.Muted);
            }
        }

        static void TableRowLayout(Transform row, string pos, string team, string p, string gd, string pts, Color colour, float size, bool bold, ClubData club = null, bool crestColumn = false)
        {
            var g = Ui.Row(row.GetComponent<RectTransform>(), 6, 4);
            g.padding = new RectOffset(8, 8, 4, 4);
            var style = bold ? FontStyles.Bold : FontStyles.Normal;
            Ui.Size(Ui.Label(row, pos, size, colour, style, TextAlignmentOptions.Center), 34);
            if (crestColumn)
            {
                if (club != null) Ui.Crest(row, club, 24);
                else Ui.Size(Ui.Rect(row, "NoCrest"), 24, 24);
            }
            Ui.Size(Ui.Label(row, team, size, colour, style), -1, -1, 1);
            Ui.Size(Ui.Label(row, p, size, colour, style, TextAlignmentOptions.Center), 40);
            Ui.Size(Ui.Label(row, gd, size, colour, style, TextAlignmentOptions.Center), 50);
            Ui.Size(Ui.Label(row, pts, size, colour, FontStyles.Bold, TextAlignmentOptions.Center), 50);
        }

        // ------------------------------------------------------------------ actions (mouse and keyboard)

        void DoTrain(string id)
        {
            int before = C.Overall;
            C.Train(id);
            var t = S.lastTraining;
            if (t.overallAfter > before) Sfx.Play(Sound.OverallUp, 0.06f);
            else if (t.lines.Any(l => l.StartsWith("+"))) Sfx.Play(Sound.StatUp, 0.06f);
            if (S.phase == Phase.Event) Sfx.Play(Sound.Event, 0.35f);
            App.Refresh();
        }

        void DoEvent(int i)
        {
            int injuredBefore = S.player.injuryWeeks;
            int ovrBefore = C.Overall;
            C.ResolveEvent(i);
            if (S.player.injuryWeeks > injuredBefore) Sfx.Play(Sound.Bad, 0.05f);
            else if (C.Overall > ovrBefore) Sfx.Play(Sound.OverallUp, 0.05f);
            else if (S.lastEventResult != null && S.lastEventResult.Contains("+")) Sfx.Play(Sound.StatUp, 0.05f, 0.7f);
            App.Refresh();
        }

        void DoMatch()
        {
            int injuredBefore = S.player.injuryWeeks;
            int trophiesBefore = S.trophies.Count;
            C.PlayMatch();
            var m = S.lastMatch;

            // Matches with a ticker play out live; the ticker handles sounds and returns to the hub
            if (m.valid && m.selection != Selection.NoFixture && m.ticks != null && m.ticks.Count > 0)
            {
                App.SaveNow();
                App.Show(new MatchTickerScreen(S.phase == Phase.SeasonReview, S.trophies.Count > trophiesBefore));
                return;
            }
            if (m.valid && m.selection != Selection.NoFixture)
            {
                int forGoals = m.playerIsHome ? m.homeGoals : m.awayGoals;
                int against = m.playerIsHome ? m.awayGoals : m.homeGoals;
                bool won = forGoals > against || (m.penalties && m.penaltiesWon);
                bool lost = forGoals < against || (m.penalties && !m.penaltiesWon);
                Sfx.Play(Sound.FullTime);
                if (m.goals > 0) Sfx.Play(Sound.Goal, 0.75f, 1f);
                else if (won) Sfx.Play(Sound.Goal, 0.75f, 0.5f);
                else if (lost) Sfx.Play(Sound.Bad, 0.8f, 0.5f);
                if (S.trophies.Count > trophiesBefore) Sfx.Play(Sound.Fanfare, 1.4f);
                if (m.manOfTheMatch) Sfx.Play(Sound.StatUp, 1.6f);
                if (S.player.injuryWeeks > 0 && injuredBefore == 0) Sfx.Play(Sound.Bad, 1.2f);
            }
            if (S.phase == Phase.SeasonReview) Sfx.Play(Sound.Fanfare, 1.9f);
            App.Refresh();
        }

        void DoOffer(int i)
        {
            C.AcceptOffer(i);
            if (S.phase == Phase.Retired) Sfx.Play(Sound.Fanfare, 0.3f);
            App.Refresh();
        }

        bool DoStay()
        {
            if (!C.StayPut()) return false;
            App.Refresh();
            return true;
        }

        // ------------------------------------------------------------------ keyboard

        public override bool OnContinue()
        {
            switch (S.phase)
            {
                case Phase.Match: DoMatch(); return true;
                case Phase.SeasonReview: return DoStay();
                default: return false;
            }
        }

        public override bool OnNumber(int n)
        {
            int i = n - 1;
            switch (S.phase)
            {
                case Phase.Training:
                    var opts = C.TrainingOptions();
                    if (i >= opts.Count) return false;
                    DoTrain(opts[i].id);
                    return true;
                case Phase.Event:
                    var e = C.PendingEvent();
                    if (e == null || i >= e.choices.Count) return false;
                    DoEvent(i);
                    return true;
                case Phase.SeasonReview:
                    if (i >= S.offers.Count) return false;
                    DoOffer(i);
                    return true;
                default:
                    return false;
            }
        }
    }
}
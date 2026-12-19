using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RiseToGlory.Game
{
    /// <summary>The main dashboard: player card, this week's action, league table, news.</summary>
    public partial class HubScreen : ScreenBase
    {
        Career C => App.Career;
        CareerState S => C.S;
        bool confirmSim;   // "Sim season" waits for a second click

        public override void Build(RectTransform root)
        {
            if (EventCardUp) { BuildEventCard(root); return; }
            var page = Ui.Fill(Ui.Rect(root, "Hub"), 16);
            Ui.Column(page, 14);

            // The current club's crest as a huge, barely-there watermark behind everything.
            var crest = Ui.CrestSprite(C.Club);
            if (crest != null)
            {
                var mark = Ui.Icon(page, crest, 620, Ui.Tint(0.04f));
                mark.GetComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
                var mrt = mark.rectTransform;
                mrt.anchorMin = mrt.anchorMax = new Vector2(0.47f, 0.46f);
                mrt.sizeDelta = new Vector2(620, 620);
            }

            BuildMasthead(page);
            BuildTopBar(page);

            var body = Ui.Rect(page, "Body");
            var row = Ui.Row(body, 14, 0, TextAnchor.UpperLeft);
            row.childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            if (C.IsManager) BuildManagerCard(body); else BuildPlayerCard(body);
            BuildCentre(body);
            BuildRight(body);
        }

        // ------------------------------------------------------------------ era touches

        /// <summary>A line above the top bar in the Classics eras: the Golden Age's programme masthead, the Maradona Era's teletext page header.</summary>
        void BuildMasthead(Transform parent)
        {
            string texture = Ui.Theme.texture;
            if (texture == "halftone")
            {
                var line = Ui.Display(parent, "Official programme", 18, Ui.Muted, TextAlignmentOptions.Center);
                line.fontStyle |= FontStyles.UpperCase;
                line.characterSpacing = 8;
                Ui.Size(line, -1, 22);
            }
            else if (texture == "scanlines")
            {
                var strip = Ui.Box(parent, Color.black, "Teletext");
                Ui.Row(strip, 20, 0).padding = new RectOffset(14, 14, 2, 2);
                Ui.Size(strip, -1, 30);
                Ui.Size(Ui.Display(strip.transform, "P302  Rise to Glory", 22, Ui.Accent), -1, -1, 1);
                Ui.Size(Ui.Display(strip.transform, $"{S.seasonYear}/{(S.seasonYear + 1) % 100:00}  Wk {S.week + 1}", 22, Ui.Text, TextAlignmentOptions.Right), 260);
            }
        }

        // ------------------------------------------------------------------ top bar

        void BuildTopBar(Transform parent)
        {
            var club = C.Club;
            var bar = Ui.Box(parent, new Color(Ui.Bg.r, Ui.Bg.g, Ui.Bg.b, 0.85f), "TopBar");
            Ui.Row(bar, 22, 12).padding = new RectOffset(18, 12, 10, 14);
            Ui.Size(bar, -1, 84);
            var stripe = Ui.KitStripe(bar.transform, club, 5);
            Ui.Pin(stripe.rectTransform, bottom: true, thickness: 5);

            Ui.Size(Ui.Display(bar.transform, "Rise to Glory", 34, Ui.Accent, TextAlignmentOptions.Left, true, true), 230).minWidth = 150;
            Ui.Size(Ui.Box(bar.transform, new Color(Ui.Text.r, Ui.Text.g, Ui.Text.b, 0.18f), "Divider"), 1, 46);

            if (club != null) Ui.Crest(bar.transform, club, 54);
            var clubCol = Ui.Rect(bar.transform, "Club");
            Ui.Column(clubCol, 0, 0, TextAnchor.MiddleLeft);
            Ui.Size(clubCol, 340).minWidth = 180;   // shrinks on narrower screens instead of overflowing
            Ui.Display(clubCol, C.TeamName(S.clubId), 32, Ui.Text, TextAlignmentOptions.Left, true, true);
            Ui.Label(clubCol, string.IsNullOrEmpty(S.parentClubId) ? S.competitionName : $"On loan from {C.ClubName(S.parentClubId)}", 17, Ui.Muted);

            var tour = InTournament ? S.tournament : null;
            string when = S.phase == Phase.Retired ? "Retired"
                : S.phase == Phase.SeasonReview ? "End of season"
                : tour != null ? tour.stage
                : $"Week {S.week + 1} <color={Ui.ColourTag(Ui.Muted)}>of {S.rounds}</color>";
            var whenCol = Ui.Rect(bar.transform, "When");
            Ui.Column(whenCol, 0, 0, TextAnchor.MiddleRight);
            Ui.Size(whenCol, -1, -1, 1).minWidth = 150;
            Ui.Display(whenCol, when, 30, Ui.Text, TextAlignmentOptions.Right);
            Ui.Label(whenCol, tour != null ? $"{tour.year} {tour.name}" : $"Season {C.SeasonLabel}", 17, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Right);

            string cabinet = S.trophies.Count > 0 ? $"Trophies ({S.trophies.Count})" : "Trophies";
            RadioStrip(bar.transform);
            Ui.Size(Ui.Button(bar.transform, cabinet, App.ShowTrophies, Ui.ButtonColor, 50, 20, "Open your trophy cabinet  (T)", Sound.Select), 170);
            Ui.Size(Ui.Button(bar.transform, "Settings", () => App.ShowSettings(() => App.Show(new HubScreen())), Ui.ButtonColor, 50, 20, null, Sound.Select), 150);
            Ui.Size(Ui.Button(bar.transform, "Save & Menu", () => { App.SaveNow(); App.ShowMainMenu(); }, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);
        }

        /// <summary>Now playing, with play/pause and skip. With no songs it points you at the Radio folder.</summary>
        void RadioStrip(Transform bar)
        {
            var strip = Ui.Rect(bar, "Radio");
            Ui.Row(strip, 6, 0, TextAnchor.MiddleLeft);
            Ui.Size(strip, 330, 50).minWidth = 200;
            if (!Radio.HasSongs)
            {
                var b = Ui.Button(strip, "Radio: add songs", () => App.ShowSettings(() => App.Show(new HubScreen())), Ui.ButtonColor, 44, 16,
                    "Drop .ogg, .mp3 or .wav files in the Radio folder (Settings > Audio > Open folder).", Sound.Select);
                Ui.Size(b, 330, 44);
                return;
            }
            var play = Ui.Button(strip, Radio.Paused ? ">" : "||", null, Ui.ButtonColor, 44, 20, "Play / pause the radio", Sound.Select);
            Ui.Size(play, 48, 44);
            var playLabel = play.GetComponentInChildren<TextMeshProUGUI>();
            play.onClick.AddListener(() => { Radio.Toggle(); playLabel.text = Radio.Paused ? ">" : "||"; });
            Ui.Size(Ui.Button(strip, ">>", Radio.Skip, Ui.ButtonColor, 44, 20, "Next song", Sound.Select), 48, 44);
            var col = Ui.Rect(strip, "Now");
            Ui.Column(col, 0, 0, TextAnchor.MiddleLeft);
            Ui.Size(col, -1, -1, 1);
            Ui.Display(col, "Radio", 14, Ui.Muted);
            var now = Ui.Label(col, Radio.NowPlaying, 17, Ui.Text);
            now.textWrappingMode = TextWrappingModes.NoWrap;
            now.overflowMode = TextOverflowModes.Ellipsis;
            now.gameObject.AddComponent<NowPlayingLabel>().label = now;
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
            card.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().padding.left = 26;
            Ui.Size(card, 440, -1, 0, 1);
            var stripe = Ui.KitStripe(card.transform, C.Club, 6, true);
            Ui.Pin(stripe.rectTransform, left: true, thickness: 6);

            var top = Ui.Rect(card.transform, "Top");
            Ui.Row(top, 18);

            // The big overall, with the position on an angled tab in the corner.
            var ovrBox = Ui.Box(top, new Color(Ui.Bg.r, Ui.Bg.g, Ui.Bg.b, 0.9f), "Ovr");
            Ui.Column(ovrBox, 0, 0, TextAnchor.MiddleCenter);
            Ui.Size(ovrBox, 132, 132);
            var ovrEdge = Ui.Box(ovrBox.transform, new Color(Ui.Text.r, Ui.Text.g, Ui.Text.b, 0.25f), "Edge");
            ovrEdge.raycastTarget = false;
            Ui.Pin(ovrEdge.rectTransform, bottom: true, thickness: 2);
            var ovr = Ui.Display(ovrBox.transform, $"{C.Overall}", 92, Ui.Accent, TextAlignmentOptions.Center, true, true);
            ovr.characterSpacing = -2;
            if (lastStateShown == S && lastOverallShown > 0 && C.Overall != lastOverallShown)
            {
                var up = ovr.gameObject.AddComponent<CountUp>();
                up.label = ovr; up.from = lastOverallShown; up.to = C.Overall;
            }
            lastOverallShown = C.Overall;
            lastStateShown = S;
            var posTab = Ui.Box(ovrBox.transform, Ui.Text, "Position");
            posTab.sprite = Art.CutBoth();
            posTab.type = UnityEngine.UI.Image.Type.Sliced;
            posTab.raycastTarget = false;
            posTab.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
            var prt = posTab.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(1, 1);
            prt.sizeDelta = new Vector2(66, 26);
            prt.anchoredPosition = new Vector2(10, 10);
            var posLabel = Ui.Display(posTab.transform, p.position.ToString(), 18, Ui.Ink, TextAlignmentOptions.Center, true, true);
            Ui.Fill(posLabel.rectTransform);
            ovrBox.gameObject.AddComponent<Tooltip>().text = "Overall rating. Calculated from your attributes, weighted by position.";

            // Portrait in the club's shirt: click to change the look
            var face = Ui.Button(top, "", () => App.Show(new LookScreen(p.look ??= PlayerLook.Of(p), C.Club, () => App.Refresh())),
                new Color(Ui.Bg.r, Ui.Bg.g, Ui.Bg.b, 0.9f), 132, 18, "Change your look", Sound.Select);
            Ui.Size(face, 132, 132);
            Ui.Fill(Ui.Icon(face.transform, Art.Portrait(PlayerLook.Of(p), C.Club), 132).rectTransform);

            var potCol = Ui.Rect(top, "Potential");
            Ui.Column(potCol, 0, 0, TextAnchor.MiddleLeft);
            Ui.Size(potCol, -1, 132, 1);
            Ui.Label(potCol, "Potential", 17, Ui.Muted);
            Ui.Display(potCol, $"{p.potentialLow}-{p.potentialHigh}", 30, Ui.Text, TextAlignmentOptions.Left, true, true);

            var infoCol = Ui.Rect(card.transform, "Info");
            Ui.Column(infoCol, 2, 0, TextAnchor.MiddleLeft);
            Ui.Display(infoCol, p.name, 34, Ui.Text, TextAlignmentOptions.Left, true, true);
            var nationRow = Ui.Rect(infoCol, "Nation");
            Ui.Row(nationRow, 8);
            Ui.Flag(nationRow, Ui.FlagSprite(App.Db.FlagCode(p.nation)), 20);
            Ui.Size(Ui.Label(nationRow, $"{p.nation}  <color={Ui.ColourTag(Ui.Muted)}>·  {Ratings.PositionName(p.position)}  ·  Age {p.age}</color>", 19), -1, -1, 1);
            var intl = S.international ?? new InternationalState();
            string status = C.InternationalStatus;
            var intlLine = Ui.Label(infoCol, $"International  <b>{intl.caps}</b> caps  ·  <b>{intl.goals}</b> goals  ·  " +
                $"<color={Ui.ColourTag(C.CalledUp ? Ui.Good : Ui.Muted)}>{status}</color>", 18, Ui.Text);
            intlLine.gameObject.AddComponent<Tooltip>().text = C.MyNationTeam == null
                ? "Your nation isn't in the national team data."
                : $"{p.nation} call up players rated about {C.CallUpThreshold} or better (2 more when out of form). International weeks fall four times a season.";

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
            Meter(card.transform, "Reputation", p.reputation, Ui.Text,
                "How well known you are. Bigger clubs only come in for players with a reputation.");
            Ui.Label(card.transform, $"Form  <b><color={Ui.ColourTag(FormColour(p.form))}>{p.form:0.0}</color></b>" +
                (p.injuryWeeks > 0 ? $"     <color={Ui.ColourTag(Ui.Bad)}>Injured: {p.injuryWeeks} wk</color>" : ""), 20);

            Section(card.transform, "Contract");
            var k = S.contract;
            Ui.Label(card.transform,
                $"{C.ClubName(k.clubId)}  ·  {k.kind}\n" +
                $"<color={Ui.ColourTag(Ui.Muted)}>{k.role}  ·  £{k.wage:N0}/wk  ·  until {k.endYear + 1}</color>\n" +
                $"Value  <b><color={Ui.ColourTag(Ui.Accent)}>{Career.FormatMoney(C.MarketValue)}</color></b>", 19);

            var rival = C.Rival;
            if (rival != null)
            {
                var line = Ui.Label(card.transform, $"Rival  <b>{rival.name}</b>  <color={Ui.ColourTag(C.Overall >= rival.ovr ? Ui.Good : Ui.Warn)}>{rival.ovr}</color>" +
                    $"  <color={Ui.ColourTag(Ui.Muted)}>{rival.pos}, {rival.AgeIn(S.seasonYear)}</color>", 19);
                line.gameObject.AddComponent<Tooltip>().text = "The teammate you're competing with for a starting place. Out-rate him and in good form, the shirt is yours.";
            }
        }

        // So the overall counts up when it has changed since the hub was last shown (same career only).
        static int lastOverallShown;
        static CareerState lastStateShown;

        static void Section(Transform parent, string title)
        {
            var h = Ui.Header(parent, title, null, Ui.Text, 17);
            h.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().padding.top = 8;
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
            if (S.phase == Phase.Training || S.phase == Phase.Event || S.phase == Phase.Match)
            {
                var actions = Ui.Rect(main.transform, "Actions");
                Ui.Row(actions, 10).childForceExpandWidth = true;
                Ui.Size(actions, -1, 46);
                SimSeasonButton(actions);
                if (C.IsManager) ManagerButtons(actions);
                else if (!InTournament) AgentButton(actions);   // the agent works the transfer window, not the tournament
                if (C.People != null && !InTournament && !C.IsManager)
                    Ui.Size(Ui.Button(actions, "Squad  (Q)", () => App.Show(new SquadScreen()), Ui.ButtonColor, 46, 18,
                        "Your teammates, your rival for the shirt, and every club's real players.", Sound.Select), 0, 46, 1);
            }
        }

        /// <summary>Opens the agent: ask any club whether they'd sign you.</summary>
        void AgentButton(Transform parent)
        {
            var b = Ui.Button(parent, "Talk to your agent  (A)", () => App.Show(new AgentScreen()), Ui.ButtonColor, 46, 18,
                $"Worth {Career.FormatMoney(C.MarketValue)}. Ask any club whether they'd sign you ({C.AgentApproachesLeft} approaches left this season).", Sound.Select);
            Ui.Size(b, 0, 46, 1);
        }

        public override void OnRawKey(string key)
        {
            if (C.IsManager)
            {
                if (key == "q" && !C.M.unemployed) App.Show(new TacticsScreen());
                if (key == "b" && C.TransferWindowOpen) App.Show(new TransferScreen());
                if (key == "j" && S.phase != Phase.Retired) App.Show(new JobsScreen());
                return;
            }
            if (key == "a" && S.phase != Phase.Retired && !InTournament) App.Show(new AgentScreen());
            if (key == "r") App.Show(new RecordsScreen());
            if (key == "q" && C.People != null && !InTournament) App.Show(new SquadScreen());
        }

        /// <summary>Plays out the rest of the season in one go and stops at the season review.</summary>
        void SimSeasonButton(Transform main)
        {
            string tip = "Play out every remaining week: training repeats your last focus (resting when tired), " +
                         "events take the first choice and matches skip the ticker. Stops at the season review, so offers stay your call.";
            string what = InTournament ? "tournament" : "season";
            if (InTournament) tip = "Play out the rest of the tournament without the ticker. Stops at the first week of the new season.";
            var b = Ui.Button(main, confirmSim ? $"Sure? Click again to sim the rest of the {what}" : InTournament ? "Sim the rest of the tournament" : "Sim to end of season",
                () =>
                {
                    if (!confirmSim) { confirmSim = true; App.Show(this); return; }
                    int trophiesBefore = S.trophies.Count;
                    C.SimulateRestOfSeason();
                    Sfx.Play(Sound.FullTime, 0f, 1f, true);
                    if (S.trophies.Count > trophiesBefore || S.phase == Phase.SeasonReview) Sfx.Play(Sound.Fanfare, 0.4f);
                    App.Refresh();
                },
                confirmSim ? Ui.Bad : Ui.ButtonColor, 46, 18, tip, Sound.Select);
            Ui.Size(b, 0, 46, 1);
        }

        public override bool OnBack()
        {
            if (!confirmSim) return false;
            confirmSim = false;
            App.Show(this);
            return true;
        }

        void BuildSeasonStrip(Transform parent)
        {
            var st = S.season;
            var strip = Ui.Box(parent, new Color(Ui.Bg.r, Ui.Bg.g, Ui.Bg.b, 0.85f), "SeasonStats");
            var rule = Ui.Box(strip.transform, new Color(Ui.Text.r, Ui.Text.g, Ui.Text.b, 0.22f), "Rule");
            rule.raycastTarget = false;
            Ui.Pin(rule.rectTransform, bottom: true, thickness: 1);
            var row = Ui.Row(strip, 0, 10);
            row.childForceExpandWidth = true;
            Ui.Size(strip, -1, 84);
            if (C.IsManager)
            {
                var row0 = S.table.FirstOrDefault(r => r.clubId == S.clubId);
                StatBox(strip.transform, "Played", $"{row0?.played ?? 0}");
                StatBox(strip.transform, "Won", $"{row0?.won ?? 0}");
                StatBox(strip.transform, "Drawn", $"{row0?.drawn ?? 0}");
                StatBox(strip.transform, "Lost", $"{row0?.lost ?? 0}");
                StatBox(strip.transform, "Board", $"{C.M.confidence}");
                StatBox(strip.transform, "Target", Career.Ordinal(C.M.target));
                StatBox(strip.transform, "Position", S.phase == Phase.Retired ? "-" : Career.Ordinal(C.LeaguePosition()));
                return;
            }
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
            Ui.Display(col, value, 40, Ui.Text, TextAlignmentOptions.Center, true, true);
            Ui.Display(col, name, 15, Ui.Muted, TextAlignmentOptions.Center);
        }

        void BuildTraining(Transform main)
        {
            var nm = C.NextMatch();
            Heading(main, "This week", nm == null
                ? "No fixture this week."
                : $"Next: {CompetitionTag(nm)}<b>{C.TeamName(nm.home)}</b> vs <b>{C.TeamName(nm.away)}</b>  ({(IsMine(nm.home) ? "home" : "away")})  ·  opposition level {Mathf.RoundToInt(C.TeamLevel(Opponent(nm)))}");

            if (S.lastMatch.valid) MatchCard(main, S.lastMatch);

            if (C.IsManager && C.M.unemployed)
            {
                Ui.Label(main, "You're out of work. The season plays on without you; offers come in the summer.", 21, Ui.Warn);
                Ui.Button(main, "Watch the rest of the season", () => { C.SimulateRestOfSeason(); App.Refresh(); }, Ui.ButtonPrimary, 64, 24);
                return;
            }
            Ui.Header(main, C.IsManager ? "Preparation" : "Training", C.IsManager ? "Choose this week's focus" : "Choose this week's session", Ui.Text, 20);
            var opts = C.TrainingOptions();
            // Rows of three that share the column's width (a fixed-size grid pushed the table off screen).
            var grid = Ui.Rect(main, "Options");
            Ui.Column(grid, 10);
            Transform rowT = null;
            for (int i = 0; i < opts.Count; i++)
            {
                if (i % 3 == 0)
                {
                    var r = Ui.Rect(grid, "Row");
                    Ui.Row(r, 10).childForceExpandWidth = true;
                    Ui.Size(r, -1, 74);
                    rowT = r;
                }
                var o = opts[i];
                string stats = o.stats.Length > 0 ? string.Join(", ", o.stats.Select(s => Ratings.Name(s, S.player.position))) : "";
                string tip = $"<b>{o.name}</b>\n{o.description}" + (stats.Length > 0 ? $"\nImproves: {stats}" : "") + (o.fitnessCost > 0 ? $"\nFitness cost: {o.fitnessCost}" : "");
                var colour = o.rest || o.rehab ? Ui.Panel3 : Ui.ButtonColor;
                var b = Ui.Button(rowT, $"<size=17><b><color={Ui.ColourTag(Ui.Accent)}>{i + 1}</color></b></size>   {o.name}" + (stats.Length > 0 && stats.Length < 40 ? $"\n<size=16><color={Ui.ColourTag(Ui.Muted)}>{stats}</color></size>" : ""),
                    () => DoTrain(o.id), colour, 74, 21, tip);
                Ui.Size(b, 0, 74, 1);
            }
            for (int k = opts.Count; rowT != null && k % 3 != 0; k++)   // pad a short last row so its buttons keep the same width
                Ui.Size(Ui.Rect(rowT, "Pad"), 0, 74, 1);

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
            Ui.Display(box.transform, e.title, 36, Ui.Text, TextAlignmentOptions.Left, true, true);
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
            var nm = C.NextMatch();
            if (InTournament)
            {
                // Tournament weeks: no training, just the next game (and the last one)
                Heading(main, S.tournament.name, $"{S.tournament.year}  ·  {S.tournament.stage}");
                if (S.lastMatch.valid && S.lastMatch.international && S.tournament.matchday > 1) MatchCard(main, S.lastMatch);
                if (nm != null) FixtureBlock(main, nm);
                NewsBlock(main);
                Ui.Button(main, nm == null ? "Continue  (Space)" : $"Play {nm.round} vs {C.TeamName(Opponent(nm))}  (Space)", DoMatch, Ui.ButtonPrimary, 74, 28);
                return;
            }
            TrainingSummary(main);
            if (nm != null && NationTeams.IsNation(nm.home)) FixtureBlock(main, nm);
            if (!string.IsNullOrEmpty(S.lastEventTitle))
            {
                var box = Ui.Panel(main, "EventResult", Ui.Panel2, 6, 16);
                Ui.Label(box.transform, S.lastEventTitle, 22, Ui.Accent, FontStyles.Bold);
                Ui.Label(box.transform, S.lastEventResult, 20);
            }

            Ui.Size(Ui.Rect(main, "Spacer"), -1, -1, 0, 1);
            string label = nm == null ? "Continue  (Space)"
                : nm.cup ? $"Play {nm.competition} {nm.round} vs {C.TeamName(Opponent(nm))}  (Space)"
                : NationTeams.IsNation(nm.home) ? $"Play {nm.competition} vs {C.TeamName(Opponent(nm))}  (Space)"
                : $"Play match vs {C.TeamName(Opponent(nm))}  (Space)";
            Ui.Button(main, label, DoMatch, Ui.ButtonPrimary, 74, 28);
        }

        bool InTournament => S.tournament != null && S.tournament.active;
        bool IsMine(string teamId) => teamId == S.clubId || (teamId != null && teamId == C.MyNationTeam);
        string Opponent(Career.UpcomingMatch nm) => IsMine(nm.home) ? nm.away : nm.home;

        /// <summary>The next game with both badges: flags for internationals.</summary>
        void FixtureBlock(Transform main, Career.UpcomingMatch nm)
        {
            var box = Ui.Panel(main, "Fixture", Ui.Panel2, 8, 16);
            FixtureTouches(box, nm);
            Ui.Label(box.transform, $"{nm.competition}  <color={Ui.ColourTag(Ui.Muted)}>{nm.round}</color>", 20, Ui.Accent, FontStyles.Bold);
            var row = Ui.Rect(box.transform, "Teams");
            Ui.Row(row, 16, 0, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            Ui.Size(row, -1, 70);
            Ui.TeamBadge(row, nm.home, 84);
            Ui.Size(Ui.Display(row, C.TeamName(nm.home), 34, Ui.Text, TextAlignmentOptions.Right, true, true), 300);
            Ui.Size(Ui.Display(row, "vs", 24, Ui.Muted, TextAlignmentOptions.Center), 50);
            Ui.Size(Ui.Display(row, C.TeamName(nm.away), 34, Ui.Text, TextAlignmentOptions.Left, true, true), 300);
            Ui.TeamBadge(row, nm.away, 84);
        }

        /// <summary>Samba Stars split the fixture box in the home side's colour; the Golden Age stamps it "Match day".</summary>
        void FixtureTouches(Image box, Career.UpcomingMatch nm)
        {
            string texture = Ui.Theme.texture;
            if (texture == "stripes")
            {
                var home = App.Db.Club(nm.home);
                if (home == null) return;
                var kit = Ui.Hex(home.primaryColour);
                kit.a = 0.4f;
                var half = Ui.Box(box.transform, kit, "HomeHalf");
                half.raycastTarget = false;
                half.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var r = half.rectTransform;
                r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(0.5f, 1); r.offsetMin = r.offsetMax = Vector2.zero;
            }
            else if (texture == "halftone")
            {
                var stamp = Ui.Box(box.transform, Ui.Accent, "Stamp");
                stamp.sprite = Art.Button("programme", true);
                stamp.type = Image.Type.Sliced;
                stamp.raycastTarget = false;
                stamp.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var r = stamp.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1);
                r.sizeDelta = new Vector2(150, 40);
                r.anchoredPosition = new Vector2(-14, -10);
                r.localEulerAngles = new Vector3(0, 0, 8);
                var t = Ui.Display(stamp.transform, "Match day", 22, Ui.Accent, TextAlignmentOptions.Center);
                t.fontStyle |= FontStyles.UpperCase;
                Ui.Fill(t.rectTransform, 4);
            }
        }

        static string CompetitionTag(Career.UpcomingMatch nm)
        {
            if (NationTeams.IsNation(nm.home)) return $"<color={Ui.ColourTag(Ui.Accent)}>{nm.competition}</color>  ";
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
            string comp = m.cup || m.international ? $"<color={Ui.ColourTag(Ui.Accent)}>{m.competition}{(string.IsNullOrEmpty(m.cupRound) ? "" : " · " + m.cupRound)}</color>  " : "";
            string pens = m.penalties ? (m.penaltiesWon ? "  (won on penalties)" : "  (lost on penalties)") : "";
            var scoreRow = Ui.Rect(box.transform, "Score");
            Ui.Row(scoreRow, 10, 0);
            Ui.Size(scoreRow, -1, 40);
            Ui.Size(Ui.Label(scoreRow, $"{comp}Last match:", 22), -1, -1, 0);
            Ui.TeamBadge(scoreRow, m.homeId, 34);
            Ui.Size(Ui.Label(scoreRow, $"<b>{C.TeamName(m.homeId)} {m.homeGoals}-{m.awayGoals} {C.TeamName(m.awayId)}</b>", 22), -1, -1, 0);
            Ui.TeamBadge(scoreRow, m.awayId, 34);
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

            if (C.IsManager) { var acts = Ui.Rect(main, "Actions"); Ui.Row(acts, 10).childForceExpandWidth = true; Ui.Size(acts, -1, 46); ManagerButtons(acts); }
            else AgentButton(main);
            if (C.IsManager && C.M.unemployed)
                Ui.Label(main, "You're out of work: take one of the jobs above.", 19, Ui.Warn);
            else if (!S.mustChooseOffer)
                Ui.Button(main, $"Stay at {C.ClubName(S.clubId)} and start next season  (Space)", () => DoStay(), Ui.ButtonColor, 62, 22, null, Sound.Confirm);
            else
                Ui.Label(main, "You need to choose one of the options above.", 19, Ui.Warn);
        }

        void BuildRetired(Transform main)
        {
            if (C.IsManager) { BuildManagerRetired(main); return; }
            var p = S.player;
            Heading(main, "Career over", $"{p.name} retired at {p.age}.");
            int apps = S.history.Sum(h => h.appearances), goals = S.history.Sum(h => h.goals), assists = S.history.Sum(h => h.assists);
            int peak = S.history.Count > 0 ? S.history.Max(h => h.overallEnd) : C.Overall;
            Ui.Label(main, $"{apps} appearances  ·  {goals} goals  ·  {assists} assists  ·  peak overall {peak}", 24, Ui.Accent, FontStyles.Bold);
            var intl = S.international ?? new InternationalState();
            Ui.Label(main, intl.caps > 0 ? $"{p.nation}: {intl.caps} caps  ·  {intl.goals} international goals" : $"Never capped by {p.nation}.", 21, Ui.Text);
            LegacyPanel(main);
            var senior = S.trophies.Where(t => t.kind != "youth").ToList();
            Ui.Label(main, senior.Count == 0 ? "No senior trophies." : "Trophies: " + string.Join(", ", senior.GroupBy(t => t.name).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key)), 20, Ui.Text);
            HistoryTable(main);
            Ui.Button(main, "Career records and legacy  (R)", () => App.Show(new RecordsScreen()), Ui.ButtonColor, 56, 22, null, Sound.Select);
            Ui.Button(main, "Trophy cabinet  (T)", App.ShowTrophies, Ui.ButtonColor, 56, 22, null, Sound.Select);
            Ui.Button(main, "Main menu", () => { App.SaveNow(); App.ShowMainMenu(); }, Ui.ButtonColor, 56, 22, null, Sound.Back);
        }

        /// <summary>The legacy verdict: rating, title and where the career sits among the real greats.</summary>
        void LegacyPanel(Transform main)
        {
            var st = C.LegacyStanding();
            var box = Ui.Panel(main, "Legacy", Ui.Panel2, 4, 16);
            var row = Ui.Rect(box.transform, "Row");
            Ui.Row(row, 16, 0, TextAnchor.MiddleLeft);
            Ui.Size(row, -1, 84);
            Ui.Size(Ui.Display(row, $"{st.rating}", 76, Ui.Accent, TextAlignmentOptions.Center, true, true), 120, 84);
            var col = Ui.Rect(row, "Words");
            Ui.Column(col, 2, 0, TextAnchor.MiddleLeft);
            Ui.Size(col, -1, -1, 1);
            Ui.Display(col, $"Legacy: {Legacy.Title(st.rating)}", 30, Ui.Text, TextAlignmentOptions.Left, true, true);
            string where = st.rank == 1 ? $"Above all {st.of} greats in the records."
                : st.above != null && st.below != null ? $"{Career.Ordinal(st.rank)} of {st.of} greats: between {st.above.name} and {st.below.name}."
                : $"{Career.Ordinal(st.rank)} of {st.of} greats, just behind {st.above?.name}.";
            Ui.Label(col, where + (st.mostLike != null ? $"  Most like {st.mostLike.name}." : ""), 19, Ui.Muted);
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
            Ui.Display(parent, title, 40, Ui.Text, TextAlignmentOptions.Left, true, true);
            if (!string.IsNullOrEmpty(sub)) Ui.Label(parent, sub, 20, Ui.Muted);
        }

        // ------------------------------------------------------------------ right column

        void BuildRight(Transform parent)
        {
            var panel = Ui.Panel(parent, "Table", null, 4, 18);
            Ui.Size(panel, 500, -1, 0, 1);
            if (InTournament) { BuildTournamentTable(panel.transform); return; }
            Ui.Header(panel.transform, S.competitionName, null, Ui.Text, 20);

            var header = Ui.Rect(panel.transform, "Header");
            TableRowLayout(header, "#", "Team", "P", "GD", "Pts", Ui.Muted, 17, false, null, true);

            var list = Ui.Scroll(panel.transform, 0);
            var table = C.SortedTable();
            for (int i = 0; i < table.Count; i++)
            {
                var r = table[i];
                bool me = r.clubId == S.clubId;
                var rowBox = Ui.Box(list, me ? Ui.Panel2 : Ui.Tint(i % 2 == 0 ? 0.025f : 0f), r.clubId);
                if (me)
                {
                    var edge = Ui.Box(rowBox.transform, Ui.Accent, "You");
                    edge.raycastTarget = false;
                    Ui.Pin(edge.rectTransform, left: true, thickness: 4);
                }
                TableRowLayout(rowBox.transform, $"{i + 1}", C.ClubName(r.clubId), $"{r.played}", $"{r.goalsFor - r.goalsAgainst:+0;-0;0}", $"{r.points}", me ? Ui.Accent : Ui.Text, 19, me, r.clubId, true);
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

            if (S.phase != Phase.Retired && !C.IsManager)
                Ui.Button(panel.transform, $"Career records  ·  legacy {C.LegacyRating}  (R)", () => App.Show(new RecordsScreen()), Ui.ButtonColor, 44, 18,
                    "Your totals, clubs, milestones, and a legacy rating that ranks your career against real greats.", Sound.Select);

            if (S.history.Count > 0 && S.phase != Phase.Retired)
            {
                Section(panel.transform, "Career");
                foreach (var h in S.history.AsEnumerable().Reverse().Take(4))
                    Ui.Label(panel.transform, $"{h.seasonYear}/{(h.seasonYear + 1) % 100:00}  {C.ClubName(h.clubId)}{(h.onLoan ? " (loan)" : "")}: {h.appearances} apps, {h.goals} g, {h.assists} a, {h.averageRating:0.00}", 16, Ui.Muted);
            }
        }

        /// <summary>Your group while the groups are on; then who's left.</summary>
        void BuildTournamentTable(Transform panel)
        {
            var tour = S.tournament;
            var group = tour.groups.FirstOrDefault(g => g.table.Any(r => r.clubId == tour.playerTeam));
            if (tour.matchday <= tour.groupMatchdays && group != null)
            {
                Ui.Header(panel, $"{tour.name}: {group.name}", null, Ui.Text, 20);
                TableRowLayout(Ui.Rect(panel, "Header"), "#", "Team", "P", "GD", "Pts", Ui.Muted, 17, false, null, true);
                var rows = C.GroupStandings(group);
                for (int i = 0; i < rows.Count; i++)
                {
                    var r = rows[i];
                    bool me = r.clubId == tour.playerTeam;
                    var rowBox = Ui.Box(panel, me ? Ui.Panel2 : Ui.Tint(i % 2 == 0 ? 0.025f : 0f), r.clubId);
                    TableRowLayout(rowBox.transform, $"{i + 1}", C.ClubName(r.clubId), $"{r.played}", $"{r.goalsFor - r.goalsAgainst:+0;-0;0}", $"{r.points}", me ? Ui.Accent : Ui.Text, 19, me, r.clubId, true);
                }
                Ui.Label(panel, "The top two go through, with the best third-placed teams in bigger tournaments.", 16, Ui.Muted);
                Ui.Size(Ui.Rect(panel, "Spacer"), -1, -1, 0, 1);
                return;
            }
            Ui.Header(panel, tour.name, $"Still in: {tour.knockout.Count} teams  ·  next: {tour.stage}", Ui.Text, 20);
            var list = Ui.Scroll(panel, 4);
            for (int i = 0; i + 1 < tour.knockout.Count; i += 2)
            {
                string h = tour.knockout[i], a = tour.knockout[i + 1];
                bool me = h == tour.playerTeam || a == tour.playerTeam;
                var row = Ui.Box(list, me ? Ui.Panel2 : Ui.Tint(0.025f), "Tie");
                Ui.Row(row, 8, 6, TextAnchor.MiddleLeft);
                Ui.TeamBadge(row.transform, h, 30);
                Ui.Size(Ui.Label(row.transform, $"{C.ClubName(h)}  <color={Ui.ColourTag(Ui.Muted)}>v</color>  {C.ClubName(a)}", 18, me ? Ui.Accent : Ui.Text), -1, -1, 1);
                Ui.TeamBadge(row.transform, a, 30);
            }
        }

        static void TableRowLayout(Transform row, string pos, string team, string p, string gd, string pts, Color colour, float size, bool bold, string teamId = null, bool crestColumn = false)
        {
            var g = Ui.Row(row.GetComponent<RectTransform>(), 6, 4);
            g.padding = new RectOffset(8, 8, 4, 4);
            var style = bold ? FontStyles.Bold : FontStyles.Normal;
            float num = size * 1.15f;   // scoreboard numbers in the condensed face
            Ui.Size(Ui.Display(row, pos, num, bold ? colour : Ui.Muted, TextAlignmentOptions.Center), 34);
            if (crestColumn)
            {
                if (teamId != null) Ui.TeamBadge(row, teamId, 24);
                else Ui.Size(Ui.Rect(row, "NoCrest"), 24, 24);
            }
            var name = Ui.Label(row, team, size, colour, style);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            Ui.Size(name, -1, -1, 1);
            Ui.Size(Ui.Display(row, p, num, colour, TextAlignmentOptions.Center), 40);
            Ui.Size(Ui.Display(row, gd, num, colour, TextAlignmentOptions.Center), 50);
            Ui.Size(Ui.Display(row, pts, num, colour, TextAlignmentOptions.Center, true, true), 50);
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
            resultCategory = C.PendingEvent()?.category;
            C.ResolveEvent(i);
            showEventResult = true;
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
            bool skip = Prefs.Current.skipTicker;
            if (!skip && m.valid && m.selection != Selection.NoFixture && m.ticks != null && m.ticks.Count > 0)
            {
                App.AutoSave();
                App.Show(new MatchTickerScreen(S.phase == Phase.SeasonReview, S.trophies.Count > trophiesBefore));
                return;
            }
            if (m.valid && m.selection != Selection.NoFixture)
            {
                int forGoals = m.playerIsHome ? m.homeGoals : m.awayGoals;
                int against = m.playerIsHome ? m.awayGoals : m.homeGoals;
                bool won = forGoals > against || (m.penalties && m.penaltiesWon);
                bool lost = forGoals < against || (m.penalties && !m.penaltiesWon);
                Sfx.Play(Sound.FullTime, 0f, 1f, skip);
                if (m.goals > 0) Sfx.Play(Sound.Goal, 0.75f, 1f, skip);
                else if (won) Sfx.Play(Sound.Goal, 0.75f, 0.5f, skip);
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
            if (showEventResult) { CloseEventCard(); return true; }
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
                    if (showEventResult || e == null || i >= e.choices.Count) return false;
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

    /// <summary>Keeps the radio's now-playing text current without rebuilding the hub.</summary>
    public class NowPlayingLabel : MonoBehaviour
    {
        public TextMeshProUGUI label;
        void Update()
        {
            var t = Radio.NowPlaying;
            if (label != null && label.text != t) label.text = t;
        }
    }
}

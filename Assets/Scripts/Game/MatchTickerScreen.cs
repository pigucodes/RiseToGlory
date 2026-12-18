using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RiseToGlory.Game
{
    /// <summary>Drives a screen's per-frame update. Lives on a child of the screen so it is destroyed with it.</summary>
    public class ScreenTicker : MonoBehaviour
    {
        public Action<float> onTick;
        void Update() => onTick?.Invoke(Time.unscaledDeltaTime);
    }

    /// <summary>
    /// Plays the player's match minute by minute from the report's tick list: scoreboard, live feed,
    /// live rating, other scores in the round, sounds. Space skips to full time, 1-3 set the speed.
    /// The match is already decided and saved when this screen opens; it only presents it.
    /// </summary>
    public class MatchTickerScreen : ScreenBase
    {
        static readonly float[] MinutesPerSecond = { 6f, 15f, 45f };   // ~15s, ~6s, ~2s for 90 minutes

        readonly bool seasonEnded;
        readonly bool trophyWon;

        Career C => App.Career;
        MatchReport M => C.S.lastMatch;

        float clock;
        float hold;
        int next;
        bool finished;
        bool skipping;
        int speed;
        int goals, assists;
        float punch;

        TextMeshProUGUI scoreLabel, minuteLabel, ratingLabel, statusLabel, involvementLabel;
        RectTransform progressFill, feed;
        Button mainButton;
        TextMeshProUGUI mainButtonLabel;
        readonly List<Button> speedButtons = new List<Button>();
        readonly List<OtherGame> others = new List<OtherGame>();

        class OtherGame
        {
            public string home, away;
            public List<KeyValuePair<int, bool>> goals = new List<KeyValuePair<int, bool>>(); // minute, home scored
            public int h, a, shown;
            public TextMeshProUGUI label;
            public float flash;
        }

        public MatchTickerScreen(bool seasonEnded, bool trophyWon)
        {
            this.seasonEnded = seasonEnded;
            this.trophyWon = trophyWon;
            speed = Mathf.Clamp(Prefs.Current.tickerSpeed, 0, MinutesPerSecond.Length - 1);
        }

        // ------------------------------------------------------------------ layout

        public override void Build(RectTransform root)
        {
            var m = M;
            var page = Ui.Fill(Ui.Rect(root, "Ticker"), 16);
            Ui.Column(page, 14);
            page.gameObject.AddComponent<ScreenTicker>().onTick = Tick;

            // Header: competition and speed controls
            var bar = Ui.Box(page, new Color(Ui.Bg.r, Ui.Bg.g, Ui.Bg.b, 0.85f), "TopBar");
            Ui.Row(bar, 14, 12).padding = new RectOffset(18, 12, 12, 12);
            Ui.Size(bar, -1, 74);
            var rule = Ui.Box(bar.transform, new Color(Ui.Text.r, Ui.Text.g, Ui.Text.b, 0.22f), "Rule");
            rule.raycastTarget = false;
            Ui.Pin(rule.rectTransform, bottom: true, thickness: 1);
            var live = Ui.Box(bar.transform, Ui.Bad, "Live");
            live.sprite = Art.CutBoth();
            live.type = Image.Type.Sliced;
            Ui.Size(live, 86, 34);
            Ui.Fill(Ui.Display(live.transform, "Live", 22, Ui.Text, TextAlignmentOptions.Center, true, true).rectTransform);
            string comp = m.cup || m.international ? $"{m.competition}  <color={Ui.ColourTag(Ui.Muted)}>{m.cupRound}</color>" : $"{m.competition}  <color={Ui.ColourTag(Ui.Muted)}>Matchday {m.leagueRound + 1}</color>";
            Ui.Size(Ui.Display(bar.transform, comp, 30, Ui.Text), -1, -1, 1);
            Ui.Size(Ui.Display(bar.transform, "Speed", 18, Ui.Muted, TextAlignmentOptions.Right), 70);
            string[] names = { "Normal", "Fast", "Very fast" };
            for (int i = 0; i < names.Length; i++)
            {
                int s = i;
                var b = Ui.Button(bar.transform, $"[{i + 1}] {names[i]}", () => SetSpeed(s), Ui.ButtonColor, 48, 18, null, Sound.Select);
                Ui.Size(b, 150);
                speedButtons.Add(b);
            }
            SetSpeed(speed, false);

            BuildScoreboard(page, m);

            // Body: feed on the left, player and other scores on the right
            var body = Ui.Rect(page, "Body");
            var row = Ui.Row(body, 14, 0, TextAnchor.UpperLeft);
            row.childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            var feedPanel = Ui.Panel(body, "Feed", null, 8, 18);
            Ui.Size(feedPanel, -1, -1, 1, 1);
            Ui.Header(feedPanel.transform, "Match feed", null, Ui.Text, 20);
            feed = Ui.Scroll(feedPanel.transform, 6);
            Ui.Size(feed.parent.parent, -1, -1, 1, 1);

            var right = Ui.Rect(body, "Right");
            Ui.Column(right, 14);
            Ui.Size(right, 520, -1, 0, 1);
            BuildPlayerPanel(right, m);
            BuildOthers(right, m);

            mainButton = Ui.Button(page, "Skip to full time  (Space)", OnMain, Ui.ButtonColor, 66, 24, null, Sound.Click);
            mainButtonLabel = mainButton.GetComponentInChildren<TextMeshProUGUI>();

            UpdateScore(0, 0);
            UpdateRating(0f);
        }

        void BuildScoreboard(Transform parent, MatchReport m)
        {
            // A stadium scoreboard: dark board, chalk frame (which flashes on goals), condensed numbers.
            // Floodlit's board is near-black glass; other themes use their own panel colour.
            var board = Ui.Box(parent, Ui.Theme == Themes.Floodlit ? new Color(0.02f, 0.035f, 0.028f, 0.96f)
                : new Color(Ui.PanelColor.r, Ui.PanelColor.g, Ui.PanelColor.b, 0.96f), "Scoreboard");
            var r = Ui.Row(board, 24, 16, TextAnchor.MiddleCenter);
            r.childForceExpandWidth = false;
            Ui.Size(board, -1, 220);
            boardFrame.Clear();
            foreach (var side in new[] { 0, 1, 2, 3 })
            {
                var f = Ui.Box(board.transform, FrameColour, "Frame");
                f.raycastTarget = false;
                Ui.Pin(f.rectTransform, top: side == 0, bottom: side == 1, left: side == 2, right: side == 3, thickness: 2);
                boardFrame.Add(f);
            }

            var home = App.Db.Club(m.homeId);
            var away = App.Db.Club(m.awayId);
            Ui.TeamBadge(board.transform, m.homeId, 130);
            TeamName(board.transform, home, C.TeamName(m.homeId), TextAlignmentOptions.Right);

            var mid = Ui.Rect(board.transform, "Centre");
            Ui.Column(mid, 4, 0, TextAnchor.MiddleCenter);
            Ui.Size(mid, 280, 190);
            scoreLabel = Ui.Display(mid, "0 - 0", 110, Ui.Text, TextAlignmentOptions.Center, true, true);
            scoreLabel.enableAutoSizing = false;
            scoreLabel.overflowMode = TextOverflowModes.Overflow;   // a fixed number must never be clipped away
            Ui.Size(scoreLabel, 280, 116);
            minuteLabel = Ui.Display(mid, "0'", 32, Ui.Accent, TextAlignmentOptions.Center, true, true);
            Ui.Size(minuteLabel, 280, 40);
            var track = Ui.Box(mid, Ui.Panel3, "Progress");
            Ui.Size(track, 260, 8);
            progressFill = Ui.Box(track.transform, Ui.Accent, "Fill").rectTransform;
            progressFill.anchorMin = Vector2.zero;
            progressFill.anchorMax = new Vector2(0, 1);
            progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;

            TeamName(board.transform, away, C.TeamName(m.awayId), TextAlignmentOptions.Left);
            Ui.TeamBadge(board.transform, m.awayId, 130);
        }

        static Color FrameColour => Ui.Tint(0.3f);
        readonly List<Image> boardFrame = new List<Image>();
        Color flashColour = Color.white;

        /// <summary>Team name on the scoreboard with the club's kit stripe under it. Long names shrink to fit.</summary>
        static void TeamName(Transform board, RiseToGlory.Core.ClubData club, string name, TextAlignmentOptions align)
        {
            var col = Ui.Rect(board, "Team");
            Ui.Column(col, 8, 0, align == TextAlignmentOptions.Right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            Ui.Size(col, 470, 120);
            Ui.Size(Ui.Display(col, name, 44, Ui.Text, align, true, true), 470, 56);
            var stripeRow = Ui.Rect(col, "StripeRow");
            Ui.Row(stripeRow, 0, 0, align == TextAlignmentOptions.Right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            Ui.Size(stripeRow, 470, 6);
            Ui.Size(Ui.KitStripe(stripeRow, club, 6), 120, 6);
        }

        void BuildPlayerPanel(Transform parent, MatchReport m)
        {
            var panel = Ui.Panel(parent, "You", null, 6, 18);
            var p = C.S.player;
            if (C.IsManager)
            {
                Ui.Header(panel.transform, p.name, "Manager", Ui.Accent, 20);
                statusLabel = Ui.Label(panel.transform, $"{C.M.formation}  ·  {C.M.mentality}", 19, Ui.Muted);
                var xi = C.StartingEleven(m.international ? C.MyNationTeam : C.S.clubId);
                Ui.Label(panel.transform, string.Join(", ", xi.Where(kv => kv.Value != null).Select(kv => kv.Value.Surname)), 16, Ui.Text);
                ratingLabel = Ui.Label(panel.transform, "", 1);
                involvementLabel = Ui.Label(panel.transform, "", 1);
                return;
            }
            Ui.Header(panel.transform, p.name, Ratings.PositionName(p.position), Ui.Accent, 20);
            statusLabel = Ui.Label(panel.transform, StatusText(0), 19, Ui.Muted);
            var line = Ui.Rect(panel.transform, "RatingRow");
            Ui.Row(line, 12, 0);
            Ui.Size(line, -1, 80);
            Ui.Size(Ui.Display(line, "Rating", 20, Ui.Muted), 90);
            ratingLabel = Ui.Display(line, "-", 72, Ui.Text, TextAlignmentOptions.Left, true, true);
            ratingLabel.enableAutoSizing = false;
            ratingLabel.overflowMode = TextOverflowModes.Overflow;
            Ui.Size(ratingLabel, 160, 80);
            involvementLabel = Ui.Label(line, "", 22, Ui.Accent, FontStyles.Bold);
            Ui.Size(involvementLabel, -1, 80, 1);
        }

        void BuildOthers(Transform parent, MatchReport m)
        {
            var panel = Ui.Panel(parent, "Elsewhere", null, 6, 18);
            Ui.Size(panel, -1, -1, 1, 1);
            Ui.Header(panel.transform, "Elsewhere", null, Ui.Text, 20);

            if (m.leagueRound < 0)
            {
                Ui.Label(panel.transform, m.international
                    ? "The rest of the international games are played too. Results on the hub."
                    : "The other ties are played tonight too. Results in the news.", 18, Ui.Muted);
                return;
            }
            var list = Ui.Scroll(panel.transform, 4);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            foreach (var f in C.S.fixtures.Where(f => f.round == m.leagueRound && f.played && !(f.home == m.homeId && f.away == m.awayId)))
            {
                var g = new OtherGame { home = f.home, away = f.away };
                // Cosmetic goal times for the final score, stable for this fixture
                var r = new System.Random(f.home.GetHashCode() * 31 + f.away.GetHashCode() + f.round * 977);
                for (int i = 0; i < f.homeGoals; i++) g.goals.Add(new KeyValuePair<int, bool>(1 + r.Next(90), true));
                for (int i = 0; i < f.awayGoals; i++) g.goals.Add(new KeyValuePair<int, bool>(1 + r.Next(90), false));
                g.goals.Sort((x, y) => x.Key.CompareTo(y.Key));
                var rowBox = Ui.Rect(list, "Game");
                Ui.Row(rowBox, 8, 0);
                Ui.Size(rowBox, -1, 30);
                Ui.Crest(rowBox, App.Db.Club(f.home), 24);
                g.label = Ui.Label(rowBox, "", 18, Ui.Text);
                Ui.Size(g.label, -1, 30, 1);
                Ui.Crest(rowBox, App.Db.Club(f.away), 24);
                others.Add(g);
                RenderOther(g);
            }
        }

        // ------------------------------------------------------------------ playback

        void Tick(float dt)
        {
            if (finished)
            {
                Punch(dt);
                FadeOthers(dt);
                return;
            }

            if (hold > 0) hold -= dt;
            else clock = Mathf.Min(90f, clock + dt * MinutesPerSecond[speed]);

            var ticks = M.ticks;
            while (hold <= 0 && next < ticks.Count && ticks[next].minute <= clock)
            {
                var t = ticks[next++];
                Reveal(t, true);
                if (IsBig(t)) { hold = 1.1f / (1 + speed); clock = t.minute; }
                else if (t.kind == TickKind.HalfTime) hold = 0.6f / (1 + speed);
            }

            AdvanceOthers(Mathf.FloorToInt(clock), true);
            minuteLabel.text = $"{Mathf.FloorToInt(clock)}'";
            progressFill.anchorMax = new Vector2(clock / 90f, 1);
            Punch(dt);
            FadeOthers(dt);

            if (next >= ticks.Count && clock >= 90f && hold <= 0) Finish(false);
        }

        static bool IsBig(TickEvent t) => t.kind == TickKind.Goal || t.kind == TickKind.Penalties || t.kind == TickKind.Injury || (t.mine && t.kind == TickKind.Save);

        void Reveal(TickEvent t, bool withSound)
        {
            Color colour = t.kind == TickKind.Goal ? (t.forUs ? Ui.Good : Ui.Bad)
                : t.mine ? (t.good ? Ui.Accent : Ui.Warn)
                : t.kind == TickKind.HalfTime || t.kind == TickKind.FullTime || t.kind == TickKind.KickOff ? Ui.Text
                : Ui.Muted;
            bool bold = t.kind == TickKind.Goal || t.kind == TickKind.FullTime || t.kind == TickKind.Penalties || t.mine;
            string minute = t.kind == TickKind.Penalties ? "PENS" : $"{t.minute}'";
            string pad = new string(' ', Mathf.Max(1, 6 - minute.Length));   // fixed-width minute column
            minute = $"<color={Ui.ColourTag(t.kind == TickKind.Goal ? colour : Ui.Muted)}>{minute}</color>";
            string score = t.kind == TickKind.Goal ? $"  <color={Ui.ColourTag(Ui.Muted)}>({t.home}-{t.away})</color>" : "";
            var label = Ui.Label(feed, $"<mspace=0.6em>{minute}{pad}</mspace>{(bold ? "<b>" : "")}{t.text}{(bold ? "</b>" : "")}{score}", t.kind == TickKind.Goal ? 22 : 19, colour);
            label.transform.SetAsFirstSibling();

            if (t.kind == TickKind.Goal) { punch = 1f; flashColour = t.forUs ? Ui.Good : Ui.Bad; App.Jitter(0.15f); }
            if (t.mine && t.kind == TickKind.Goal && t.forUs)
            {
                if (t.text.Contains("YOU SCORE")) goals++; else assists++;
            }
            UpdateScore(t.home, t.away);
            if (t.rating > 0) UpdateRating(t.rating);
            if (!C.IsManager) statusLabel.text = StatusText(t.minute);
            if (withSound) PlaySound(t);
        }

        void PlaySound(TickEvent t)
        {
            switch (t.kind)
            {
                case TickKind.KickOff:
                case TickKind.HalfTime: Sfx.Play(Sound.Whistle); break;
                case TickKind.FullTime: Sfx.Play(Sound.FullTime); break;
                case TickKind.Goal:
                    if (t.forUs)
                    {
                        Sfx.Play(Sound.Goal, 0f, t.mine ? 1f : 0.75f);
                        if (t.mine) Sfx.Play(Sound.StatUp, 0.35f);
                    }
                    else Sfx.Play(Sound.Bad, 0f, 0.6f);
                    break;
                case TickKind.Chance: Sfx.Play(Sound.Chance, 0f, t.forUs ? 0.9f : 0.6f); break;
                case TickKind.Save: Sfx.Play(Sound.Chance); Sfx.Play(Sound.Select, 0.2f, 0.7f); break;
                case TickKind.Action: if (t.good) Sfx.Play(Sound.Select, 0f, 0.6f); else Sfx.Play(Sound.Back, 0f, 0.4f); break;
                case TickKind.SubOn: Sfx.Play(Sound.Confirm, 0f, 0.7f); break;
                case TickKind.SubOff: Sfx.Play(Sound.Back, 0f, 0.6f); break;
                case TickKind.Injury: Sfx.Play(Sound.Bad); break;
                case TickKind.Penalties:
                    if (t.forUs) { Sfx.Play(Sound.Goal); Sfx.Play(Sound.Fanfare, 0.5f, 0.7f); }
                    else Sfx.Play(Sound.Bad);
                    break;
            }
        }

        void UpdateScore(int h, int a) => scoreLabel.text = $"<mspace=0.55em>{h}</mspace><color={Ui.ColourTag(Ui.Muted)}>-</color><mspace=0.55em>{a}</mspace>";

        void UpdateRating(float r)
        {
            ratingLabel.text = r > 0 ? r.ToString("0.0") : "-";
            ratingLabel.color = r <= 0 ? Ui.Muted : r >= 7.5f ? Ui.Good : r >= 6.5f ? Ui.Text : r >= 6.0f ? Ui.Warn : Ui.Bad;
            var bits = new List<string>();
            if (goals > 0) bits.Add(goals == 1 ? "1 goal" : $"{goals} goals");
            if (assists > 0) bits.Add(assists == 1 ? "1 assist" : $"{assists} assists");
            involvementLabel.text = string.Join("  ·  ", bits);
        }

        string StatusText(int minute)
        {
            var m = M;
            switch (m.selection)
            {
                case Selection.Injured: return "Injured. Watching from the stands.";
                case Selection.NotSelected: return "Not in the squad today.";
                case Selection.Substitute:
                    if (m.minutes == 0) return minute >= 90 ? "Unused substitute." : "On the bench.";
                    if (minute < m.onMinute) return "On the bench.";
                    return $"On the pitch since {m.onMinute}'";
                default:
                    if (m.offMinute < 90 && minute >= m.offMinute) return $"Substituted on {m.offMinute}'";
                    return "Starting XI";
            }
        }

        void AdvanceOthers(int minute, bool flash)
        {
            foreach (var g in others)
            {
                bool changed = false;
                while (g.shown < g.goals.Count && g.goals[g.shown].Key <= minute)
                {
                    if (g.goals[g.shown].Value) g.h++; else g.a++;
                    g.shown++;
                    changed = true;
                }
                if (changed)
                {
                    if (flash) g.flash = 2.5f;
                    RenderOther(g);
                }
            }
        }

        void RenderOther(OtherGame g)
        {
            g.label.text = $"{C.ClubName(g.home)}  <b>{g.h} - {g.a}</b>  {C.ClubName(g.away)}";
            g.label.color = g.flash > 0 ? Ui.Accent : Ui.Text;
        }

        void FadeOthers(float dt)
        {
            foreach (var g in others)
            {
                if (g.flash <= 0) continue;
                g.flash -= dt;
                if (g.flash <= 0) RenderOther(g);
            }
        }

        void Punch(float dt)
        {
            if (punch <= 0) { scoreLabel.transform.localScale = Vector3.one; SetFrame(FrameColour); return; }
            punch = Mathf.Max(0, punch - dt * 2.5f);
            float s = 1f + 0.25f * Mathf.Sin(punch * Mathf.PI);
            scoreLabel.transform.localScale = new Vector3(s, s, 1);
            SetFrame(Color.Lerp(FrameColour, flashColour, Mathf.Clamp01(punch * 1.5f)));
        }

        void SetFrame(Color c)
        {
            foreach (var f in boardFrame) if (f != null) f.color = c;
        }

        // ------------------------------------------------------------------ end of match

        void Finish(bool skipped)
        {
            if (finished) return;
            finished = true;
            var ticks = M.ticks;
            // Reveal whatever is left without a burst of sounds; only the final whistle and big news
            while (next < ticks.Count) Reveal(ticks[next++], false);
            clock = 90f;
            AdvanceOthers(90, false);
            minuteLabel.text = M.penalties ? "PENS" : "FT";
            progressFill.anchorMax = Vector2.one;

            if (skipped)
            {
                Sfx.Play(Sound.FullTime, 0f, 1f, true);
                if (goals > 0) Sfx.Play(Sound.Goal, 0.5f, 1f, true);
            }
            if (M.manOfTheMatch) Sfx.Play(Sound.StatUp, skipped ? 1.0f : 0.4f);

            // Summary under the feed
            var summary = Ui.Label(feed, $"<b>{M.summary}</b>{(M.manOfTheMatch ? $"  <color={Ui.ColourTag(Ui.Accent)}>Player of the match!</color>" : "")}", 22, Ui.Text);
            summary.transform.SetAsFirstSibling();

            mainButtonLabel.text = seasonEnded ? "Continue to the season review  (Space)" : "Continue  (Space)";
            Ui.SetPrimary(mainButton, true);
        }

        void OnMain()
        {
            if (!finished) { Finish(true); return; }
            if (trophyWon) Sfx.Play(Sound.Fanfare, 0.2f);
            else if (seasonEnded) Sfx.Play(Sound.Fanfare, 0.2f);
            if (C.S.player.injuryWeeks > 0 && M.ticks.Any(t => t.kind == TickKind.Injury)) Sfx.Play(Sound.Bad, 0.1f, 0.5f);
            App.Refresh();
        }

        void SetSpeed(int s, bool save = true)
        {
            speed = Mathf.Clamp(s, 0, MinutesPerSecond.Length - 1);
            if (save) { Prefs.Current.tickerSpeed = speed; Prefs.Save(); }
            for (int i = 0; i < speedButtons.Count; i++)
                Ui.SetPrimary(speedButtons[i], i == speed);
        }

        public override bool OnContinue()
        {
            OnMain();
            return true;
        }

        public override bool OnBack()
        {
            if (finished) return false;
            Finish(true);
            return true;
        }

        public override bool OnNumber(int n)
        {
            if (n < 1 || n > MinutesPerSecond.Length) return false;
            SetSpeed(n - 1);
            return true;
        }
    }
}

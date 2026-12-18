using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>The squad: your teammates by position with you among them, your rival for the shirt, and any other
    /// club's real players to look through. Esc goes back.</summary>
    public class SquadScreen : ScreenBase
    {
        Career C => App.Career;
        CareerState S => C.S;
        string clubId;
        int leagueIndex = -1;

        public SquadScreen(string clubId = null) { this.clubId = clubId; }

        public override void Build(RectTransform root)
        {
            clubId ??= S.clubId;
            var club = App.Db.Club(clubId);
            var leagues = App.Db.Leagues;
            if (leagueIndex < 0)
                leagueIndex = Mathf.Max(0, leagues.FindIndex(l => l.league.id == C.LeagueIdOf(clubId)));

            var page = Ui.Fill(Ui.Rect(root, "Squad"), 0);
            var col = Ui.Column(page, 16, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(90, 90, 50, 40);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            if (club != null) Ui.Crest(header, club, 72);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 2);
            Ui.Size(titles, -1, -1, 1);
            bool mine = clubId == S.clubId;
            Ui.Display(titles, mine ? "Your squad" : club?.name ?? clubId, 64, Ui.Text, TextAlignmentOptions.Left, true, true);
            var squad = C.Teammates(clubId);
            float xi = C.People == null ? 0 : C.People.BestEleven(clubId);
            Ui.Label(titles, squad.Count == 0 ? "No squad data for this club."
                : $"<color={Ui.ColourTag(Ui.Muted)}>{squad.Count} players  ·  best eleven rated</color> <b>{xi:0}</b>  <color={Ui.ColourTag(Ui.Muted)}>·  {C.LeagueNameOf(clubId)}</color>", 21);
            if (!mine) Ui.Size(Ui.Button(header, "My squad", () => { clubId = S.clubId; leagueIndex = -1; App.Show(this); }, Ui.ButtonColor, 50, 20, null, Sound.Select), 180);
            Ui.Size(Ui.Button(header, "Back  (Esc)", () => App.Refresh(), Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var body = Ui.Rect(page, "Body");
            Ui.Row(body, 16, 0, TextAnchor.UpperLeft).childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            // Left: the squad, keepers to strikers, with you slotted in by rating
            var left = Ui.Panel(body, "Players", null, 6, 20);
            Ui.Size(left, -1, -1, 1, 1);
            var list = Ui.Scroll(left.transform, 4);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            var rival = mine ? C.Rival : null;
            foreach (var line in Lines)
            {
                var group = squad.Where(p => line.Value.Contains(p.Position)).OrderByDescending(p => p.ovr).ToList();
                bool meHere = mine && line.Value.Contains(S.player.position);
                if (group.Count == 0 && !meHere) continue;
                Ui.Header(list, line.Key, null, Ui.Text, 17);
                bool placed = false;
                foreach (var p in group)
                {
                    if (meHere && !placed && C.Overall >= p.ovr) { MeRow(list); placed = true; }
                    PlayerRow(list, p, p == rival);
                }
                if (meHere && !placed) MeRow(list);
            }

            // Right: your rival, the summer's moves, and other clubs to look at
            var right = Ui.Rect(body, "Right");
            Ui.Column(right, 16);
            Ui.Size(right, 620, -1, 0, 1);

            if (rival != null)
            {
                var box = Ui.Panel(right, "Rival", Ui.Panel2, 6, 22);
                var edge = Ui.Box(box.transform, C.Overall >= rival.ovr ? Ui.Good : Ui.Warn, "Edge");
                edge.raycastTarget = false;
                Ui.Pin(edge.rectTransform, left: true, thickness: 5);
                Ui.Display(box.transform, "Your rival for the shirt", 18, Ui.Muted);
                Ui.Display(box.transform, $"{rival.name}  <color={Ui.ColourTag(Ui.Accent)}>{rival.ovr}</color>", 34, Ui.Text, TextAlignmentOptions.Left, true, true);
                int gap = C.Overall - rival.ovr;
                Ui.Label(box.transform,
                    $"{Ratings.PositionName(rival.Position)}  ·  age {rival.AgeIn(S.seasonYear)}  ·  {rival.nation}\n" +
                    (gap >= 3 ? "You're ahead of him. Keep your form up and the shirt is yours."
                     : gap >= 0 ? "Neck and neck. Form and fitness decide who starts."
                     : gap >= -4 ? $"He's {-gap} ahead of you. Good form can still win you starts."
                     : $"He's {-gap} ahead. You'll mostly come off the bench until you close the gap, or move on."), 20);
            }

            var news = C.People?.transferNews;
            if (news != null && news.Count > 0)
            {
                var box = Ui.Panel(right, "Moves", null, 4, 20);
                Ui.Header(box.transform, "This summer's moves", null, Ui.Text, 18);
                foreach (var n in news.Take(6)) Ui.Label(box.transform, n, 18, Ui.Muted);
            }

            var browse = Ui.Panel(right, "Browse", null, 8, 20);
            Ui.Size(browse, -1, -1, 1, 1);
            Ui.Header(browse.transform, "Other squads", "Look at any club's players.", Ui.Text, 18);
            int half = (leagues.Count + 1) / 2;
            var names = leagues.Select(l => l.league.name).ToArray();
            Ui.Choice(browse.transform, names.Take(half).ToArray(), leagueIndex < half ? leagueIndex : -1, i => { leagueIndex = i; App.Show(this); }, 38, 14);
            if (leagues.Count > half)
                Ui.Choice(browse.transform, names.Skip(half).ToArray(), leagueIndex >= half ? leagueIndex - half : -1, i => { leagueIndex = half + i; App.Show(this); }, 38, 14);
            var clubs = Ui.Scroll(browse.transform, 4);
            Ui.Size(clubs.parent.parent, -1, -1, 1, 1);
            var leagueId = leagues[Mathf.Clamp(leagueIndex, 0, leagues.Count - 1)].league.id;
            foreach (var c in C.ClubsInLeague(leagueId).OrderByDescending(c => c.strength))
            {
                var id = c.id;
                var row = Ui.Button(clubs, "", () => { clubId = id; App.Show(this); }, id == clubId ? Ui.Panel3 : Ui.Panel2, 40, 16, null, Sound.Select);
                Ui.Row(row.transform, 10, 4);
                Ui.Crest(row.transform, c, 30);
                Ui.Size(Ui.Label(row.transform, c.name, 17), -1, -1, 1);
            }
        }

        static readonly List<KeyValuePair<string, Position[]>> Lines = new List<KeyValuePair<string, Position[]>>
        {
            new KeyValuePair<string, Position[]>("Goalkeepers", new[] { Position.GK }),
            new KeyValuePair<string, Position[]>("Defenders", new[] { Position.CB, Position.LB, Position.RB }),
            new KeyValuePair<string, Position[]>("Midfielders", new[] { Position.CDM, Position.CM, Position.CAM }),
            new KeyValuePair<string, Position[]>("Forwards", new[] { Position.LW, Position.RW, Position.ST }),
        };

        void PlayerRow(Transform list, SquadPlayer p, bool rival)
        {
            var row = Ui.Box(list, rival ? Ui.Panel3 : Ui.Panel2, "Player");
            Ui.Row(row, 12, 6);
            Ui.Size(Ui.Label(row.transform, p.number > 0 ? $"{p.number}" : "", 17, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Right), 34);
            Ui.Size(Ui.Label(row.transform, p.pos, 17, Ui.Muted, FontStyles.Bold), 52);
            Ui.Flag(row.transform, Ui.FlagSprite(App.Db.FlagCode(p.nation)), 18);
            Ui.Size(Ui.Label(row.transform, rival ? $"<b>{p.name}</b>  <color={Ui.ColourTag(Ui.Warn)}>rival</color>" : p.name, 19), -1, -1, 1);
            Ui.Size(Ui.Label(row.transform, $"{p.AgeIn(S.seasonYear)}", 17, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Right), 40);
            Ui.Size(Ui.Label(row.transform, $"{p.ovr}", 20, Ui.StatColour(p.ovr), FontStyles.Bold, TextAlignmentOptions.Right), 44);
            row.gameObject.AddComponent<Tooltip>().text = $"{p.name}, {p.nation}. {Ratings.PositionName(p.Position)}, age {p.AgeIn(S.seasonYear)}. " +
                $"Rated {p.ovr}" + (p.pot > p.ovr ? $", could reach {p.pot}" : "") + $". Worth about {Career.FormatMoney(p.value * 1000L)}." +
                (p.goals > 0 ? $" {p.goals} goals this season." : "");
        }

        void MeRow(Transform list)
        {
            var row = Ui.Box(list, new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.22f), "You");
            Ui.Row(row, 12, 6);
            Ui.Size(Ui.Label(row.transform, "", 17), 34);
            Ui.Size(Ui.Label(row.transform, S.player.position.ToString(), 17, Ui.Accent, FontStyles.Bold), 52);
            Ui.Flag(row.transform, Ui.FlagSprite(App.Db.FlagCode(S.player.nation)), 18);
            Ui.Size(Ui.Label(row.transform, $"<b>{S.player.name}</b>  <color={Ui.ColourTag(Ui.Accent)}>you</color>", 19), -1, -1, 1);
            Ui.Size(Ui.Label(row.transform, $"{S.player.age}", 17, Ui.Muted, FontStyles.Normal, TextAlignmentOptions.Right), 40);
            Ui.Size(Ui.Label(row.transform, $"{C.Overall}", 20, Ui.Accent, FontStyles.Bold, TextAlignmentOptions.Right), 44);
        }

        public override bool OnBack() { App.Refresh(); return true; }
    }
}

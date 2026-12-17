using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Talk to your agent: see what you're worth and ask any club whether they'd sign you. Esc goes back.</summary>
    public class AgentScreen : ScreenBase
    {
        Career C => App.Career;
        CareerState S => C.S;
        int leagueIndex = -1;
        string reply;
        bool replyGood;

        public override void Build(RectTransform root)
        {
            var leagues = App.Db.Leagues;
            if (leagueIndex < 0)
            {
                var mine = C.LeagueIdOf(S.clubId);
                leagueIndex = Mathf.Max(0, leagues.FindIndex(l => l.league.id == mine));
            }

            var page = Ui.Fill(Ui.Rect(root, "Agent"), 0);
            var col = Ui.Column(page, 16, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(90, 90, 50, 40);

            // Header: what you're worth
            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 2);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Your agent", 64, Ui.Text, TextAlignmentOptions.Left, true, true);
            string fee = S.status == CareerStatus.Academy ? "a youth compensation fee"
                : C.TransferFee == 0 ? "nothing: your contract ends this summer, so you'd leave on a free"
                : $"about {Career.FormatMoney(C.TransferFee)}";
            Ui.Label(titles,
                $"Transfer value <b><color={Ui.ColourTag(Ui.Accent)}>{Career.FormatMoney(C.MarketValue)}</color></b>   " +
                $"<color={Ui.ColourTag(Ui.Muted)}>A club would pay {fee}.  ·  {C.AgentApproachesLeft} of {Career.AgentApproachesPerSeason} approaches left this season.</color>", 21);
            Ui.Size(Ui.Button(header, "Back  (Esc)", () => App.Refresh(), Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var body = Ui.Rect(page, "Body");
            Ui.Row(body, 16, 0, TextAnchor.UpperLeft).childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            // Left: any club in any league
            var left = Ui.Panel(body, "Clubs", null, 10, 20);
            Ui.Size(left, -1, -1, 1, 1);
            Ui.Header(left.transform, "Ask a club", "Your agent asks whether they'd sign you. Each approach uses one of this season's calls.", Ui.Text, 20);
            int half = (leagues.Count + 1) / 2;
            var names = leagues.Select(l => l.league.name).ToArray();
            Ui.Choice(left.transform, names.Take(half).ToArray(), leagueIndex < half ? leagueIndex : -1, i => { leagueIndex = i; App.Show(this); }, 42, 16);
            if (leagues.Count > half)
                Ui.Choice(left.transform, names.Skip(half).ToArray(), leagueIndex >= half ? leagueIndex - half : -1, i => { leagueIndex = half + i; App.Show(this); }, 42, 16);

            var list = Ui.Scroll(left.transform, 6);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            var leagueId = leagues[Mathf.Clamp(leagueIndex, 0, leagues.Count - 1)].league.id;
            foreach (var club in C.ClubsInLeague(leagueId).OrderByDescending(c => c.strength))
                ClubRow(list, club, $"Rated {club.strength}  ·  reputation {club.reputation}");

            // Right: the agent's answer and who would sign you now
            var right = Ui.Rect(body, "Right");
            Ui.Column(right, 16);
            Ui.Size(right, 620, -1, 0, 1);

            var says = Ui.Panel(right, "Says", Ui.Panel2, 8, 22);
            var edge = Ui.Box(says.transform, reply == null ? Ui.Hex(Palette.Track) : replyGood ? Ui.Good : Ui.Bad, "Edge");
            edge.raycastTarget = false;
            Ui.Pin(edge.rectTransform, left: true, thickness: 5);
            Ui.Display(says.transform, "Your agent says", 18, Ui.Muted);
            Ui.Label(says.transform, reply ?? Intro(), 21);

            var keen = Ui.Panel(right, "Keen", null, 8, 20);
            Ui.Size(keen, -1, -1, 1, 1);
            Ui.Header(keen.transform, "Would sign you now", "Clubs that rate you, know you and can afford you.", Ui.Text, 20);
            var keenList = Ui.Scroll(keen.transform, 6);
            Ui.Size(keenList.parent.parent, -1, -1, 1, 1);
            var interested = C.InterestedClubs(10);
            if (interested.Count == 0)
                Ui.Label(keenList, "No one yet. Play well and build your reputation.", 19, Ui.Muted);
            foreach (var club in interested)
                ClubRow(keenList, club, C.LeagueNameOf(club.id));
        }

        string Intro()
        {
            bool summer = S.phase == Phase.SeasonReview;
            return summer
                ? "The window is open. Name a club and if they want you, their offer goes straight into your options."
                : "The window is shut until the summer. Name a club and if they want you, I'll agree terms now and their offer will be waiting at the end of the season.";
        }

        void ClubRow(Transform list, ClubData club, string sub)
        {
            var row = Ui.Box(list, Ui.Panel2, "Club");
            Ui.Row(row, 12, 8);
            Ui.Crest(row.transform, club, 40);
            Ui.Size(Ui.Label(row.transform, $"<b>{club.name}</b>\n<size=16><color={Ui.ColourTag(Ui.Muted)}>{sub}</color></size>", 19), -1, -1, 1);
            bool own = club.id == S.clubId;
            bool asked = S.agentAsked != null && S.agentAsked.Contains(club.id);
            bool target = S.agentTargetId == club.id;
            string label = own ? "Your club" : target ? "Deal agreed" : asked ? "Asked" : "Ask";
            var b = Ui.Button(row.transform, label, () => Ask(club.id),
                own || asked ? Ui.Panel3 : Ui.ButtonColor, 44, 18, null, Sound.Select);
            b.interactable = !own && !asked;
            Ui.Size(b, 150, 44);
        }

        void Ask(string clubId)
        {
            var a = C.AskAgent(clubId);
            reply = a.message;
            replyGood = a.interested;
            if (a.interested) Sfx.Play(Sound.Confirm);
            App.AutoSave();
            App.Show(this);
        }

        public override bool OnBack() { App.Refresh(); return true; }
    }
}

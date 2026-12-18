using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Manager mode: buy real players from the game's clubs, clubs abroad and the free agents; sell, release,
    /// and answer bids for your own. Esc goes back.</summary>
    public class TransferScreen : ScreenBase
    {
        Career C => App.Career;
        CareerState S => C.S;
        ManagerState M => C.M;

        static readonly string[] Scopes = { "leagues", "abroad", "free" };
        static readonly string[] ScopeNames = { "Our leagues", "Clubs abroad", "Free agents" };
        static readonly string[] PosNames = { "All", "GK", "CB", "LB", "RB", "CDM", "CM", "CAM", "LW", "RW", "ST" };
        int scope, pos, page;
        bool onlyWilling = true;
        string reply;
        bool replyGood;

        public override void Build(RectTransform root)
        {
            var pageRt = Ui.Fill(Ui.Rect(root, "Transfers"), 0);
            var col = Ui.Column(pageRt, 14, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(80, 80, 40, 30);

            var header = Ui.Rect(pageRt, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 2);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Transfers", 60, Ui.Text, TextAlignmentOptions.Left, true, true);
            int bill = C.WageBill(S.clubId);
            Ui.Label(titles, $"Budget <b><color={Ui.ColourTag(Ui.Accent)}>{Career.FormatMoney(M.budget)}</color></b>   " +
                $"Wages <b>£{bill:N0}</b> <color={Ui.ColourTag(Ui.Muted)}>of £{M.wageBudget:N0} a week  ·  squad {C.Teammates().Count}  ·  " +
                (C.TransferWindowOpen ? C.WindowName + " open" : "window shut") + "</color>", 21);
            Ui.Size(Ui.Button(header, "Back  (Esc)", () => App.Refresh(), Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            if (reply != null)
            {
                var says = Ui.Panel(pageRt, "Reply", Ui.Panel2, 4, 14);
                var edge = Ui.Box(says.transform, replyGood ? Ui.Good : Ui.Bad, "Edge");
                edge.raycastTarget = false;
                Ui.Pin(edge.rectTransform, left: true, thickness: 5);
                Ui.Label(says.transform, reply, 20);
            }

            var body = Ui.Rect(pageRt, "Body");
            Ui.Row(body, 16, 0, TextAnchor.UpperLeft).childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);

            // Left: the market
            var left = Ui.Panel(body, "Market", null, 8, 18);
            Ui.Size(left, -1, -1, 1, 1);
            Ui.Choice(left.transform, ScopeNames, scope, i => { scope = i; page = 0; App.Show(this); }, 40, 17);
            Ui.Choice(left.transform, PosNames, pos, i => { pos = i; page = 0; App.Show(this); }, 36, 14);
            var opts = Ui.Rect(left.transform, "Opts");
            Ui.Row(opts, 10);
            Ui.Size(Ui.Label(opts, "Only players who'd join and you can afford", 18, Ui.Muted), -1, -1, 1);
            Ui.Switch(opts, onlyWilling, on => { onlyWilling = on; page = 0; App.Show(this); }, 36);

            Position? filter = pos == 0 ? (Position?)null : (Position)System.Enum.Parse(typeof(Position), PosNames[pos]);
            var all = C.TransferTargets(Scopes[scope], filter, 40, onlyWilling ? M.budget : long.MaxValue, 6000);
            if (onlyWilling) all = all.Where(p => C.WouldJoin(p, out _) && bill + C.WageDemand(p) <= M.wageBudget).ToList();
            const int per = 40;
            int pages = Mathf.Max(1, (all.Count + per - 1) / per);
            page = Mathf.Clamp(page, 0, pages - 1);
            var nav = Ui.Rect(left.transform, "Nav");
            Ui.Row(nav, 10);
            Ui.Size(Ui.Label(nav, $"{all.Count} players  ·  page {page + 1} of {pages}", 17, Ui.Muted), -1, -1, 1);
            Ui.Size(Ui.Button(nav, "<", () => { page--; App.Show(this); }, Ui.ButtonColor, 34, 16, null, Sound.Select), 50);
            Ui.Size(Ui.Button(nav, ">", () => { page++; App.Show(this); }, Ui.ButtonColor, 34, 16, null, Sound.Select), 50);
            var list = Ui.Scroll(left.transform, 3);
            Ui.Size(list.parent.parent, -1, -1, 1, 1);
            foreach (var p in all.Skip(page * per).Take(per)) MarketRow(list, p);

            // Right: your squad, and bids for your players
            var right = Ui.Rect(body, "Right");
            Ui.Column(right, 14);
            Ui.Size(right, 600, -1, 0, 1);
            if (M.bids.Count > 0)
            {
                var bids = Ui.Panel(right, "Bids", Ui.Panel2, 4, 16);
                Ui.Header(bids.transform, "Bids for your players", null, Ui.Text, 18);
                for (int i = 0; i < M.bids.Count; i++)
                {
                    var b = M.bids[i];
                    var pl = C.People.Find(b.playerId);
                    if (pl == null) continue;
                    int idx = i;
                    var row = Ui.Rect(bids.transform, "Bid");
                    Ui.Row(row, 10);
                    Ui.Size(Ui.Label(row, $"{C.ClubName(b.clubId)} offer <b>{Career.FormatMoney(b.fee)}</b> for {pl.name} ({pl.ovr})", 18), -1, -1, 1);
                    Ui.Size(Ui.Button(row, "Accept", () => Show(C.AcceptBid(idx)), Ui.ButtonPrimary, 36, 16, null, Sound.Confirm), 110);
                    Ui.Size(Ui.Button(row, "No", () => { M.bids.RemoveAt(idx); App.Show(this); }, Ui.ButtonColor, 36, 16, null, Sound.Back), 70);
                }
            }
            var mine = Ui.Panel(right, "Mine", null, 4, 16);
            Ui.Size(mine, -1, -1, 1, 1);
            Ui.Header(mine.transform, "Your squad", "Sell to the best club that wants him, or release him for nothing.", Ui.Text, 18);
            var ml = Ui.Scroll(mine.transform, 3);
            Ui.Size(ml.parent.parent, -1, -1, 1, 1);
            foreach (var p in C.Teammates())
            {
                var id = p.id;
                var row = Ui.Box(ml, Ui.Panel2, "Player");
                Ui.Row(row, 8, 4);
                Ui.Size(Ui.Label(row.transform, $"{p.pos}", 15, Ui.Muted, FontStyles.Bold), 44);
                Ui.Size(Ui.Label(row.transform, $"{p.name}  <color={Ui.ColourTag(Ui.Muted)}>{p.AgeIn(S.seasonYear)}  ·  {Career.FormatMoney(C.AskingFee(p))}</color>", 16), -1, -1, 1);
                Ui.Size(Ui.Label(row.transform, $"{p.ovr}", 18, Ui.StatColour(p.ovr), FontStyles.Bold, TextAlignmentOptions.Right), 34);
                Ui.Size(Ui.Button(row.transform, "Sell", () => Show(C.Sell(id)), Ui.ButtonColor, 32, 15, null, Sound.Select), 66);
                Ui.Size(Ui.Button(row.transform, "Release", () => Show(C.ReleasePlayer(id)), Ui.Panel3, 32, 15, null, Sound.Back), 86);
            }
        }

        void MarketRow(Transform list, SquadPlayer p)
        {
            var id = p.id;
            long fee = C.AskingFee(p);
            bool willing = C.WouldJoin(p, out var why);
            int wage = C.WageDemand(p);
            var row = Ui.Box(list, Ui.Panel2, "Player");
            Ui.Row(row, 10, 5);
            Ui.Size(Ui.Label(row.transform, p.pos, 16, Ui.Muted, FontStyles.Bold), 48);
            Ui.Flag(row.transform, Ui.FlagSprite(App.Db.FlagCode(p.nation)), 16);
            Ui.Size(Ui.Label(row.transform, $"<b>{p.name}</b>  <color={Ui.ColourTag(Ui.Muted)}>{p.AgeIn(S.seasonYear)}  ·  {C.ClubOf(p)}</color>\n" +
                $"<size=15><color={Ui.ColourTag(Ui.Muted)}>£{wage:N0}/wk" + (p.pot > p.ovr ? $"  ·  could reach {p.pot}" : "") + "</color></size>", 17), -1, -1, 1);
            Ui.Size(Ui.Label(row.transform, $"{p.ovr}", 20, Ui.StatColour(p.ovr), FontStyles.Bold, TextAlignmentOptions.Right), 40);
            var b = Ui.Button(row.transform, fee == 0 ? "Sign free" : $"Bid {Career.FormatMoney(fee)}", () => Show(C.Bid(id, fee)),
                willing ? Ui.ButtonPrimary : Ui.Panel3, 40, 16, willing ? null : why, Sound.Select);
            Ui.Size(b, 150, 40);
            if (fee > 0)
                Ui.Size(Ui.Button(row.transform, "Lowball", () => Show(C.Bid(id, (long)(fee * 0.8))), Ui.ButtonColor, 40, 14,
                    $"Offer {Career.FormatMoney((long)(fee * 0.8))}: they may not take it.", Sound.Select), 90, 40);
        }

        void Show(TransferResult r)
        {
            reply = r.message;
            replyGood = r.done;
            Sfx.Play(r.done ? Sound.Confirm : Sound.Bad);
            App.AutoSave();
            App.Show(this);
        }

        public override bool OnBack() { App.Refresh(); return true; }
    }
}

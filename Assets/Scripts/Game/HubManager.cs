using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>The hub in a manager career: the manager card, team and transfer buttons, and the end of a career.</summary>
    public partial class HubScreen
    {
        void BuildManagerCard(Transform parent)
        {
            var m = C.M;
            var card = Ui.Panel(parent, "ManagerCard", null, 8, 20);
            card.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().padding.left = 26;
            Ui.Size(card, 440, -1, 0, 1);
            var stripe = Ui.KitStripe(card.transform, C.Club, 6, true);
            Ui.Pin(stripe.rectTransform, left: true, thickness: 6);

            Ui.Display(card.transform, "Manager", 18, Ui.Muted);
            Ui.Display(card.transform, S.player.name, 40, Ui.Text, TextAlignmentOptions.Left, true, true);
            var nationRow = Ui.Rect(card.transform, "Nation");
            Ui.Row(nationRow, 8);
            Ui.Flag(nationRow, Ui.FlagSprite(App.Db.FlagCode(S.player.nation)), 20);
            Ui.Size(Ui.Label(nationRow, $"{S.player.nation}  <color={Ui.ColourTag(Ui.Muted)}>·  Age {S.player.age}</color>", 19), -1, -1, 1);

            Section(card.transform, "Standing");
            Meter(card.transform, "Reputation", m.reputation, Ui.Text, "Bigger clubs and national teams only hire managers with a name.");
            Meter(card.transform, "Board", m.confidence, m.confidence < 25 ? Ui.Bad : m.confidence < 50 ? Ui.Warn : Ui.Good,
                "The board's faith in you. Results above expectations raise it; fall too low and you're sacked.");
            Ui.Label(card.transform, m.unemployed ? $"<color={Ui.ColourTag(Ui.Warn)}>Out of work</color>"
                : $"Board's aim: <b>{C.BoardExpectation}</b>  <color={Ui.ColourTag(Ui.Muted)}>({Career.Ordinal(m.target)})</color>", 19);
            if (!string.IsNullOrEmpty(m.nationJob))
                Ui.Label(card.transform, $"Also managing <b>{C.NationOf(m.nationJob)?.name}</b>", 19, Ui.Accent);

            if (!m.unemployed)
            {
                Section(card.transform, "Money");
                Ui.Label(card.transform, $"Transfer budget  <b><color={Ui.ColourTag(Ui.Accent)}>{C.Money(C.M.budget)}</color></b>", 20);
                int bill = C.WageBill(S.clubId);
                Ui.Label(card.transform, $"Wages  {C.WageText(bill)} <color={Ui.ColourTag(Ui.Muted)}>of {C.WageText(m.wageBudget)} a week</color>", 19, bill > m.wageBudget ? Ui.Warn : Ui.Text);
                Ui.Label(card.transform, C.TransferWindowOpen ? $"<color={Ui.ColourTag(Ui.Good)}>{C.WindowName} open</color>" : $"<color={Ui.ColourTag(Ui.Muted)}>Transfer window shut</color>", 18);

                Section(card.transform, "Team");
                Ui.Label(card.transform, $"{m.formation}  ·  {m.mentality}" + (m.autoPick ? "  ·  best eleven" : "  ·  your eleven"), 19);
                var injured = C.People?.Squad(S.clubId).Where(p => p.injury > 0).ToList();
                if (injured != null && injured.Count > 0)
                    Ui.Label(card.transform, $"Injured: {string.Join(", ", injured.Take(4).Select(p => $"{p.Surname} ({p.injury}w)"))}", 17, Ui.Warn);
            }

            Section(card.transform, "Record");
            int pl = m.played + m.spells.Sum(x => x.played), w = m.won + m.spells.Sum(x => x.won);
            Ui.Label(card.transform, $"{pl} games  ·  {w} wins  ·  {(pl > 0 ? 100 * w / pl : 0)}%\n" +
                $"<color={Ui.ColourTag(Ui.Muted)}>{m.spells.Count + (m.unemployed ? 0 : 1)} job(s)  ·  sacked {m.sackings}x  ·  {S.trophies.Count} trophies</color>", 19);
        }

        void ManagerButtons(Transform parent)
        {
            int open = C.JobOpenings().Count;
            Ui.Size(Ui.Button(parent, C.M.unemployed ? "Find a job  (J)" : "Jobs  (J)", () => App.Show(new JobsScreen()),
                C.M.unemployed ? Ui.ButtonPrimary : Ui.ButtonColor, 46, 18,
                $"{open} jobs open at clubs and national teams. Apply for one yourself.", Sound.Select), 0, 46, 1);
            if (C.M.unemployed) return;
            Ui.Size(Ui.Button(parent, "Team & tactics  (Q)", () => App.Show(new TacticsScreen()), Ui.ButtonColor, 46, 18,
                "Pick your eleven, the formation and how you play.", Sound.Select), 0, 46, 1);
            var t = Ui.Button(parent, C.TransferWindowOpen ? "Transfers  (B)" : "Transfers (shut)", () => App.Show(new TransferScreen()), Ui.ButtonColor, 46, 18,
                C.TransferWindowOpen ? $"Buy, sell and release players. {C.Money(C.M.budget)} to spend." : "The window opens in the summer and for three weeks in January.", Sound.Select);
            t.interactable = C.TransferWindowOpen;
            Ui.Size(t, 0, 46, 1);
        }

        void BuildManagerRetired(Transform main)
        {
            var m = C.M;
            Heading(main, "Career over", $"{S.player.name} retired from management at {S.player.age}.");
            int pl = m.spells.Sum(x => x.played), w = m.spells.Sum(x => x.won);
            Ui.Label(main, $"{pl} games  ·  {w} wins  ·  {S.trophies.Count} trophies  ·  reputation {m.reputation}", 24, Ui.Accent, FontStyles.Bold);
            Section(main, "Jobs");
            var list = Ui.Scroll(main, 4);
            foreach (var x in m.spells)
                Ui.Label(list, $"{x.fromYear}-{x.toYear}  <b>{C.ClubName(x.clubId)}</b>  <color={Ui.ColourTag(Ui.Muted)}>P{x.played} W{x.won} D{x.drawn} L{x.lost}  ·  {x.ending}</color>", 19);
            foreach (var t in S.trophies) Ui.Label(list, $"{t.seasonYear}/{(t.seasonYear + 1) % 100:00}  {t.name}", 18, Ui.Accent);
            Ui.Button(main, "Back to the menu", () => { App.SaveNow(); App.ShowMainMenu(); }, Ui.ButtonColor, 56, 22);
        }
    }
}

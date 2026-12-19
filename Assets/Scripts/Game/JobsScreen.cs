using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Manager mode: the jobs open at clubs and national teams, and applying for them. Esc goes back.</summary>
    public class JobsScreen : ScreenBase
    {
        Career C => App.Career;
        CareerState S => C.S;
        ManagerState M => C.M;

        string reply;
        bool replyGood;

        public override void Build(RectTransform root)
        {
            var pageRt = Ui.Fill(Ui.Rect(root, "Jobs"), 0);
            var col = Ui.Column(pageRt, 14, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(80, 80, 40, 30);

            var header = Ui.Rect(pageRt, "Header");
            Ui.Row(header, 20);
            var titles = Ui.Rect(header, "Titles");
            Ui.Column(titles, 2);
            Ui.Size(titles, -1, -1, 1);
            Ui.Display(titles, "Jobs", 60, Ui.Text, TextAlignmentOptions.Left, true, true);
            string now = M.unemployed ? "Out of work" : $"Manager of {C.ClubName(S.clubId)}";
            if (!string.IsNullOrEmpty(M.nationJob)) now += $" and {C.NationOf(M.nationJob)?.name}";
            Ui.Label(titles, $"{now}  ·  <color={Ui.ColourTag(Ui.Muted)}>reputation {M.reputation}/100  ·  jobs open and fill every few weeks</color>", 21);
            Ui.Size(Ui.Button(header, "Back  (Esc)", () => App.Refresh(), Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            if (reply != null)
            {
                var says = Ui.Panel(pageRt, "Reply", Ui.Panel2, 4, 14);
                var edge = Ui.Box(says.transform, replyGood ? Ui.Good : Ui.Bad, "Edge");
                edge.raycastTarget = false;
                Ui.Pin(edge.rectTransform, left: true, thickness: 5);
                Ui.Label(says.transform, reply, 20);
            }

            if (!string.IsNullOrEmpty(M.agreedClubId))
                Ui.Label(pageRt, $"Agreed: you take charge of <b>{C.ClubName(M.agreedClubId)}</b> in the summer.", 20, Ui.Accent);

            var body = Ui.Rect(pageRt, "Body");
            Ui.Row(body, 16, 0, TextAnchor.UpperLeft).childForceExpandHeight = true;
            Ui.Size(body, -1, -1, 1, 1);
            var openings = C.JobOpenings();
            Column(body, "Clubs", openings.Where(o => !o.national).ToList(),
                S.phase == Phase.SeasonReview ? "Take a job now and the new season starts there."
                : "A club in your league: you take over now. Another league: you start in the summer.");
            Column(body, "National teams", openings.Where(o => o.national).ToList(), "Alongside your club job: the international weeks and summer tournaments.");
        }

        void Column(Transform parent, string title, System.Collections.Generic.List<JobOpening> jobs, string note)
        {
            var panel = Ui.Panel(parent, title, null, 8, 18);
            Ui.Size(panel, -1, -1, 1, 1);
            Ui.Header(panel.transform, title, null, Ui.Text, 24);
            Ui.Label(panel.transform, note, 17, Ui.Muted);
            if (title == "National teams" && !string.IsNullOrEmpty(M.nationJob))
            {
                Ui.Button(panel.transform, $"Step down as {C.NationOf(M.nationJob)?.name} manager", () =>
                {
                    reply = $"You step down as manager of {C.NationOf(M.nationJob)?.name}.";
                    replyGood = true;
                    C.ResignNationalJob();
                    App.SaveNow();
                    App.Show(this);
                }, Ui.ButtonColor, 40, 17, null, Sound.Select);
            }
            var list = Ui.Scroll(panel.transform, 6);
            if (jobs.Count == 0) Ui.Label(list, "Nothing open right now.", 19, Ui.Muted);
            foreach (var o in jobs) Row(list, o);
        }

        void Row(Transform list, JobOpening o)
        {
            var row = Ui.Box(list, Ui.Panel2, "Job");
            var h = Ui.Row(row, 12, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(12, 12, 8, 8);
            h.childForceExpandWidth = false;
            Ui.Size(row, -1, 66);
            string flag = o.national ? C.Db.FlagCode(o.name) : null;
            var sprite = o.national ? (flag != null ? Ui.FlagSprite(flag) : null) : Ui.CrestSprite(C.Db.Club(o.id));
            if (sprite != null) Ui.Icon(row.transform, sprite, 44);

            var text = Ui.Rect(row.transform, "Text");
            Ui.Column(text, 0);
            Ui.Size(text, -1, -1, 1);
            Ui.Label(text, $"<b>{o.name}</b>" + (o.sameLeague ? $"  <color={Ui.ColourTag(Ui.Accent)}>starts now</color>" : ""), 20);
            Ui.Label(text, $"{o.league}  ·  level {o.reputation}", 16, Ui.Muted);

            var chance = o.chance >= 0.7f ? Ui.Good : o.chance >= 0.4f ? Ui.Accent : o.chance >= 0.15f ? Ui.Warn : Ui.Bad;
            var lbl = Ui.Label(row.transform, o.chanceLabel, 17, chance, FontStyles.Bold);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            var b = Ui.Button(row.transform, o.applied ? "Applied" : "Apply", () => Apply(o), Ui.ButtonPrimary, 44, 18,
                $"About a {Mathf.RoundToInt(o.chance * 100)}% chance, from your reputation against theirs.", Sound.Select);
            b.interactable = !o.applied;
            Ui.Size(b, 130, 44);
        }

        void Apply(JobOpening o)
        {
            string clubBefore = S.clubId;
            var r = C.ApplyForJob(o.id);
            reply = r.message;
            replyGood = r.hired;
            Sfx.Play(r.hired ? Sound.Confirm : Sound.Bad);
            App.SaveNow();
            if (r.hired && r.startsNow && S.clubId != clubBefore) { App.Refresh(); return; }
            App.Show(this);
        }
    }
}

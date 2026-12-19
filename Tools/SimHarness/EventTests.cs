using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RiseToGlory.Core;

/// <summary>Event cards: the events data, text slots, effect previews, injury risk, frequency and once-per-career events.</summary>
static class EventTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static readonly HashSet<string> Slots = new HashSet<string> { "club", "rival", "teammate", "nation", "surname", "manager" };

    public static int Run(GameDatabase db)
    {
        failures = 0;
        float freq = Career.EventFrequency;
        try { RunAll(db); }
        finally { Career.EventFrequency = freq; }
        Console.WriteLine(failures == 0 ? "EventTests: all passed" : $"EventTests: {failures} failure(s)");
        return failures;
    }

    static void RunAll(GameDatabase db)
    {
        // ---- The data
        var events = db.Events;
        Check(events.Count >= 60, $"a big pool of events ({events.Count})");
        Check(events.Select(e => e.id).Distinct().Count() == events.Count, "event ids are unique");
        foreach (var e in events)
        {
            Check(Career.EventCategories.Contains(e.category), $"{e.id}: a known category ({e.category ?? "none"})");
            Check(!string.IsNullOrWhiteSpace(e.title) && !string.IsNullOrWhiteSpace(e.text), $"{e.id}: a title and text");
            Check(e.choices.Count >= 2 && e.choices.Count <= 3, $"{e.id}: two or three choices ({e.choices.Count})");
            Check(e.status == "any" || e.status == "academy" || e.status == "pro", $"{e.id}: status any/academy/pro");
            foreach (Match m in Regex.Matches(e.title + e.text + string.Concat(e.choices.Select(c => c.label + c.result)), @"\{(\w+)\}"))
                Check(Slots.Contains(m.Groups[1].Value), $"{e.id}: known text slot {{{m.Groups[1].Value}}}");
            bool usesRival = (e.title + e.text + string.Concat(e.choices.Select(c => c.label + c.result))).Contains("{rival}");
            Check(!usesRival || e.needsRival, $"{e.id}: uses {{rival}} so needs a rival");
            foreach (var c in e.choices)
            {
                var fx = c.effects ?? new EventEffects();
                Check(Math.Abs(fx.morale) <= 15 && Math.Abs(fx.fitness) <= 30 && Math.Abs(fx.reputation) <= 8, $"{e.id}: effects in range");
                Check(fx.injuryChance >= 0 && fx.injuryChance <= 0.6f, $"{e.id}: injury chance 0-60%");
                Check(fx.injuryChance == 0 || fx.injuryWeeks > 0, $"{e.id}: an injury risk says how long the injury is");
                Check((fx.stats ?? new List<StatChange>()).All(s => s.stat == "key" || Ratings.TryParseStat(s.stat, out _)), $"{e.id}: stat names are real");
            }
        }
        Check(events.Count(e => e.minYear == 0) >= 40, "most events can happen in any era");

        // ---- Text slots and previews
        var c0 = Career.StartNew(db, Career.RollPlayer("Sam Hartley", "England", Position.ST, 17, 5), "AVL", 2026, 5);
        string filled = c0.EventText("{surname} of {club}, with {teammate}, for {nation}");
        Check(!filled.Contains("{") && filled.Contains("Hartley") && filled.Contains(c0.Club.shortName ?? c0.Club.name), "text slots are filled: " + filled);
        Check(c0.EventText("{teammate}") == c0.EventText("{teammate}"), "the teammate in an event stays the same while it's shown");
        var chips = c0.EffectChips(new EventEffects { morale = 3, fitness = -10, stats = new List<StatChange> { new StatChange { stat = "key", amount = 1 } }, injuryChance = 0.3f, injuryWeeks = 2 });
        Check(chips.Any(x => x.Contains("Morale +3")) && chips.Any(x => x.Contains("Fitness -10")) && chips.Any(x => x.StartsWith("+1 ")) && chips.Any(x => x.Contains("30%")),
            "a choice previews its effects: " + string.Join(", ", chips));

        // ---- Injury risk
        int hurt = 0;
        for (int i = 0; i < 40; i++)
        {
            var c = WithEvent(db, (uint)(100 + i), new EventEffects { injuryChance = 0.5f, injuryWeeks = 3 });
            int before = c.S.player.injuryWeeks;
            c.ResolveEvent(0);
            if (c.S.player.injuryWeeks > before) hurt++;
        }
        Check(hurt > 8 && hurt < 32, $"a 50% injury risk hurts about half the time ({hurt} of 40)");
        var sure = WithEvent(db, 7, new EventEffects { morale = 4 });
        sure.ResolveEvent(0);
        Check(sure.S.lastEventChips.Any(x => x.Contains("Morale +4")) && sure.S.phase == Phase.Match, "the result is kept for the card, then on to the match");
        db.Events.RemoveAll(e => e.id.StartsWith("test_"));

        // ---- Frequency
        int Count(float f, uint seed)
        {
            Career.EventFrequency = f;
            var c = Career.StartNew(db, Career.RollPlayer("P", "England", Position.CM, 17, seed), "AVL", 2026, seed);
            int n = 0;
            for (int w = 0; w < 30 && c.S.phase != Phase.SeasonReview; w++)
            {
                if (c.S.phase == Phase.Training) c.Train("drills");
                if (c.S.phase == Phase.Event) { n++; c.ResolveEvent(0); }
                if (c.S.phase == Phase.Match) c.PlayMatch();
            }
            return n;
        }
        var gs = new GameSettings();
        Check(gs.events == 2 && gs.EventFrequency == 1f, "events are normal by default");
        gs.events = 9; gs.Sanitise();
        Check(gs.events == 3 && gs.EventFrequency == 2f, "the events setting is kept in range");
        gs.events = 0;
        Check(gs.EventFrequency == 0f, "events can be turned off");
        int off = Count(0f, 11), normal = Count(1f, 11), often = Count(2f, 11);
        Check(off == 0, $"events off means no events ({off})");
        Check(normal > 0 && often > normal, $"more events when set to often ({normal} normal, {often} often)");
        Career.EventFrequency = 1f;

        // ---- Once per career, and the rival
        var onceEv = events.FirstOrDefault(e => e.once);
        Check(onceEv != null, "some events happen once per career");
        var career = Career.StartNew(db, Career.RollPlayer("P", "England", Position.CM, 17, 21), "AVL", 2026, 21);
        var seen = new Dictionary<string, int>();
        Career.EventFrequency = 2f;
        for (int y = 0; y < 8 && career.S.phase != Phase.Retired; y++)
        {
            for (int g = 0; g < 200 && career.S.phase != Phase.SeasonReview && career.S.phase != Phase.Retired; g++)
            {
                if (career.S.phase == Phase.Training) career.Train("drills");
                else if (career.S.phase == Phase.Event)
                {
                    var e = career.PendingEvent();
                    seen[e.id] = seen.TryGetValue(e.id, out var k) ? k + 1 : 1;
                    Check(!career.EventText(e.text).Contains("{"), $"{e.id}: every slot filled in play");
                    Check(!e.needsRival || career.Rival != null, $"{e.id}: only with a rival");
                    career.ResolveEvent(1 % e.choices.Count);
                }
                else career.PlayMatch();
            }
            if (career.S.phase == Phase.SeasonReview) career.StayPut();
        }
        Career.EventFrequency = 1f;
        Check(seen.Count >= 20, $"plenty of different events over a career ({seen.Count})");
        Check(events.Where(e => e.once).All(e => !seen.TryGetValue(e.id, out var n) || n <= 1), "once-per-career events happen at most once");

        // ---- Managers don't get player events
        var mgr = Career.StartManager(db, "Boss", "England", 42, "WOL", 2026, 3);
        Career.EventFrequency = 2f;
        bool anyEvent = false;
        for (int w = 0; w < 20; w++)
        {
            if (mgr.S.phase == Phase.Training) mgr.Train(mgr.TrainingOptions()[0].id);
            if (mgr.S.phase == Phase.Event) { anyEvent = true; mgr.ResolveEvent(0); }
            if (mgr.S.phase == Phase.Match) mgr.PlayMatch();
        }
        Career.EventFrequency = 1f;
        Check(!anyEvent, "managers don't get player events");
    }

    /// <summary>A career paused on a made-up event with one choice of the given effects.</summary>
    static Career WithEvent(GameDatabase db, uint seed, EventEffects fx)
    {
        var c = Career.StartNew(db, Career.RollPlayer("P", "England", Position.CM, 17, seed), "AVL", 2026, seed);
        var ev = new EventDef { id = "test_" + seed, title = "Test", text = "Test", status = "any", category = "club",
            choices = new List<EventChoice> { new EventChoice { label = "Go", result = "Done", effects = fx }, new EventChoice { label = "No", result = "No" } } };
        db.Events.Add(ev);
        c.S.pendingEventId = ev.id;
        c.S.phase = Phase.Event;
        return c;
    }
}

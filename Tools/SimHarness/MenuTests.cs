using System;
using System.Text.Json;
using RiseToGlory.Core;

/// <summary>Headless checks for settings, sound mixing, the Konami code and secret-player editing.</summary>
static class MenuTests
{
    static int failures;

    public static int Run()
    {
        failures = 0;
        SettingsDefaultsWhenMissing();
        MixMutes();
        MixMultiplies();
        KonamiExact();
        KonamiToleratesRestart();
        KonamiWrongKeyResets();
        SecretPotentialAtLeastOverall();
        SecretStatsClamped();
        LatestSkipsUnreadable();
        ClassicSlotsApart();
        Console.WriteLine(failures == 0 ? "MenuTests: all passed" : $"MenuTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static GameSettings Parse(string json) =>
        JsonSerializer.Deserialize<GameSettings>(json, new JsonSerializerOptions { IncludeFields = true });

    static bool Near(float a, float b) => Math.Abs(a - b) < 0.0001f;

    static void SettingsDefaultsWhenMissing()
    {
        foreach (var json in new[] { null, "", "{bad" })
        {
            var s = GameSettings.Load(json, Parse);
            Check(s != null && Near(s.master, 0.8f), $"defaults master for '{json}'");
            Check(s != null && s.windowMode == WindowMode.Borderless, $"defaults window mode for '{json}'");
        }
        var clamped = GameSettings.Load("{\"master\":3.5,\"crowd\":-1}", Parse);
        Check(Near(clamped.master, 1f) && Near(clamped.crowd, 0f), "volumes clamp to 0-1");
    }

    static void MixMutes()
    {
        var s = new GameSettings { master = 0 };
        Check(s.Volume(SoundCategory.UI, false) == 0, "master 0 mutes UI");
        s = new GameSettings { whistle = 0 };
        Check(s.Volume(SoundCategory.Whistle, false) == 0, "whistle 0 mutes whistle");
        s = new GameSettings();
        Check(s.Volume(SoundCategory.Crowd, true) == 0, "crowd quiet when skipping");
        Check(s.Volume(SoundCategory.Whistle, true) == 0, "whistle quiet when skipping");
        Check(Near(s.Volume(SoundCategory.UI, true), 0.8f * 0.7f), "UI still plays when skipping");
        s.quietWhenSkipping = false;
        Check(s.Volume(SoundCategory.Crowd, true) > 0, "crowd plays when skipping if the switch is off");
    }

    static void MixMultiplies()
    {
        var s = new GameSettings();
        Check(Near(s.Volume(SoundCategory.Crowd, false), 0.8f * 0.8f), "crowd = master x crowd");
        Check(Near(s.Volume(SoundCategory.Radio, false), 0.8f * 0.6f), "radio = master x radio");
    }

    static readonly string[] Code = { "up", "up", "down", "down", "left", "right", "left", "right", "b", "a" };

    static void KonamiExact()
    {
        var k = new KonamiDetector();
        for (int i = 0; i < Code.Length; i++)
        {
            bool hit = k.Push(Code[i]);
            Check(hit == (i == Code.Length - 1), $"exact code: key {i} returned {hit}");
        }
        Check(!k.Push("up"), "does not fire again on the next key");
    }

    static void KonamiToleratesRestart()
    {
        var k = new KonamiDetector();
        var keys = new[] { "up", "up", "up", "down", "down", "left", "right", "left", "right", "b", "a" };
        bool last = false;
        for (int i = 0; i < keys.Length; i++) last = k.Push(keys[i]);
        Check(last, "extra leading up still matches");
    }

    static void KonamiWrongKeyResets()
    {
        var k = new KonamiDetector();
        bool any = false;
        foreach (var key in new[] { "up", "up", "down", "down", "left", "right", "left", "right", "a", "b" }) any |= k.Push(key);
        Check(!any, "a and b swapped never matches");
    }

    static void SecretPotentialAtLeastOverall()
    {
        var p = Career.RollPlayer("Test", "England", Position.ST, 16, 7);
        var stats = new Attributes();
        for (int i = 0; i < Ratings.StatCount; i++) stats.Set((Stat)i, 90);
        Career.ApplyCustomStats(p, stats, 60);
        int ovr = Ratings.Overall(p.attributes, p.position);
        Check(p.potential >= ovr, $"potential {p.potential} >= overall {ovr}");
        Check(p.potentialLow <= p.potential && p.potentialHigh >= p.potential, "scouted range brackets potential");
    }

    static void LatestSkipsUnreadable()
    {
        // slot 2 is newest but damaged; slot 0 is the newest readable one
        var when = new[] { new DateTime(2026, 1, 2), new DateTime(2026, 1, 1), new DateTime(2026, 1, 3), DateTime.MinValue, DateTime.MinValue };
        var ok = new[] { true, true, false, false, false };
        Check(SaveSlots.Latest(5, i => when[i], i => ok[i]) == 0, "latest skips the damaged newest slot");
        Check(SaveSlots.Latest(5, i => DateTime.MinValue, i => false) == -1, "no saves gives -1");
    }

    static void SecretStatsClamped()
    {
        var p = Career.RollPlayer("Test", "England", Position.CB, 16, 9);
        var stats = new Attributes { pace = 150, shooting = 0 };
        Career.ApplyCustomStats(p, stats, 70);
        Check(p.attributes.pace == 99, $"pace clamps to 99, got {p.attributes.pace}");
        Check(p.attributes.shooting == 1, $"shooting clamps to 1, got {p.attributes.shooting}");
    }

    static void ClassicSlotsApart()
    {
        Check(SaveSlots.NormalSlots == 5 && SaveSlots.FirstSecretSlot == 5 && SaveSlots.SecretSlots == 3, "normal 0-4, secret 5-7");
        Check(SaveSlots.FirstClassicSlot == 8 && SaveSlots.ClassicSlots == 3, "Classics slots 8-10");
        Check(SaveSlots.FirstClassicSlot >= SaveSlots.FirstSecretSlot + SaveSlots.SecretSlots, "Classics slots after the secret ones");
        // "Continue" on the main menu looks at normal slots only: a newer Classics save is never picked.
        int latest = SaveSlots.Latest(SaveSlots.NormalSlots, s => s == 1 ? new DateTime(2026, 1, 1) : DateTime.MinValue, s => true);
        Check(latest == 1, "Latest over normal slots picks slot 1");
    }
}

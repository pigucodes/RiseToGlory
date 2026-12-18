using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseToGlory.Core;

/// <summary>The themes for each mode and era: Floodlit unchanged, everything readable, every era more than a recolour.</summary>
static class ThemeTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    public static int Run(string root)
    {
        failures = 0;
        FloodlitIsToday();
        Contrast();
        MenuIsFloodlit();
        EraThemesNamed(Path.Combine(root, "Assets", "Resources", "Data"));
        NotARecolour();
        FontFilesExist(Path.Combine(root, "Assets", "Resources", "Fonts"));
        NoHardCodedWhite(Path.Combine(root, "Assets", "Scripts", "Game"));
        CabinetReadsOnItsShelves(Path.Combine(root, "Assets", "Scripts", "Game", "TrophyCabinetScreen.cs"));
        NoHitchOnEraChoice(Path.Combine(root, "Assets", "Scripts", "Game"));
        SoundSets();
        MatchSoundsAreSoft();
        Console.WriteLine(failures == 0 ? "ThemeTests: all passed" : $"ThemeTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    static void FloodlitIsToday()
    {
        var t = Themes.Floodlit;
        var pairs = new (string name, string theme, string today)[]
        {
            ("bg", t.bg, Palette.Night), ("panel", t.panel, Palette.Panel), ("panel2", t.panel2, Palette.Panel2), ("track", t.track, Palette.Track),
            ("text", t.text, Palette.Chalk), ("muted", t.muted, Palette.ChalkDim), ("accent", t.accent, Palette.Signal), ("accentInk", t.accentInk, Palette.SignalInk),
            ("good", t.good, Palette.Grass), ("bad", t.bad, Palette.Card), ("warn", t.warn, Palette.Amber), ("ghost", t.ghost, Palette.Ghost),
        };
        foreach (var (name, theme, today) in pairs) Check(Same(theme, today), $"Floodlit {name} is {theme}, today it's {today}");
        for (int v = 1; v <= 99; v++) Check(Same(t.StatColour(v), Palette.StatColour(v)), $"Floodlit stat colour {v} changed");
        Check(t.displayFont == "BarlowCondensed-SemiBold" && t.displayBoldFont == "BarlowCondensed-Bold" && t.bodyFont == "Barlow-Regular" && t.bodyBoldFont == "Barlow-Medium", "Floodlit fonts are Barlow");
        Check(t.displayUpper && Math.Abs(t.displaySpacing - 1.5f) < 0.001f, "Floodlit display text: capitals, spacing 1.5");
        Check(t.shape == "cut" && t.texture == "pitch" && t.soundSet == "floodlit", "Floodlit shape, texture and sounds unchanged");
        Check(Math.Abs(t.displayScale - 1f) < 0.001f, "Floodlit display text is not rescaled");
        foreach (var th in Themes.All) Check(th.displayScale >= 0.8f && th.displayScale <= 1.5f, $"{th.id}: display scale {th.displayScale} is between 0.8 and 1.5");
        Check(Themes.MaradonaEra.displayScale >= 1.2f, "VT323 is drawn larger, as in the mockup");
    }

    static void AtLeast(ThemeDef t, string fg, string fgName, string bg, string bgName, double min)
    {
        double c = ColourMath.Contrast(fg, bg);
        Check(c >= min, $"{t.id}: {fgName} on {bgName} contrast {c:0.00} < {min}");
    }

    static void Contrast()
    {
        foreach (var t in Themes.All)
        {
            var surfaces = new[] { (t.bg, "bg"), (t.panel, "panel"), (t.panel2, "panel2") };
            foreach (var (s, n) in surfaces)
            {
                AtLeast(t, t.text, "text", s, n, 7);
                AtLeast(t, t.muted, "muted", s, n, 4.5);
            }
            AtLeast(t, t.accent, "accent", t.bg, "bg", 3);
            AtLeast(t, t.accent, "accent", t.panel, "panel", 3);
            AtLeast(t, t.accentInk, "accentInk", t.accent, "accent", 4.5);
            // Floodlit keeps today's checks (against the background, VisualTests); new themes must read on their panels.
            var (under, underName) = t == Themes.Floodlit ? (t.bg, "bg") : (t.panel, "panel");
            AtLeast(t, t.good, "good", under, underName, 4.5);
            AtLeast(t, t.bad, "bad", under, underName, 4.5);
            AtLeast(t, t.warn, "warn", under, underName, 4.5);
            Check(t.statTiers != null && t.statTiers.Length == 5, $"{t.id}: five stat tiers");
            foreach (var tier in t.statTiers ?? new string[0])
            {
                AtLeast(t, tier, "stat tier " + tier, under, underName, 4.5);
                Check(!Same(tier, t.accent), $"{t.id}: stat tier {tier} borrows the accent colour");
            }
        }
    }

    static void MenuIsFloodlit()
    {
        Check(Themes.For("") == Themes.Floodlit && Themes.For(null) == Themes.Floodlit, "the modern game and main menu use Floodlit");
        Check(Themes.For("golden-age") == Themes.GoldenAge, "golden-age theme");
        Check(Themes.For("maradona-era") == Themes.MaradonaEra, "maradona-era theme");
        Check(Themes.For("samba-stars") == Themes.SambaStars, "samba-stars theme");
        Check(Themes.For("nope") == Themes.Floodlit && Themes.Get("nope") == Themes.Floodlit, "an unknown theme falls back to Floodlit");
        Check(Themes.Get("classics-menu") == Themes.ClassicsMenu, "classics-menu theme by id");
        Check(Themes.All.Count == 5, "five themes");
    }

    static void EraThemesNamed(string dataDir)
    {
        foreach (var id in new[] { "golden-age", "maradona-era", "samba-stars" })
        {
            var db = Program.LoadEra(dataDir, id);
            Check(db != null && Themes.Get(db.Era.theme).id == db.Era.theme, $"era {id} names a theme that exists ({db?.Era?.theme})");
        }
    }

    static void NotARecolour()
    {
        var all = Themes.All;
        foreach (var (name, pick) in new (string, Func<ThemeDef, string>)[] { ("texture", t => t.texture), ("sound set", t => t.soundSet) })
            Check(all.Select(pick).Distinct().Count() == all.Count, $"every theme has its own {name}");
        // The Classics menu is a shelf of programmes, so it shares the Golden Age's shapes and typefaces; Floodlit and the eras all differ.
        var eras = new[] { Themes.Floodlit, Themes.GoldenAge, Themes.MaradonaEra, Themes.SambaStars };
        Check(eras.Select(t => t.shape).Distinct().Count() == eras.Length, "Floodlit and each era have their own shapes");
        Check(eras.Select(t => t.displayFont).Distinct().Count() == eras.Length, "Floodlit and each era have their own display font");
    }

    static void FontFilesExist(string fontDir)
    {
        foreach (var t in Themes.All)
            foreach (var f in new[] { t.displayFont, t.displayBoldFont, t.bodyFont, t.bodyBoldFont })
                Check(File.Exists(Path.Combine(fontDir, f + ".ttf")), $"{t.id}: font {f}.ttf is in Resources/Fonts");
        foreach (var family in new[] { "PlayfairDisplay", "CourierPrime", "VT323", "Archivo", "RussoOne", "Exo2" })
            Check(File.Exists(Path.Combine(fontDir, $"OFL-{family}.txt")), $"licence OFL-{family}.txt is in Resources/Fonts");
    }

    /// <summary>Choosing an era must not stall: the 960x540 backdrops are painted per pixel, so a painter may not parse
    /// hex colours inside its loop, and the era picker loads the era's data without switching to (and painting) its look.</summary>
    static void NoHitchOnEraChoice(string gameDir)
    {
        var art = File.ReadAllText(Path.Combine(gameDir, "Art.cs"));
        foreach (var painter in new[] { "Shelf", "Halftone", "Stripes" })
        {
            var m = System.Text.RegularExpressions.Regex.Match(art, @"static Color " + painter + @"\([^)]*\)\s*\{(?<body>(?:[^{}]|\{[^{}]*\})*)\}");
            Check(m.Success, $"Art has the {painter} painter");
            if (m.Success) Check(!m.Groups["body"].Value.Contains("Ui.Hex("), $"the {painter} painter parses hex colours for every pixel");
        }
        var picker = File.ReadAllText(Path.Combine(gameDir, "EraPickerScreen.cs"));
        Check(!picker.Contains("App.UseEra("), "the era picker switches to the chosen era's whole look just to read its data");
    }

    /// <summary>The trophy cabinet's shelves are the same near-black board in every theme, so text drawn on them
    /// uses the cabinet's own light colours, not the theme's (dark on the Golden Age, which would vanish).</summary>
    static void CabinetReadsOnItsShelves(string file)
    {
        const string board = "#07100B";
        var src = File.ReadAllText(file);
        Check(src.Contains($"Ui.Hex(\"{board}\")"), $"the cabinet backboard is still {board}");
        foreach (var (name, hex, min) in new[] { ("ShelfText", Palette.Chalk, 4.5), ("ShelfMuted", Palette.ChalkDim, 4.5), ("ShelfAccent", Palette.Signal, 3.0) })
        {
            Check(src.Contains(name), $"cabinet defines {name}");
            double c = ColourMath.Contrast(hex, board);
            Check(c >= min, $"cabinet {name} on the backboard contrast {c:0.00} < {min}");
        }
        // The empty-cabinet panel and everything from Shelf() on draws on the board.
        int shelf = src.IndexOf("void Shelf(", StringComparison.Ordinal);
        Check(shelf > 0, "cabinet has a Shelf method");
        var onBoard = src.Split('\n').Where(l => l.Contains("empty.transform")).ToList();
        if (shelf > 0) onBoard.AddRange(src.Substring(shelf).Split('\n'));
        foreach (var line in onBoard)
            foreach (var token in new[] { "Ui.Text", "Ui.Muted", "Ui.Accent" })
                Check(!System.Text.RegularExpressions.Regex.IsMatch(line, System.Text.RegularExpressions.Regex.Escape(token) + @"\b"),
                    $"cabinet text on the shelves uses the theme's {token}: {line.Trim()}");
    }

    /// <summary>Screens take their colours from the theme: a fixed light-on-dark colour vanishes on the Golden Age's cream.
    /// Ui, Art and Sfx define the theme's look; the trophy cabinet's wooden shelves stay the same in every theme.</summary>
    static void NoHardCodedWhite(string gameDir)
    {
        var exempt = new HashSet<string> { "Ui.cs", "Art.cs", "Sfx.cs", "TrophyCabinetScreen.cs" };
        foreach (var file in Directory.GetFiles(gameDir, "*.cs"))
        {
            if (exempt.Contains(Path.GetFileName(file))) continue;
            var lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Replace(" ", "");
                if (line.Contains("newColor(1,1,1") || line.Contains("newColor(1f,1f,1f") || line.Contains("Palette."))
                    Check(false, $"{Path.GetFileName(file)}:{i + 1} hard-codes a colour instead of using the theme: {lines[i].Trim()}");
            }
        }
    }

    /// <summary>Every theme's sounds are real clips: not empty or silent, never clipping, not too long, the same every
    /// time, and each set sounds different from the others.</summary>
    /// <summary>The match sounds come often and on top of the radio, so none may be shrill or start with a crack:
    /// whistles sit at 2.2 kHz or lower, and goals, whistles and fanfares take at least 20 ms to reach half their peak.</summary>
    static void MatchSoundsAreSoft()
    {
        const int sr = 44100;
        foreach (var set in ThemeSounds.Sets)
            foreach (var kind in new[] { ThemeSound.Whistle, ThemeSound.FullTime, ThemeSound.Goal, ThemeSound.Fanfare })
            {
                var d = ThemeSounds.Make(set, kind, 0, sr);
                if (d == null) continue;
                float peak = d.Max(Math.Abs);
                int half = Array.FindIndex(d, x => Math.Abs(x) >= peak * 0.5f);
                Check(half >= sr * 0.02, $"{set} {kind} reaches half its peak after {half * 1000.0 / sr:0.0} ms (needs 20 ms)");
                if (kind == ThemeSound.Whistle || kind == ThemeSound.FullTime)
                {
                    int crossings = 0, n = Math.Min(d.Length, sr / 4);
                    for (int i = 1; i < n; i++) if ((d[i - 1] < 0) != (d[i] < 0)) crossings++;
                    double hz = crossings / 2.0 / (n / (double)sr);
                    Check(hz <= 2200, $"{set} {kind} whistles at about {hz:0} Hz (2200 at most)");
                }
            }
    }

    static void SoundSets()
    {
        const int sr = 44100;
        var sets = new[] { "programme", "typewriter", "synth", "digital" };
        Check(sets.SequenceEqual(ThemeSounds.Sets), "the sound sets are programme, typewriter, synth and digital");
        foreach (var t in Themes.All)
            Check(t.soundSet == "floodlit" || ThemeSounds.Sets.Contains(t.soundSet), $"{t.id}: sound set {t.soundSet} exists");
        foreach (var set in sets)
        {
            Check(ThemeSounds.Make(set, ThemeSound.Click, 0, sr) != null && ThemeSounds.Make(set, ThemeSound.Confirm, 0, sr) != null,
                $"{set} has its own Click and Confirm");
            foreach (ThemeSound kind in Enum.GetValues(typeof(ThemeSound)))
                for (int v = 0; v < 3; v++)
                {
                    var a = ThemeSounds.Make(set, kind, v, sr);
                    if (a == null) continue;
                    string what = $"{set} {kind} #{v}";
                    Check(a.Length > 0 && a.Length <= ThemeSounds.MaxSeconds(kind) * sr, $"{what}: {a.Length} samples, at most {ThemeSounds.MaxSeconds(kind)}s");
                    Check(a.All(x => !float.IsNaN(x) && !float.IsInfinity(x)), $"{what}: every sample is a number");
                    float peak = a.Length == 0 ? 0 : a.Max(x => Math.Abs(x));
                    Check(peak >= 0.05f && peak <= 1f, $"{what}: peak {peak:0.000} between 0.05 and 1");
                    Check(a.SequenceEqual(ThemeSounds.Make(set, kind, v, sr)), $"{what}: the same every time");
                }
        }
        foreach (ThemeSound kind in Enum.GetValues(typeof(ThemeSound)))
            for (int i = 0; i < sets.Length; i++)
                for (int j = i + 1; j < sets.Length; j++)
                {
                    var a = ThemeSounds.Make(sets[i], kind, 0, sr);
                    var b = ThemeSounds.Make(sets[j], kind, 0, sr);
                    if (a == null || b == null) continue;
                    int n = Math.Min(a.Length, b.Length);
                    double sum = 0;
                    for (int k = 0; k < n; k++) sum += (a[k] - b[k]) * (a[k] - b[k]);
                    double rms = Math.Sqrt(sum / Math.Max(1, n));
                    Check(rms > 0.02, $"{kind}: {sets[i]} and {sets[j]} sound different (RMS difference {rms:0.000})");
                }
    }
}

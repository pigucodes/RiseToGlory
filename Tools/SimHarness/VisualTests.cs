using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using RiseToGlory.Core;

/// <summary>Headless checks for the visual system: palette contrast and kit-stripe visibility.</summary>
static class VisualTests
{
    static int failures;

    public static int Run(string dataDir)
    {
        failures = 0;
        PaletteContrast();
        ContrastKnownValues();
        StripeColourStaysVisible(dataDir);
        StatColoursNeverUseSignal();
        Console.WriteLine(failures == 0 ? "VisualTests: all passed" : $"VisualTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static void AtLeast(string a, string b, double min, string name)
    {
        double c = ColourMath.Contrast(a, b);
        Check(c >= min, $"{name}: contrast {c:0.00} < {min}");
    }

    static void PaletteContrast()
    {
        AtLeast(Palette.Chalk, Palette.Night, 12, "Chalk on Night");
        AtLeast(Palette.ChalkDim, Palette.Night, 4.5, "ChalkDim on Night");
        AtLeast(Palette.Signal, Palette.Night, 9, "Signal on Night");
        AtLeast(Palette.SignalInk, Palette.Signal, 7, "SignalInk on Signal");
        AtLeast(Palette.Card, Palette.Night, 4.5, "Card on Night");
        AtLeast(Palette.Grass, Palette.Night, 4.5, "Grass on Night");
    }

    static void ContrastKnownValues()
    {
        Check(Math.Abs(ColourMath.Contrast("#000000", "#FFFFFF") - 21) < 0.01, "black/white should be 21");
        Check(Math.Abs(ColourMath.Contrast("#777777", "#777777") - 1) < 0.01, "same colour should be 1");
    }

    // The signal yellow means "actionable / yours"; attribute tiers must never borrow it.
    static void StatColoursNeverUseSignal()
    {
        for (int v = 1; v <= 99; v++)
        {
            var c = Palette.StatColour(v);
            Check(!string.Equals(c, Palette.Signal, StringComparison.OrdinalIgnoreCase), $"stat {v} uses the signal colour");
            Check(ColourMath.Contrast(c, Palette.Night) >= 4.5, $"stat {v} colour {c} unreadable on Night");
        }
    }

    static void StripeColourStaysVisible(string dataDir)
    {
        Check(ColourMath.StripeColour("#241F20", "#FFFFFF") == "#FFFFFF", "black primary should fall back to white secondary");
        Check(ColourMath.StripeColour("#DA291C", "#FBE122") == "#DA291C", "visible primary should be kept");
        var dark = ColourMath.StripeColour("#000000", "#111111");
        Check(ColourMath.Contrast(dark, Palette.Night) >= 3.0, $"both-dark kit should be lightened, got {dark}");

        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
        foreach (var file in Directory.GetFiles(Path.Combine(dataDir, "Leagues"), "*.json"))
        {
            var league = JsonSerializer.Deserialize<LeagueFile>(File.ReadAllText(file), opts);
            foreach (var c in league.clubs)
            {
                var s = ColourMath.StripeColour(c.primaryColour, c.secondaryColour);
                Check(ColourMath.Contrast(s, Palette.Night) >= 3.0, $"{c.id} stripe {s} not visible");
            }
        }
    }
}

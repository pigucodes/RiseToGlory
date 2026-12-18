using System;
using System.Collections.Generic;

namespace RiseToGlory.Core
{
    /// <summary>
    /// One mode's or era's look and sound: colours, typefaces, shapes, background and sound set.
    /// The game's UI reads the current theme; Floodlit is the modern game, exactly as it was before themes.
    /// </summary>
    [Serializable]
    public class ThemeDef
    {
        public string id, name;

        // Colours, #RRGGBB
        public string bg, bg2;   // background; bg2 is a gradient end (empty = flat)
        public string panel, panel2, track;
        public string text, muted;
        public string accent, accentInk;   // actionable things and the player's own highlights, and text on them
        public string edge;                // panel and button borders
        public string good, bad, warn;
        public string ghost;               // secondary button fill
        public string[] statTiers;         // attribute colours for 80+, 70+, 60+, 50+ and below

        // Typefaces: file names in Resources/Fonts, without the extension
        public string displayFont, displayBoldFont, bodyFont, bodyBoldFont;
        public bool displayUpper;          // headings and buttons in capitals
        public float displaySpacing;
        public float displayScale = 1f;   // display text size relative to Barlow Condensed (pixel fonts draw small)

        public string shape;     // cut | programme | pixel | gloss
        public string texture;   // pitch | shelf | halftone | scanlines | stripes
        public string soundSet;  // floodlit | programme | typewriter | synth | digital

        public string StatColour(int v) =>
            v >= 80 ? statTiers[0] : v >= 70 ? statTiers[1] : v >= 60 ? statTiers[2] : v >= 50 ? statTiers[3] : statTiers[4];
    }

    public static class Themes
    {
        public static readonly ThemeDef Floodlit = new ThemeDef
        {
            id = "floodlit", name = "Floodlit",
            bg = Palette.Night, bg2 = "", panel = Palette.Panel, panel2 = Palette.Panel2, track = Palette.Track,
            text = Palette.Chalk, muted = Palette.ChalkDim, accent = Palette.Signal, accentInk = Palette.SignalInk, edge = Palette.Chalk,
            good = Palette.Grass, bad = Palette.Card, warn = Palette.Amber, ghost = Palette.Ghost,
            statTiers = new[] { Palette.StatColour(80), Palette.StatColour(70), Palette.StatColour(60), Palette.StatColour(50), Palette.StatColour(1) },
            displayFont = "BarlowCondensed-SemiBold", displayBoldFont = "BarlowCondensed-Bold", bodyFont = "Barlow-Regular", bodyBoldFont = "Barlow-Medium",
            displayUpper = true, displaySpacing = 1.5f,
            shape = "cut", texture = "pitch", soundSet = "floodlit",
        };

        /// <summary>The Classics menu: a shelf of old matchday programmes.</summary>
        public static readonly ThemeDef ClassicsMenu = new ThemeDef
        {
            id = "classics-menu", name = "Classics",
            bg = "#22140B", bg2 = "#4A2F1C", panel = "#2E1C10", panel2 = "#3A2515", track = "#4A3020",
            text = "#F1E4C8", muted = "#C2AE8A", accent = "#C9A24A", accentInk = "#22140B", edge = "#C9A24A",
            good = "#9FD08A", bad = "#F08A70", warn = "#E8B85A", ghost = "#3A2515",
            statTiers = new[] { "#9FD08A", "#C8DC9A", "#E6DCB4", "#E8B85A", "#F08A70" },
            displayFont = "PlayfairDisplay-Black", displayBoldFont = "PlayfairDisplay-Black", bodyFont = "CourierPrime-Regular", bodyBoldFont = "CourierPrime-Bold",
            displayUpper = false, displaySpacing = 0.5f,
            shape = "programme", texture = "shelf", soundSet = "programme",
        };

        /// <summary>1958: a matchday programme and the newspaper.</summary>
        public static readonly ThemeDef GoldenAge = new ThemeDef
        {
            id = "golden-age", name = "The Golden Age",
            bg = "#EDE2C6", bg2 = "", panel = "#F5EDD8", panel2 = "#E6D9B8", track = "#D8C9A3",
            text = "#2A1E14", muted = "#5E4E3A", accent = "#A8322A", accentInk = "#F8F0DC", edge = "#2A1E14",
            good = "#2F5D2A", bad = "#7A1F12", warn = "#7A4E00", ghost = "#EFE5CC",
            statTiers = new[] { "#1F4F1B", "#3D6B2A", "#4F4F22", "#7A4E00", "#7A1F12" },
            displayFont = "PlayfairDisplay-Black", displayBoldFont = "PlayfairDisplay-Black", bodyFont = "CourierPrime-Regular", bodyBoldFont = "CourierPrime-Bold",
            displayUpper = false, displaySpacing = 0.5f,
            shape = "programme", texture = "halftone", soundSet = "typewriter",
        };

        /// <summary>1978: 1980s TV graphics and teletext.</summary>
        public static readonly ThemeDef MaradonaEra = new ThemeDef
        {
            id = "maradona-era", name = "The Maradona Era",
            bg = "#001466", bg2 = "", panel = "#0024A8", panel2 = "#00187A", track = "#000E4A",
            text = "#FFFFFF", muted = "#9FC3FF", accent = "#FFF200", accentInk = "#001466", edge = "#00E5FF",
            good = "#3CFF6E", bad = "#FF7A95", warn = "#FFB000", ghost = "#001466",
            statTiers = new[] { "#3CFF6E", "#B8FF5C", "#E8F0A0", "#FFB000", "#FF7A95" },
            displayFont = "VT323-Regular", displayBoldFont = "VT323-Regular", bodyFont = "Archivo-Regular", bodyBoldFont = "Archivo-SemiBold",
            displayUpper = true, displaySpacing = 2f, displayScale = 1.3f,
            shape = "pixel", texture = "scanlines", soundSet = "synth",
        };

        /// <summary>1996: late-90s satellite TV sport and console menus.</summary>
        public static readonly ThemeDef SambaStars = new ThemeDef
        {
            id = "samba-stars", name = "Samba Stars",
            bg = "#061A4D", bg2 = "#0B3BA8", panel = "#0E2A6E", panel2 = "#16388C", track = "#061A4D",
            text = "#FFFFFF", muted = "#A9BFE8", accent = "#FFE600", accentInk = "#061A4D", edge = "#C9D3E0",
            good = "#9BFF6A", bad = "#FF7A88", warn = "#FFB347", ghost = "#1A49C0",
            statTiers = new[] { "#9BFF6A", "#D0FF8A", "#E6EBC0", "#FFB347", "#FF7A88" },
            displayFont = "RussoOne-Regular", displayBoldFont = "RussoOne-Regular", bodyFont = "Exo2-Italic", bodyBoldFont = "Exo2-SemiBoldItalic",
            displayUpper = true, displaySpacing = 1f,
            shape = "gloss", texture = "stripes", soundSet = "digital",
        };

        public static readonly List<ThemeDef> All = new List<ThemeDef> { Floodlit, ClassicsMenu, GoldenAge, MaradonaEra, SambaStars };

        /// <summary>A theme by id; an unknown id is Floodlit.</summary>
        public static ThemeDef Get(string id) => All.Find(t => t.id == id) ?? Floodlit;

        /// <summary>The theme for a career's era: none (the modern game) or an unknown era is Floodlit.</summary>
        public static ThemeDef For(string eraId) => string.IsNullOrEmpty(eraId) ? Floodlit : Get(eraId);
    }
}

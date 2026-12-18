using System.Collections.Generic;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RiseToGlory.Game
{
    /// <summary>
    /// The current theme's typefaces (all SIL OFL, in Resources/Fonts), turned into dynamic TMP font assets when first
    /// used so no editor setup is needed. Floodlit uses Barlow and Barlow Condensed. A face that fails to load falls back
    /// to the Barlow face in the same role, and Barlow fills in any glyph a theme's face lacks; if Barlow itself fails,
    /// labels keep TMP's default font.
    /// </summary>
    public static class Fonts
    {
        public static TMP_FontAsset Body;        // Barlow Regular: body text
        public static TMP_FontAsset BodyMedium;  // Barlow Medium: bold body text
        public static TMP_FontAsset Display;     // Barlow Condensed SemiBold: headings, buttons, numbers
        public static TMP_FontAsset DisplayBold; // Barlow Condensed Bold: scores, big ratings

        static readonly Dictionary<string, TMP_FontAsset> made = new Dictionary<string, TMP_FontAsset>();

        public static void Load() => Use(Themes.Floodlit);

        /// <summary>Switch every face to <paramref name="t"/>'s.</summary>
        public static void Use(ThemeDef t)
        {
            var f = Themes.Floodlit;
            t ??= f;
            var barlowBody = Get(f.bodyFont, null);
            var barlowMedium = Get(f.bodyBoldFont, null) ?? barlowBody;
            var barlowDisplay = Get(f.displayFont, null);
            var barlowBold = Get(f.displayBoldFont, null) ?? barlowDisplay;
            Body = Get(t.bodyFont, barlowBody) ?? barlowBody;
            BodyMedium = Get(t.bodyBoldFont, barlowMedium) ?? barlowMedium ?? Body;
            Display = Get(t.displayFont, barlowDisplay) ?? barlowDisplay;
            DisplayBold = Get(t.displayBoldFont, barlowBold) ?? barlowBold ?? Display;
        }

        /// <summary>A theme's display face without switching to it (the era picker draws each era's card in its own face).</summary>
        public static TMP_FontAsset DisplayFor(ThemeDef t) => Get(t.displayFont, Get(Themes.Floodlit.displayFont, null)) ?? Display;

        /// <summary>A theme's body face without switching to it.</summary>
        public static TMP_FontAsset BodyFor(ThemeDef t) => Get(t.bodyFont, Get(Themes.Floodlit.bodyFont, null)) ?? Body;

        /// <summary>The font asset for a file, made once; <paramref name="glyphFallback"/> supplies glyphs it lacks.</summary>
        static TMP_FontAsset Get(string file, TMP_FontAsset glyphFallback)
        {
            if (string.IsNullOrEmpty(file)) return null;
            if (made.TryGetValue(file, out var asset)) return asset;
            asset = Make(file, glyphFallback);
            made[file] = asset;   // a failed face is remembered as null and not retried
            return asset;
        }

        static TMP_FontAsset Make(string file, TMP_FontAsset glyphFallback)
        {
            try
            {
                var font = Resources.Load<Font>("Fonts/" + file);
                if (font == null) { Debug.LogWarning($"Font {file} not found in Resources/Fonts; using the default font."); return null; }
                var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
                if (asset == null) return null;
                asset.name = file;
                asset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                if (glyphFallback != null && glyphFallback != asset) asset.fallbackFontAssetTable.Add(glyphFallback);
                TMP_FontAsset fallback = null;
                try { fallback = TMP_Settings.defaultFontAsset; } catch { }
                if (fallback != null) asset.fallbackFontAssetTable.Add(fallback);
                return asset;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Font {file} failed to load ({e.Message}); using the default font.");
                return null;
            }
        }
    }
}

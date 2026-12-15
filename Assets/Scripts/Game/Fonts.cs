using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RiseToGlory.Game
{
    /// <summary>
    /// The game's typefaces (Barlow and Barlow Condensed, SIL OFL), turned into dynamic TMP font assets at start-up
    /// so no editor setup is needed. Any face that fails to load stays null and labels keep TMP's default font.
    /// </summary>
    public static class Fonts
    {
        public static TMP_FontAsset Body;        // Barlow Regular: body text
        public static TMP_FontAsset BodyMedium;  // Barlow Medium: bold body text
        public static TMP_FontAsset Display;     // Barlow Condensed SemiBold: headings, buttons, numbers
        public static TMP_FontAsset DisplayBold; // Barlow Condensed Bold: scores, big ratings

        public static void Load()
        {
            Body = Make("Barlow-Regular");
            BodyMedium = Make("Barlow-Medium") ?? Body;
            Display = Make("BarlowCondensed-SemiBold");
            DisplayBold = Make("BarlowCondensed-Bold") ?? Display;
        }

        static TMP_FontAsset Make(string file)
        {
            try
            {
                var font = Resources.Load<Font>("Fonts/" + file);
                if (font == null) { Debug.LogWarning($"Font {file} not found in Resources/Fonts; using the default font."); return null; }
                var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
                if (asset == null) return null;
                asset.name = file;
                TMP_FontAsset fallback = null;
                try { fallback = TMP_Settings.defaultFontAsset; } catch { }
                if (fallback != null)
                {
                    asset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                    asset.fallbackFontAssetTable.Add(fallback);
                }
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

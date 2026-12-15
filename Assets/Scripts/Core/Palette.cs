using System;
using System.Globalization;

namespace RiseToGlory.Core
{
    /// <summary>"Floodlit matchday" colours: a night pitch, chalk lines and one floodlight signal colour.</summary>
    public static class Palette
    {
        public const string Night = "#0B1410";      // background: pitch at night
        public const string Panel = "#101C16";
        public const string Panel2 = "#15241C";
        public const string Track = "#1E3127";      // empty meter / bar track
        public const string Chalk = "#EEF1EA";      // main text, lines
        public const string ChalkDim = "#93A39A";   // secondary text
        public const string Signal = "#F2D64B";     // floodlight yellow: actionable things and the player's own highlights
        public const string SignalInk = "#14140C";  // text on the signal colour
        public const string Grass = "#5DBB63";      // good
        public const string Card = "#E5484D";       // bad
        public const string Amber = "#E8A33D";      // warning
        public const string Ghost = "#17271F";      // secondary button fill

        /// <summary>Attribute colour tiers. Deliberately never the signal colour, which is kept for actions.</summary>
        public static string StatColour(int v) =>
            v >= 80 ? Grass : v >= 70 ? "#A6D96A" : v >= 60 ? "#C9CFA0" : v >= 50 ? Amber : Card;
    }

    /// <summary>Colour maths that doesn't need the engine, so it can be tested headlessly.</summary>
    public static class ColourMath
    {
        /// <summary>WCAG contrast ratio between two #RRGGBB colours (1 to 21).</summary>
        public static double Contrast(string hexA, string hexB)
        {
            double a = Luminance(hexA), b = Luminance(hexB);
            double hi = Math.Max(a, b), lo = Math.Min(a, b);
            return (hi + 0.05) / (lo + 0.05);
        }

        /// <summary>A kit-stripe colour that stays visible (contrast 3+) on the background:
        /// the primary colour, else the secondary, else the primary lightened (or darkened on a light background).</summary>
        public static string StripeColour(string primary, string secondary, string background = Palette.Night)
        {
            const double min = 3.0;
            if (Valid(primary) && Contrast(primary, background) >= min) return Normalise(primary);
            if (Valid(secondary) && Contrast(secondary, background) >= min) return Normalise(secondary);

            var (r, g, b) = Parse(Valid(primary) ? primary : "#808080");
            bool lighten = Luminance(background) < 0.5;
            string best = Normalise(Valid(primary) ? primary : "#808080");
            for (int step = 1; step <= 10; step++)
            {
                double t = step / 10.0;
                double target = lighten ? 255 : 0;
                best = ToHex(r + (target - r) * t, g + (target - g) * t, b + (target - b) * t);
                if (Contrast(best, background) >= min) break;
            }
            return best;
        }

        static bool Valid(string hex) => !string.IsNullOrEmpty(hex) && hex.Length == 7 && hex[0] == '#';

        static string Normalise(string hex) => hex.ToUpperInvariant();

        static (double r, double g, double b) Parse(string hex)
        {
            int v = int.Parse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return ((v >> 16) & 255, (v >> 8) & 255, v & 255);
        }

        static string ToHex(double r, double g, double b)
        {
            int R = (int)Math.Round(Math.Max(0, Math.Min(255, r)));
            int G = (int)Math.Round(Math.Max(0, Math.Min(255, g)));
            int B = (int)Math.Round(Math.Max(0, Math.Min(255, b)));
            return $"#{R:X2}{G:X2}{B:X2}";
        }

        static double Luminance(string hex)
        {
            var (r, g, b) = Parse(hex);
            return 0.2126 * Channel(r) + 0.7152 * Channel(g) + 0.0722 * Channel(b);
        }

        static double Channel(double c)
        {
            c /= 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }
}

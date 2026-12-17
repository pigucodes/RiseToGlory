using System;

namespace RiseToGlory.Core
{
    /// <summary>Draws a flat 2D head-and-shoulders portrait from a <see cref="PlayerLook"/>, in the club's shirt.
    /// Pure maths, no engine: returns RGBA bytes, top row first.</summary>
    public static class PortraitPainter
    {
        struct Rgb { public double r, g, b; public Rgb(double r, double g, double b) { this.r = r; this.g = g; this.b = b; } }

        public static (byte r, byte g, byte b) ParseHex(string hex)
        {
            hex = (hex ?? "").TrimStart('#');
            if (hex.Length < 6) return (128, 128, 128);
            return (Convert.ToByte(hex.Substring(0, 2), 16), Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16));
        }

        static Rgb Col(string hex) { var c = ParseHex(hex); return new Rgb(c.r, c.g, c.b); }
        static Rgb Mix(Rgb a, Rgb b, double t) => new Rgb(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
        static Rgb Shade(Rgb a, double f) => new Rgb(a.r * f, a.g * f, a.b * f);

        static bool Ellipse(double u, double v, double cx, double cy, double rx, double ry)
        {
            double x = (u - cx) / rx, y = (v - cy) / ry;
            return x * x + y * y <= 1;
        }

        // Face geometry (unit square, y down)
        const double HeadX = 0.5, HeadY = 0.44, HeadRx = 0.17, HeadRy = 0.21;

        public static byte[] Paint(PlayerLook look, string shirtHex, string trimHex, int size)
        {
            look = (look ?? new PlayerLook()).Clamped();
            var skin = Col(PlayerLook.SkinTones[look.skin]);
            var hair = Col(PlayerLook.HairColours[look.hairColour]);
            var shirt = Col(shirtHex);
            var trim = Col(trimHex);
            // A trim that matches the shirt would vanish: fall back to white or black.
            if (Math.Abs(trim.r - shirt.r) + Math.Abs(trim.g - shirt.g) + Math.Abs(trim.b - shirt.b) < 60)
                trim = shirt.r + shirt.g + shirt.b > 380 ? new Rgb(20, 20, 20) : new Rgb(245, 245, 245);
            string style = PlayerLook.HairStyles[look.hairStyle];
            string facial = PlayerLook.FacialHair[look.facialHair];

            var img = new byte[size * size * 4];
            double[] offs = { 0.25, 0.75 };
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                double r = 0, g = 0, b = 0, a = 0;
                foreach (var oy in offs)
                foreach (var ox in offs)
                {
                    if (!Sample((px + ox) / size, (py + oy) / size, skin, hair, shirt, trim, style, facial, out var c)) continue;
                    r += c.r; g += c.g; b += c.b; a += 1;
                }
                int i = (py * size + px) * 4;
                if (a > 0)
                {
                    img[i] = (byte)Math.Round(r / a);
                    img[i + 1] = (byte)Math.Round(g / a);
                    img[i + 2] = (byte)Math.Round(b / a);
                    img[i + 3] = (byte)Math.Round(255 * a / 4);
                }
            }
            return img;
        }

        /// <summary>The colour at one point, front layer first. False = transparent.</summary>
        static bool Sample(double u, double v, Rgb skin, Rgb hair, Rgb shirt, Rgb trim, string style, string facial, out Rgb c)
        {
            bool inHead = Ellipse(u, v, HeadX, HeadY, HeadRx, HeadRy);
            double dx = Math.Abs(u - HeadX);

            if (inHead)
            {
                // Eyes and brows
                foreach (double ex in new[] { HeadX - 0.068, HeadX + 0.068 })
                {
                    if (Ellipse(u, v, ex, 0.458, 0.019, 0.015)) { c = new Rgb(34, 26, 22); return true; }
                    if (Math.Abs(u - ex) < 0.036 && v > 0.415 && v < 0.43 + (Math.Abs(u - ex) < 0.02 ? 0.002 : 0)) { c = Shade(hair, 0.9); return true; }
                }
                // Mouth
                if (dx < 0.042 && v > 0.566 && v < 0.58) { c = Shade(skin, 0.62); return true; }
                // Facial hair
                bool mouthGap = dx < 0.046 && v > 0.562 && v < 0.584;
                if (facial == "Moustache" && dx < 0.062 && v > 0.538 && v < 0.562) { c = hair; return true; }
                if (facial == "Beard" && !mouthGap && (v > 0.535 || (dx > 0.135 && v > 0.45))) { c = hair; return true; }
                if (facial == "Stubble" && !mouthGap && (v > 0.535 || (dx > 0.135 && v > 0.47))) { c = Mix(skin, hair, 0.38); return true; }
            }

            // Hair on top of the head
            if (FrontHair(u, v, style, inHead, out double alpha))
            {
                c = alpha >= 1 ? hair : Mix(skin, hair, alpha);
                return true;
            }

            if (inHead)
            {
                // Nose: a soft shadow
                if (v > 0.47 && v < 0.53 && dx < (v - 0.47) * 0.45 + 0.004) { c = Shade(skin, 0.87); return true; }
                c = skin;
                return true;
            }

            // Ears
            foreach (double ex in new[] { HeadX - HeadRx, HeadX + HeadRx })
                if (Ellipse(u, v, ex, 0.465, 0.034, 0.048)) { c = Shade(skin, 0.93); return true; }

            if (BackHair(u, v, style)) { c = Shade(hair, 0.85); return true; }

            // Shirt with a V-neck and trim
            if (v >= 0.76)
            {
                double hw = Math.Min(0.47, 0.2 + (v - 0.76) * 2.2);
                if (dx <= hw)
                {
                    double d = dx - (0.875 - v) * 0.6;   // V-neck: wide at the collar, closing to a point
                    if (v < 0.875 && d < 0) { c = Shade(skin, 0.82); return true; }
                    if (v < 0.9 && d < 0.032) { c = trim; return true; }
                    // Sleeve seams
                    if (Math.Abs(dx - 0.33) < 0.012 && v > 0.84) { c = Shade(shirt, 0.85); return true; }
                    c = shirt;
                    return true;
                }
            }

            // Neck
            if (dx < 0.068 && v > 0.58 && v < 0.8) { c = Shade(skin, 0.86); return true; }

            c = default;
            return false;
        }

        /// <summary>Hair covering the top of the head. Alpha below 1 = short hair the skin shows through.</summary>
        static bool FrontHair(double u, double v, string style, bool inHead, out double alpha)
        {
            alpha = 1;
            double dx = Math.Abs(u - HeadX);
            bool cap = Ellipse(u, v, HeadX, HeadY - 0.012, HeadRx + 0.014, HeadRy + 0.018);
            bool sideburn = dx > 0.148 && v < 0.47;
            switch (style)
            {
                case "Buzz":
                    alpha = 0.62;
                    return inHead && (v < 0.315 || (sideburn && v < 0.44));
                case "Short":
                    return cap && (v < 0.322 || (sideburn && v < 0.45));
                case "Side part":
                    // Fringe swept from a parting on the left
                    if (inHead && Math.Abs(u - (HeadX - 0.07)) < 0.006 && v < 0.29) { alpha = 0.35; return true; }
                    return cap && (v < 0.30 + 0.06 * (u - (HeadX - HeadRx)) / (2 * HeadRx) || (sideburn && v < 0.45));
                case "Curly":
                    if (cap && (v < 0.315 || (sideburn && v < 0.45))) return true;
                    for (int k = 0; k <= 8; k++)
                    {
                        double t = Math.PI * (0.06 + 0.88 * k / 8.0);
                        double cx = HeadX + Math.Cos(t) * (HeadRx + 0.005), cy = HeadY - 0.02 - Math.Sin(t) * (HeadRy + 0.005);
                        if (Ellipse(u, v, cx, cy, 0.05, 0.05) && v < 0.43) return true;
                    }
                    return false;
                case "Afro":
                    return inHead && (v < 0.30 || (sideburn && v < 0.44));
                case "Long":
                    return cap && (v < 0.30 + dx * 0.55 || (dx > 0.135 && v < 0.6));
                case "Mohawk":
                    if (Ellipse(u, v, HeadX, 0.285, 0.048, 0.1)) return true;
                    alpha = 0.4;
                    return inHead && v < 0.32;
                default:   // Bald
                    return false;
            }
        }

        /// <summary>Hair behind the head (afro, long hair).</summary>
        static bool BackHair(double u, double v, string style)
        {
            switch (style)
            {
                case "Afro": return Ellipse(u, v, HeadX, 0.35, 0.275, 0.275);
                case "Long": return Math.Abs(u - HeadX) < 0.205 && v > 0.3 && v < 0.7 && Ellipse(u, v, HeadX, 0.45, 0.21, 0.27);
                default: return false;
            }
        }
    }
}

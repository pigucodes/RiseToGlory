using System;

namespace RiseToGlory.Core
{
    /// <summary>Draws a flat, outlined 2D head-and-shoulders portrait from a <see cref="PlayerLook"/>, in the club's shirt.
    /// Shapes are signed distance fields, so every edge is anti-aliased at any size.
    /// Pure maths, no engine: returns RGBA bytes, top row first.</summary>
    public static class PortraitPainter
    {
        struct Rgb
        {
            public double r, g, b;
            public Rgb(double r, double g, double b) { this.r = r; this.g = g; this.b = b; }
        }

        public static (byte r, byte g, byte b) ParseHex(string hex)
        {
            hex = (hex ?? "").TrimStart('#');
            if (hex.Length < 6) return (128, 128, 128);
            return (Convert.ToByte(hex.Substring(0, 2), 16), Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16));
        }

        static Rgb Col(string hex) { var c = ParseHex(hex); return new Rgb(c.r, c.g, c.b); }
        static Rgb Mix(Rgb a, Rgb b, double t) => new Rgb(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
        static Rgb Shade(Rgb a, double f) => new Rgb(Math.Min(255, a.r * f), Math.Min(255, a.g * f), Math.Min(255, a.b * f));
        static Rgb Lift(Rgb a, double t) => Mix(a, new Rgb(255, 245, 230), t);

        static readonly Rgb Ink = new Rgb(16, 22, 19);   // outline colour
        const double Line = 0.0055;                        // outline width (unit square)
        const double Zoom = 0.82;                          // < 1 zooms in

        // ------------------------------------------------------------------ distance functions (negative inside)

        static double Len(double x, double y) => Math.Sqrt(x * x + y * y);
        static double Circle(double u, double v, double cx, double cy, double r) => Len(u - cx, v - cy) - r;

        static double Ellipse(double u, double v, double cx, double cy, double rx, double ry)
        {
            double k = Len((u - cx) / rx, (v - cy) / ry);
            return (k - 1) * Math.Min(rx, ry);
        }

        static double Capsule(double u, double v, double ax, double ay, double bx, double by, double r)
        {
            double px = u - ax, py = v - ay, dx = bx - ax, dy = by - ay;
            double h = Math.Max(0, Math.Min(1, (px * dx + py * dy) / (dx * dx + dy * dy)));
            return Len(px - dx * h, py - dy * h) - r;
        }

        static double RoundBox(double u, double v, double cx, double cy, double hw, double hh, double r)
        {
            double qx = Math.Abs(u - cx) - hw + r, qy = Math.Abs(v - cy) - hh + r;
            return Len(Math.Max(qx, 0), Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - r;
        }

        static double SmoothMin(double a, double b, double k)
        {
            double h = Math.Max(0, Math.Min(1, 0.5 + 0.5 * (b - a) / k));
            return b + (a - b) * h - k * h * (1 - h);
        }

        static double Smooth(double e0, double e1, double x)
        {
            double t = Math.Max(0, Math.Min(1, (x - e0) / (e1 - e0)));
            return t * t * (3 - 2 * t);
        }

        // ------------------------------------------------------------------ painting

        /// <summary>One pixel being composited back to front (premultiplied).</summary>
        struct Px
        {
            public double r, g, b, a;
            public void Over(Rgb c, double cov)
            {
                if (cov <= 0) return;
                r = c.r * cov + r * (1 - cov);
                g = c.g * cov + g * (1 - cov);
                b = c.b * cov + b * (1 - cov);
                a = cov + a * (1 - cov);
            }
        }

        public static byte[] Paint(PlayerLook look, string shirtHex, string trimHex, int size)
        {
            look = (look ?? new PlayerLook()).Clamped();
            var skin = Col(PlayerLook.SkinTones[look.skin]);
            var hair = Col(PlayerLook.HairColours[look.hairColour]);
            var shirt = Col(shirtHex);
            var trim = Col(trimHex);
            // A trim that matches the shirt would vanish: fall back to white or black.
            if (Math.Abs(trim.r - shirt.r) + Math.Abs(trim.g - shirt.g) + Math.Abs(trim.b - shirt.b) < 60)
                trim = shirt.r + shirt.g + shirt.b > 380 ? new Rgb(25, 25, 25) : new Rgb(245, 245, 245);
            var ctx = new Ctx
            {
                skin = skin, hair = hair, shirt = shirt, trim = trim,
                style = PlayerLook.HairStyles[look.hairStyle],
                facial = PlayerLook.FacialHair[look.facialHair],
                aa = Zoom / size,
            };

            var img = new byte[size * size * 4];
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                var p = new Px();
                // Framed close on the face: zoom in around the head
                double u = (px + 0.5) / size, v = (py + 0.5) / size;
                ctx.Draw(ref p, 0.5 + (u - 0.5) * Zoom, 0.43 + (v - 0.43) * Zoom);
                int i = (py * size + px) * 4;
                if (p.a <= 0) continue;
                img[i] = (byte)Math.Round(Math.Min(255, p.r / p.a));
                img[i + 1] = (byte)Math.Round(Math.Min(255, p.g / p.a));
                img[i + 2] = (byte)Math.Round(Math.Min(255, p.b / p.a));
                img[i + 3] = (byte)Math.Round(255 * Math.Min(1, p.a));
            }
            return img;
        }

        class Ctx
        {
            public Rgb skin, hair, shirt, trim;
            public string style, facial;
            public double aa;   // one pixel in unit-square units

            double Cov(double d) => Math.Max(0, Math.Min(1, 0.5 - d / aa));

            /// <summary>A shape with an ink outline: the ring first, then the fill inset by the line width.</summary>
            void Outlined(ref Px p, double d, Rgb fill, double line = Line)
            {
                p.Over(Ink, Cov(d));
                p.Over(fill, Cov(d + line));
            }

            // Head: a rounded cranium blended into a narrower jaw.
            static double Head(double u, double v) =>
                SmoothMin(Ellipse(u, v, 0.5, 0.405, 0.158, 0.178), Ellipse(u, v, 0.5, 0.475, 0.126, 0.13), 0.05);

            public void Draw(ref Px p, double u, double v)
            {
                double dx = Math.Abs(u - 0.5);

                BackHair(ref p, u, v);

                // Neck, with the chin's shadow at the top
                double neck = RoundBox(u, v, 0.5, 0.69, 0.07, 0.13, 0.03);
                var neckCol = Shade(skin, 0.86 - 0.12 * (1 - Smooth(0.58, 0.68, v)) - 0.08 * Smooth(0.7, 0.8, v));
                Outlined(ref p, neck, neckCol);

                // Shirt: rounded shoulders, darker towards the sides, V-neck with a trim band
                double body = Ellipse(u, v, 0.5, 1.0, 0.48, 0.3);
                double vCut = Math.Max(dx - (0.8 - v) * 0.62, v - 0.8);   // V-shaped hole, point at the bottom
                if (v < 0.68) vCut = 1;
                var shirtCol = Shade(shirt, 1 - 0.2 * Smooth(0.18, 0.46, dx));
                Outlined(ref p, Math.Max(body, -vCut), shirtCol);
                double band = Math.Max(Math.Max(body + Line, -(vCut - 0.022)), vCut);   // ring around the V
                p.Over(trim, Cov(band));
                p.Over(Ink, Cov(Math.Abs(vCut - 0.022) - Line * 0.35) * (body < -Line ? 1 : 0) * (v > 0.69 ? 1 : 0));
                // Shoulder seams
                p.Over(Shade(shirt, 0.82), Cov(Math.Abs(dx - 0.31) - 0.004) * Smooth(0.8, 0.84, v) * (body < -Line ? 1 : 0));

                // Ears
                foreach (double ex in new[] { 0.5 - 0.152, 0.5 + 0.152 })
                {
                    double ear = Ellipse(u, v, ex, 0.452, 0.03, 0.046);
                    Outlined(ref p, ear, Shade(skin, 0.94));
                    p.Over(Shade(skin, 0.8), Cov(Ellipse(u, v, ex + (ex < 0.5 ? 0.006 : -0.006), 0.455, 0.012, 0.024)));
                }

                // Head: lit from the upper left
                double head = Head(u, v);
                var face = Shade(skin, 1 - 0.1 * Smooth(0.47, 0.66, u) - 0.05 * Smooth(0.52, 0.62, v));
                Outlined(ref p, head, face);
                if (head < 0)
                {
                    // Cheek warmth and a jaw shadow
                    p.Over(Mix(skin, new Rgb(210, 110, 100), 0.25), 0.35 * Cov(Ellipse(u, v, 0.5 - 0.085, 0.505, 0.032, 0.02)));
                    p.Over(Mix(skin, new Rgb(210, 110, 100), 0.25), 0.35 * Cov(Ellipse(u, v, 0.5 + 0.085, 0.505, 0.032, 0.02)));
                    if (style == "Bald") p.Over(Lift(skin, 0.35), 0.55 * Cov(Ellipse(u, v, 0.45, 0.27, 0.05, 0.022)));
                }

                FacialHair(ref p, u, v, head);
                Features(ref p, u, v);
                FrontHair(ref p, u, v, head);

                if (facial == "Moustache" || facial == "Beard")
                {
                    double tache = Math.Min(Capsule(u, v, 0.468, 0.533, 0.532, 0.533, 0.0095),
                                            Math.Min(Capsule(u, v, 0.468, 0.533, 0.462, 0.543, 0.006), Capsule(u, v, 0.532, 0.533, 0.538, 0.543, 0.006)));
                    p.Over(Shade(hair, 0.92), Cov(tache));
                }
            }

            void Features(ref Px p, double u, double v)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    double ex = 0.5 + side * 0.062;
                    // Eye white, iris, pupil and a catch-light; an upper lid line
                    double white = Ellipse(u, v, ex, 0.452, 0.024, 0.0125);
                    p.Over(new Rgb(244, 240, 233), Cov(white));
                    if (white < 0)
                    {
                        p.Over(new Rgb(70, 48, 34), Cov(Circle(u, v, ex + side * -0.003, 0.452, 0.0105)));
                        p.Over(new Rgb(18, 14, 12), Cov(Circle(u, v, ex + side * -0.003, 0.452, 0.005)));
                        p.Over(new Rgb(255, 255, 255), Cov(Circle(u, v, ex + side * -0.003 - 0.004, 0.448, 0.0025)));
                    }
                    p.Over(Ink, Cov(Capsule(u, v, ex - 0.026, 0.448, ex + 0.026, 0.447, 0.0032) + (v > 0.449 ? 0.004 : 0)));
                    p.Over(Ink, 0.85 * Cov(Math.Abs(white) - 0.0022) * (v < 0.452 ? 1 : 0.35));

                    // Eyebrow, slightly arched
                    var brow = style == "Bald" ? Shade(skin, 0.5) : Shade(hair, 0.85);
                    double b1 = Capsule(u, v, 0.5 + side * 0.034, 0.418, 0.5 + side * 0.065, 0.410, 0.0072);
                    double b2 = Capsule(u, v, 0.5 + side * 0.065, 0.410, 0.5 + side * 0.092, 0.418, 0.0055);
                    p.Over(brow, Cov(Math.Min(b1, b2)));
                }

                // Nose: a shadow down one side and the base
                p.Over(Shade(skin, 0.8), 0.8 * Cov(Capsule(u, v, 0.507, 0.452, 0.516, 0.5, 0.0045)));
                p.Over(Shade(skin, 0.72), Cov(Capsule(u, v, 0.488, 0.509, 0.516, 0.509, 0.0055)));

                // Mouth with a lower-lip highlight
                p.Over(Mix(Shade(skin, 0.55), new Rgb(120, 40, 40), 0.35), Cov(Capsule(u, v, 0.475, 0.548, 0.525, 0.548, 0.0052)));
                p.Over(Lift(skin, 0.18), 0.6 * Cov(Capsule(u, v, 0.485, 0.559, 0.515, 0.559, 0.003)));
            }

            void FacialHair(ref Px p, double u, double v, double head)
            {
                if (facial != "Beard" && facial != "Stubble") return;
                double dx = Math.Abs(u - 0.5);
                double line = 0.51 - 0.03 * Smooth(0.08, 0.14, dx);   // beard line: a little higher towards the ears
                double region = line - v;
                double mouthHole = Capsule(u, v, 0.475, 0.548, 0.525, 0.548, 0.013);
                if (facial == "Stubble")
                {
                    p.Over(Shade(hair, 0.9), 0.4 * Cov(Math.Max(Math.Max(head + Line, region), -mouthHole)));
                    return;
                }
                double grow = head - 0.01;   // a beard sits a little proud of the jaw
                p.Over(Ink, Cov(Math.Max(Math.Max(grow, region + Line), -mouthHole + Line)));
                var beardCol = Shade(hair, 1 - 0.15 * Smooth(0.55, 0.63, v));
                p.Over(beardCol, Cov(Math.Max(Math.Max(grow + Line, region), -mouthHole)));
            }

            /// <summary>Hair over the top of the head. Short styles let the scalp show through.</summary>
            void FrontHair(ref Px p, double u, double v, double head)
            {
                double dx = Math.Abs(u - 0.5);
                double cap = Ellipse(u, v, 0.5, 0.398, 0.171, 0.193);
                double sides = Smooth(0.115, 0.15, dx);
                double d;
                switch (style)
                {
                    case "Buzz":
                    {
                        double hl = 0.3 + sides * 0.13;
                        p.Over(Shade(hair, 0.95), 0.62 * Cov(Math.Max(head + Line, v - hl)));
                        return;
                    }
                    case "Short":
                        d = Math.Max(cap, v - (0.305 + sides * 0.135));
                        break;
                    case "Side part":
                        d = Math.Max(Math.Min(cap, Ellipse(u, v, 0.5, 0.29, 0.175, 0.09)), v - (0.29 + 0.055 * (u - 0.33) / 0.34 + sides * 0.14));
                        break;
                    case "Curly":
                    {
                        d = Math.Max(cap, v - (0.31 + sides * 0.13));
                        for (int k = 0; k <= 9; k++)
                        {
                            double t = Math.PI * (0.02 + 0.96 * k / 9.0);
                            double cx = 0.5 + Math.Cos(t) * 0.158, cy = 0.395 - Math.Sin(t) * 0.18;
                            if (cy < 0.43) d = SmoothMin(d, Circle(u, v, cx, cy, 0.043), 0.012);
                        }
                        break;
                    }
                    case "Afro":
                        d = Math.Max(Ellipse(u, v, 0.5, 0.39, 0.18, 0.2), v - (0.3 + sides * 0.14));
                        break;
                    case "Long":
                        d = Math.Max(cap, v - (0.295 + 0.06 * Smooth(0, 0.12, dx) + Smooth(0.12, 0.155, dx) * 0.3));
                        break;
                    case "Mohawk":
                    {
                        double hl = 0.3 + sides * 0.13;
                        p.Over(Shade(hair, 0.95), 0.4 * Cov(Math.Max(head + Line, v - hl)));
                        d = Math.Max(Ellipse(u, v, 0.5, 0.25, 0.045, 0.1), v - 0.33);
                        break;
                    }
                    default:
                        return;   // Bald
                }

                bool merged = style == "Afro" || style == "Long";   // joins the hair behind: outline only against the face
                if (merged)
                {
                    p.Over(Ink, Cov(d) * (head < 0 ? 1 : 0));
                    p.Over(Shade(hair, 0.82), Cov(d + Line));
                }
                else Outlined(ref p, d, Shade(hair, 1 - 0.12 * Smooth(0.3, 0.42, v)));
                if (d < -Line && !merged)
                {
                    // A soft highlight band and a few strands
                    p.Over(Lift(hair, 0.32), 0.7 * Cov(Ellipse(u, v, 0.45, 0.255, 0.075, 0.018)));
                    if (style == "Side part") p.Over(Shade(hair, 0.6), Cov(Capsule(u, v, 0.43, 0.21, 0.44, 0.29, 0.003)));
                    if (style == "Curly")
                        for (int k = 0; k <= 9; k++)
                        {
                            double t = Math.PI * (0.02 + 0.96 * k / 9.0);
                            double cx = 0.5 + Math.Cos(t) * 0.15, cy = 0.39 - Math.Sin(t) * 0.168;
                            p.Over(Shade(hair, 0.72), Cov(Math.Abs(Circle(u, v, cx, cy, 0.022)) - 0.0028));
                        }
                }
            }

            /// <summary>Hair behind the head: the afro's halo and long hair down to the shoulders.</summary>
            void BackHair(ref Px p, double u, double v)
            {
                double d;
                if (style == "Afro")
                {
                    d = Circle(u, v, 0.5, 0.36, 0.235);
                    for (int k = 0; k < 16; k++)
                    {
                        double t = 2 * Math.PI * k / 16.0;
                        d = SmoothMin(d, Circle(u, v, 0.5 + Math.Cos(t) * 0.235, 0.36 + Math.Sin(t) * 0.235, 0.04), 0.015);
                    }
                    d = Math.Max(d, v - 0.56);
                }
                else if (style == "Long")
                    d = SmoothMin(Ellipse(u, v, 0.5, 0.4, 0.19, 0.2), RoundBox(u, v, 0.5, 0.52, 0.175, 0.12, 0.08), 0.04);
                else return;
                Outlined(ref p, d, Shade(hair, 0.82));
                if (style == "Afro" && d < -Line)
                    for (int k = 0; k < 16; k++)
                    {
                        double t = 2 * Math.PI * (k + 0.5) / 16.0;
                        p.Over(Shade(hair, 0.68), Cov(Math.Abs(Circle(u, v, 0.5 + Math.Cos(t) * 0.19, 0.36 + Math.Sin(t) * 0.19, 0.025)) - 0.003));
                    }
            }
        }
    }
}

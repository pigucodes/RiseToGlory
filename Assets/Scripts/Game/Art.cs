using System.Collections.Generic;
using RiseToGlory.Core;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>
    /// Generated art for the "floodlit matchday" look: broadcast-style angled cuts, chalk pitch markings and a
    /// floodlight glow. Built once in code and cached, so there are no art files to maintain.
    /// </summary>
    public static class Art
    {
        static Sprite cut, cutBoth, glow;
        static readonly Dictionary<long, Sprite> pitchCache = new Dictionary<long, Sprite>();

        /// <summary>A white tab whose right edge is slanted like a broadcast graphic. 9-sliced: use Image.Type.Sliced.</summary>
        public static Sprite Cut() => cut ??= MakeCut(false);

        /// <summary>Like <see cref="Cut"/> but slanted on both sides (a parallelogram), for tags and buttons.</summary>
        public static Sprite CutBoth() => cutBoth ??= MakeCut(true);

        static Sprite MakeCut(bool both, int slant = 18)
        {
            const int h = 64, body = 28;
            int w = body + slant * (both ? 2 : 1);
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                // Edge x positions at this row (sampled at the pixel centre), slanting up and to the right.
                float t = (y + 0.5f) / h;
                float right = w - slant + slant * t;                 // right edge leans right towards the top
                float left = both ? slant * t : 0f;                  // left edge leans right too, keeping a parallelogram
                for (int x = 0; x < w; x++)
                {
                    float cx = x + 0.5f;
                    float a = Mathf.Clamp01(right - cx + 0.5f) * Mathf.Clamp01(cx - left + 0.5f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var border = new Vector4(both ? slant : 2, 0, slant, 0);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>Faint chalk pitch markings (touchlines, halfway line, centre circle, both boxes) on a transparent texture.</summary>
        public static Sprite PitchLines(int w = 1920, int h = 1080, float alpha = 0.05f)
        {
            long key = ((long)w << 32) | (uint)h;
            if (pitchCache.TryGetValue(key, out var s) && s != null) return s;

            // Draw at half resolution; the bilinear filter keeps the lines soft, which suits chalk.
            int tw = w / 2, th = h / 2;
            var tex = NewTex(tw, th);
            var px = new Color32[tw * th];
            var chalk = Ui.Hex(Palette.Chalk);
            byte a = (byte)(alpha * 255);
            var line = new Color32((byte)(chalk.r * 255), (byte)(chalk.g * 255), (byte)(chalk.b * 255), a);

            float m = th * 0.08f;                         // margin around the pitch
            float l = m, r = tw - m, b = m, t = th - m;   // pitch bounds
            float cx = tw / 2f, cy = th / 2f;
            float pitchH = t - b;
            float boxD = (r - l) * 0.13f, boxH = pitchH * 0.58f;
            float sixD = (r - l) * 0.045f, sixH = pitchH * 0.27f;
            float circle = pitchH * 0.17f;

            void Plot(int x, int y) { if (x >= 0 && y >= 0 && x < tw && y < th) px[y * tw + x] = line; }
            void HLine(float x0, float x1, float y) { for (int x = (int)x0; x <= (int)x1; x++) Plot(x, (int)y); }
            void VLine(float x, float y0, float y1) { for (int y = (int)y0; y <= (int)y1; y++) Plot((int)x, y); }
            void Rect(float x0, float y0, float x1, float y1) { HLine(x0, x1, y0); HLine(x0, x1, y1); VLine(x0, y0, y1); VLine(x1, y0, y1); }

            Rect(l, b, r, t);
            VLine(cx, b, t);
            Rect(l, cy - boxH / 2, l + boxD, cy + boxH / 2);
            Rect(r - boxD, cy - boxH / 2, r, cy + boxH / 2);
            Rect(l, cy - sixH / 2, l + sixD, cy + sixH / 2);
            Rect(r - sixD, cy - sixH / 2, r, cy + sixH / 2);
            int steps = Mathf.CeilToInt(circle * 7);
            for (int i = 0; i < steps; i++)
            {
                float ang = i * Mathf.PI * 2 / steps;
                Plot((int)(cx + Mathf.Cos(ang) * circle), (int)(cy + Mathf.Sin(ang) * circle));
            }
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) Plot((int)cx + dx, (int)cy + dy); // centre spot

            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f);
            pitchCache[key] = s;
            return s;
        }

        /// <summary>A soft vertical floodlight glow: white at the top fading to clear. Tint it with Image.color.</summary>
        public static Sprite Glow()
        {
            if (glow != null) return glow;
            const int w = 4, h = 128;
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);          // 0 bottom, 1 top
                byte a = (byte)(Mathf.SmoothStep(0, 1, t) * t * 255);
                for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return glow = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static readonly Dictionary<string, Sprite> portraits = new Dictionary<string, Sprite>();

        /// <summary>The player's 2D portrait in a club's shirt (no club: a plain training top). Cached per look and kit.</summary>
        public static Sprite Portrait(PlayerLook look, ClubData club)
        {
            look = (look ?? new PlayerLook()).Clamped();
            string shirt = club?.primaryColour ?? "#2E5E4E", trim = club?.secondaryColour ?? Palette.Chalk;
            string key = look.Key + shirt + trim;
            if (portraits.TryGetValue(key, out var cached) && cached != null) return cached;

            const int n = 256;
            var rgba = PortraitPainter.Paint(look, shirt, trim, n);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int src = ((n - 1 - y) * n + x) * 4;   // painter is top row first, textures bottom row first
                px[y * n + x] = new Color32(rgba[src], rgba[src + 1], rgba[src + 2], rgba[src + 3]);
            }
            var tex = NewTex(n, n);
            tex.SetPixels32(px);
            tex.Apply();
            if (portraits.Count > 48)   // the look screen makes one per change: don't keep them all
            {
                foreach (var old in portraits.Values) if (old != null) { Object.Destroy(old.texture); Object.Destroy(old); }
                portraits.Clear();
            }
            return portraits[key] = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        // ---------------------------------------------------------------- theme shapes
        // Each theme draws panels, buttons and section tabs in its own shape: "cut" (Floodlit's broadcast slants),
        // "programme" (double-ruled matchday programme), "pixel" (hard 1980s TV-graphic blocks) and "gloss" (rounded,
        // chrome-edged late-90s menus). A shape has a fill sprite, tinted with the fill colour, and a frame sprite on top
        // of it, tinted with the edge colour; black in a frame (drop shadows) stays black. All are white, 9-sliced and
        // cached. For "cut" every sprite is what Floodlit used before themes (null where it used none).

        static readonly Dictionary<string, Sprite> shapes = new Dictionary<string, Sprite>();

        /// <summary>A content panel's fill.</summary>
        public static Sprite Panel(string shape, bool frame = false) => Shape(shape, frame ? "panel-frame" : "panel");
        /// <summary>A secondary button's fill, or its frame.</summary>
        public static Sprite Button(string shape, bool frame = false) => Shape(shape, frame ? "button-frame" : "button");
        /// <summary>A primary button's fill, or its frame.</summary>
        public static Sprite Primary(string shape, bool frame = false) => Shape(shape, frame ? "primary-frame" : "primary");
        /// <summary>A section header's tab.</summary>
        public static Sprite Tab(string shape) => Shape(shape, "tab");

        static Sprite Shape(string shape, string part)
        {
            if (shape == "cut" || string.IsNullOrEmpty(shape))
                return part == "primary" ? CutBoth() : part == "tab" ? Cut() : null;
            string key = shape + "/" + part;
            if (shapes.TryGetValue(key, out var s) && s != null) return s;
            s = MakeShape(shape, part);
            shapes[key] = s;
            return s;
        }

        // Box geometry for one shape part: the body's corner radius, the drop shadow's offset (down and right) and the
        // frame's lines as (inset, width, alpha) bands measured in from the body's edge.
        struct Spec
        {
            public float radius, shadow, shadowAlpha;
            public (float inset, float width, float alpha)[] lines;
            public float topGloss;     // alpha of a white band over the top part of the body (gloss shapes)
            public bool frameOnly;     // the frame sprite (lines, shadow, gloss) rather than the fill
        }

        static Sprite MakeShape(string shape, string part)
        {
            bool frame = part.EndsWith("-frame");
            string kind = frame ? part.Substring(0, part.Length - 6) : part;
            var spec = new Spec { frameOnly = frame };
            switch (shape + "/" + kind)
            {
                case "programme/panel": spec.shadow = 3; spec.shadowAlpha = 0.18f; spec.lines = new[] { (0f, 1f, 1f), (2f, 1f, 1f) }; break;
                case "programme/button": spec.lines = new[] { (0f, 1f, 1f), (1f, 1f, 0.5f) }; break;
                case "programme/primary": spec.lines = new[] { (4f, 1f, 1f), (6f, 1f, 1f) }; break;
                case "programme/tab": return Rules();
                case "pixel/panel": spec.shadow = 8; spec.shadowAlpha = 0.5f; spec.lines = new[] { (0f, 4f, 1f) }; break;
                case "pixel/button": spec.lines = new[] { (0f, 3f, 1f) }; break;
                case "pixel/primary": spec.shadow = 6; spec.shadowAlpha = 0.5f; spec.lines = new[] { (0f, 4f, 1f) }; break;
                case "pixel/tab": return null;
                case "gloss/panel": spec.radius = 14; spec.lines = new[] { (0f, 2f, 1f) }; spec.topGloss = 0.12f; break;
                case "gloss/button": spec.radius = 10; spec.lines = new[] { (0f, 1.5f, 0.9f) }; spec.topGloss = 0.22f; break;
                case "gloss/primary": spec.radius = 14; spec.lines = new[] { (0f, 1.5f, 0.9f) }; spec.topGloss = 0.3f; break;
                case "gloss/tab": return MakeCut(true, 14);
                default: return null;
            }
            if (!frame && spec.radius <= 0 && spec.shadow <= 0) return null;   // a plain square fill needs no sprite
            return MakeBox(spec);
        }

        static Sprite MakeBox(Spec spec)
        {
            float r = spec.radius, sh = spec.shadow;
            int border = Mathf.CeilToInt(Mathf.Max(r, 8) + sh + 2);
            int w = border * 2 + 4, h = w;
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            // Body occupies x in [0, w - sh), y in [sh, h): the shadow shows below and to the right.
            float bx0 = 0, bx1 = w - sh, by0 = sh, by1 = h;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float cx = x + 0.5f, cy = y + 0.5f;
                    float inside = Inside(cx, cy, bx0, by0, bx1, by1, r);               // >0 inside the body, in pixels from its edge
                    float bodyA = Mathf.Clamp01(inside + 0.5f);
                    Color32 col = new Color32(255, 255, 255, 0);
                    if (!spec.frameOnly)
                    {
                        col.a = (byte)(bodyA * 255);
                    }
                    else
                    {
                        float a = 0;
                        foreach (var (inset, width, alpha) in spec.lines)
                            a = Mathf.Max(a, alpha * Mathf.Clamp01(Mathf.Min(inside - inset, inset + width - inside) + 0.5f) * (inside > -0.5f ? 1 : 0));
                        if (spec.topGloss > 0 && inside > 0)
                        {
                            float fromTop = by1 - cy;
                            if (fromTop < border) a = Mathf.Max(a, spec.topGloss * (1 - fromTop / border) * bodyA);
                        }
                        if (a > 0) col.a = (byte)(a * 255);
                        else if (sh > 0 && bodyA < 1)
                        {
                            float shadowIn = Inside(cx, cy, bx0 + sh, by0 - sh, bx1 + sh, by1 - sh, r);
                            float sa = Mathf.Clamp01(shadowIn + 0.5f) * (1 - bodyA) * spec.shadowAlpha;
                            col = new Color32(0, 0, 0, (byte)(sa * 255));
                        }
                    }
                    px[y * w + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var b = new Vector4(border, border, border, border);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b);
        }

        /// <summary>Signed distance inside a rounded rectangle, in pixels (negative outside).</summary>
        static float Inside(float x, float y, float x0, float y0, float x1, float y1, float radius)
        {
            float dx = Mathf.Min(x - x0, x1 - x), dy = Mathf.Min(y - y0, y1 - y);
            if (radius <= 0 || dx >= radius || dy >= radius) return Mathf.Min(dx, dy);
            float qx = radius - dx, qy = radius - dy;
            return radius - Mathf.Sqrt(qx * qx + qy * qy);
        }

        /// <summary>A rule along the top and bottom with a clear middle: a programme's section heading.</summary>
        static Sprite Rules()
        {
            const int w = 8, h = 16;
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                byte a = (byte)(y < 2 || y >= h - 2 ? 255 : 0);
                for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(2, 3, 2, 3));
        }

        // ---------------------------------------------------------------- theme backgrounds

        static readonly Dictionary<string, Sprite> backgrounds = new Dictionary<string, Sprite>();
        static Sprite scanlines;

        /// <summary>
        /// The full-screen backdrop drawn over the theme's background colour: Floodlit's pitch markings, the Classics
        /// shelf's warm vignette, the Golden Age's halftone newsprint, Samba Stars' stripes and lens flare. Null for a
        /// plain background (the Maradona Era, whose scanlines go over everything: see <see cref="Overlay"/>).
        /// Carries its own colours: draw it untinted (white).
        /// </summary>
        public static Sprite Background(ThemeDef t)
        {
            if (t == null || t.texture == "pitch") return PitchLines();
            if (backgrounds.TryGetValue(t.id, out var s) && s != null) return s;
            s = t.texture switch
            {
                "shelf" => Painted(t, Shelf),
                "halftone" => Painted(t, Halftone),
                "stripes" => Painted(t, Stripes),
                _ => null,
            };
            backgrounds[t.id] = s;
            return s;
        }

        /// <summary>A layer drawn over every screen: the Maradona Era's TV scanlines; null for every other theme.
        /// A small repeating sprite: use Image.Type.Tiled.</summary>
        public static Sprite Overlay(ThemeDef t)
        {
            if (t == null || t.texture != "scanlines") return null;
            if (scanlines != null) return scanlines;
            const int w = 4, h = 4;
            var tex = NewTex(w, h);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(0, 0, 0, (byte)(y < 2 ? 56 : 0));   // 2px dark line every 4px, 22% black
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return scanlines = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // Paint a backdrop at half resolution (the bilinear filter softens it), pixel by pixel: u, v run 0..1 from the
        // bottom left; f returns the colour.
        static Sprite Painted(ThemeDef t, System.Func<Paint, int, int, int, int, Color> f)
        {
            const int w = 960, h = 540;
            var paint = new Paint { bg = Ui.Hex(t.bg), bg2 = Ui.Hex(t.bg2), text = Ui.Hex(t.text) };   // parsed once, not per pixel
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f(paint, x, y, w, h);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>The theme colours a backdrop painter needs, already parsed.</summary>
        struct Paint { public Color bg, bg2, text; }

        static readonly Color AgedPaper = Ui.Hex("#8A6A3A");

        static float Radial(float x, float y, float cx, float cy, float radius)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy) / radius);
        }

        // The Classics shelf: a warm glow from the top centre (bg2) fading to the dark wood (bg).
        static Color Shelf(Paint t, int x, int y, int w, int h)
        {
            float g = Radial(x, y, w * 0.5f, h * 1.05f, w * 0.75f);
            return Color.Lerp(t.bg, t.bg2, g * g);
        }

        // Golden Age newsprint: 10% ink dots on a grid, a light patch top left, a brown, aged patch bottom right.
        static Color Halftone(Paint t, int x, int y, int w, int h)
        {
            var paper = t.bg;
            var ink = t.text;
            float light = Radial(x, y, w * 0.18f, h * 0.85f, w * 0.45f) * 0.35f;
            float aged = Radial(x, y, w * 0.9f, h * 0.08f, w * 0.5f) * 0.10f;
            var col = Color.Lerp(paper, Color.white, light);
            col = Color.Lerp(col, AgedPaper, aged);
            if (x % 3 == 0 && y % 3 == 0) col = Color.Lerp(col, ink, 0.10f);
            col.a = 1;
            return col;
        }

        // Samba Stars: a vertical gradient (bg at the bottom, bg2 at the top), faint diagonal bands at -35 degrees and a
        // lens flare top right.
        static Color Stripes(Paint t, int x, int y, int w, int h)
        {
            var col = Color.Lerp(t.bg, t.bg2, y / (float)(h - 1));
            // Distance along the band normal at -35 degrees, in full-resolution pixels; 40px bands every 120px.
            float d = (x * 0.8192f + y * 0.5736f) * 2f;
            if (((d % 120f) + 120f) % 120f < 40f) col = Color.Lerp(col, Color.white, 0.04f);
            float flare = Radial(x, y, w * 0.82f, h * 0.92f, w * 0.35f);
            col = Color.Lerp(col, Color.white, flare * flare * 0.35f);
            col.a = 1;
            return col;
        }

        static Texture2D NewTex(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave,
        };
    }
}

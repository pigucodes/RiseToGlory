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

        static Sprite MakeCut(bool both)
        {
            const int h = 64, slant = 18, body = 28;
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

        static Texture2D NewTex(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave,
        };
    }
}

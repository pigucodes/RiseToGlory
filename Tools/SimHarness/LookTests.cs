using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using RiseToGlory.Core;

/// <summary>Player appearance: the choices, and the 2D portrait drawn from them.</summary>
static class LookTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static bool InRange(PlayerLook l) =>
        l.skin >= 0 && l.skin < PlayerLook.SkinTones.Length &&
        l.hairStyle >= 0 && l.hairStyle < PlayerLook.HairStyles.Length &&
        l.hairColour >= 0 && l.hairColour < PlayerLook.HairColours.Length &&
        l.facialHair >= 0 && l.facialHair < PlayerLook.FacialHair.Length;

    static (int r, int g, int b, int a) Px(byte[] img, int size, double x, double y)
    {
        int i = ((int)(y * size) * size + (int)(x * size)) * 4;
        return (img[i], img[i + 1], img[i + 2], img[i + 3]);
    }

    static bool Near((int r, int g, int b, int a) p, string hex, int tol = 40)
    {
        var c = PortraitPainter.ParseHex(hex);
        return p.a > 200 && Math.Abs(p.r - c.r) <= tol && Math.Abs(p.g - c.g) <= tol && Math.Abs(p.b - c.b) <= tol;
    }

    public static int Run(string pngFolder)
    {
        failures = 0;
        for (uint s = 1; s < 200; s++) Check(InRange(PlayerLook.Random(s)), "random look in range, seed " + s);
        var bad = new PlayerLook { skin = 99, hairStyle = -3, hairColour = 42, facialHair = 7 }.Clamped();
        Check(InRange(bad), "out-of-range look from a hand-edited save is clamped");
        var old = new PlayerState { name = "Old Save" };
        Check(InRange(PlayerLook.Of(old)) && PlayerLook.Of(old).Key == PlayerLook.Of(new PlayerState { name = "Old Save" }).Key, "a save with no look gets the same look every time");

        const int size = 128;
        var look = new PlayerLook { skin = 2, hairStyle = Array.IndexOf(PlayerLook.HairStyles, "Bald"), hairColour = 0, facialHair = 0 };
        var img = PortraitPainter.Paint(look, "#C8102E", "#FFFFFF", size);
        Check(img.Length == size * size * 4, "portrait is size x size RGBA");
        Check(Px(img, size, 0.02, 0.02).a == 0, "corner is transparent");
        Check(Near(Px(img, size, 0.5, 0.40), PlayerLook.SkinTones[2]), "middle of the face is the skin tone");
        Check(Near(Px(img, size, 0.25, 0.95), "#C8102E"), "shirt is the club colour");

        var afro = new PlayerLook { skin = 2, hairStyle = Array.IndexOf(PlayerLook.HairStyles, "Afro"), hairColour = 0, facialHair = 0 };
        var afroImg = PortraitPainter.Paint(afro, "#C8102E", "#FFFFFF", size);
        Check(Near(Px(afroImg, size, 0.5, 0.15), PlayerLook.HairColours[0]) && Px(img, size, 0.5, 0.15).a == 0, "an afro fills the space above a bald head");

        var beard = new PlayerLook { skin = 0, hairStyle = 1, hairColour = 0, facialHair = Array.IndexOf(PlayerLook.FacialHair, "Beard") };
        Check(Near(Px(PortraitPainter.Paint(beard, "#C8102E", "#FFFFFF", size), size, 0.45, 0.61), PlayerLook.HairColours[0]), "a beard covers the jaw");

        // Contact sheet for eyeballing: every hair style, plus every skin tone and facial hair.
        if (pngFolder != null)
        {
            Directory.CreateDirectory(pngFolder);
            for (int h = 0; h < PlayerLook.HairStyles.Length; h++)
            {
                var l = new PlayerLook { skin = h % PlayerLook.SkinTones.Length, hairStyle = h, hairColour = h % PlayerLook.HairColours.Length, facialHair = h % PlayerLook.FacialHair.Length };
                WritePng(Path.Combine(pngFolder, $"look_{h}_{PlayerLook.HairStyles[h].Replace(' ', '_')}.png"), PortraitPainter.Paint(l, "#6CABDD", "#1C2C5B", 256), 256);
            }
        }

        Console.WriteLine(failures == 0 ? "LookTests: all passed" : $"LookTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    // Minimal PNG writer (RGBA, top row first) so the portrait can be looked at.
    static void WritePng(string path, byte[] rgba, int size)
    {
        using var raw = new MemoryStream();
        for (int y = 0; y < size; y++) { raw.WriteByte(0); raw.Write(rgba, y * size * 4, size * 4); }
        using var z = new MemoryStream();
        using (var zs = new ZLibStream(z, CompressionLevel.Optimal, true)) raw.WriteTo(zs);
        using var f = File.Create(path);
        f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        BE(ihdr, 0, size); BE(ihdr, 4, size); ihdr[8] = 8; ihdr[9] = 6;
        Chunk(f, "IHDR", ihdr); Chunk(f, "IDAT", z.ToArray()); Chunk(f, "IEND", new byte[0]);
    }

    static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; BE(len, 0, data.Length); s.Write(len);
        var td = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        s.Write(td);
        uint crc = 0xFFFFFFFF;
        foreach (var x in td) { crc ^= x; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1; }
        var c = new byte[4]; BE(c, 0, (int)~crc); s.Write(c);
    }
}

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RiseToGlory.Core
{
    /// <summary>Radio file rules that don't need the engine: which files are songs, which need a safely named
    /// copy before Unity can load them, and the title shown on screen.</summary>
    public static class RadioFiles
    {
        static readonly string[] Extensions = { ".ogg", ".mp3", ".wav" };

        public static bool IsSong(string path) => Extensions.Contains(Path.GetExtension(path ?? "").ToLowerInvariant());

        /// <summary>Unity's file loader can't find files whose names need URL escaping (it returned 404 for a name
        /// with full-width characters). Anything beyond plain letters, digits and simple punctuation plays from a copy.</summary>
        public static bool NeedsSafeCopy(string path)
        {
            foreach (char ch in Path.GetFileName(path ?? ""))
            {
                bool plain = (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')
                             || " _-.(),!&".IndexOf(ch) >= 0;
                if (!plain) return true;
            }
            return false;
        }

        /// <summary>A plain file name for the copy, unique to this file's path, size and modified time.</summary>
        public static string SafeName(string path, long size, long modifiedTicks)
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;   // FNV-1a over path, size and time
                foreach (char ch in (path ?? "") + "|" + size + "|" + modifiedTicks) { h ^= ch; h *= 1099511628211UL; }
                return $"radio_{h:x16}{Path.GetExtension(path ?? "").ToLowerInvariant()}";
            }
        }

        static readonly Regex Junk = new Regex(@"\s*[\(\[][^\)\]]*(official|lyric|audio|video|visuali[sz]er|hd|hq|4k|remaster)[^\)\]]*[\)\]]",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Each song once, in order: a song packaged with the game and the same song in your own Radio folder
        /// match by title, comparing letters and digits only ("Feet Dont" is "Feet Don't").</summary>
        public static System.Collections.Generic.IEnumerable<string> Unique(System.Collections.Generic.IEnumerable<string> paths)
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var p in paths)
            {
                var key = new string(Title(p).Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
                if (seen.Add(key)) yield return p;
            }
        }

        /// <summary>The title shown on screen: "Blur - Song 2 (Official Music Video) - Blur.wav" becomes "Blur - Song 2".</summary>
        public static string Title(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path ?? "").Normalize(NormalizationForm.FormKC).Replace('_', ' ');
            bool hadJunk = Junk.IsMatch(name);
            name = Junk.Replace(name, "");
            // Downloaded videos end in " - <channel>": drop it when the name was a video title ("Artist - Song - Channel").
            var parts = name.Split(new[] { " - " }, StringSplitOptions.None);
            if (hadJunk && parts.Length >= 3) name = string.Join(" - ", parts.Take(parts.Length - 1));
            name = Regex.Replace(name, @"\s{2,}", " ").Trim();
            return name.Length > 0 ? name : Path.GetFileNameWithoutExtension(path ?? "");
        }
    }
}

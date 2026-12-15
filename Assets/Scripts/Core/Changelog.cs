using System;
using System.Collections.Generic;

namespace RiseToGlory.Core
{
    /// <summary>One release in the changelog (Data/changelog.json).</summary>
    [Serializable]
    public class ChangelogVersion
    {
        public string version;
        public string date;
        public string title;
        public List<string> changes = new List<string>();
    }

    /// <summary>The changelog file: the development stage and every version, newest first.</summary>
    [Serializable]
    public class ChangelogFile
    {
        public string stage;
        public List<ChangelogVersion> versions = new List<ChangelogVersion>();

        public ChangelogVersion Current => versions != null && versions.Count > 0 ? versions[0] : null;
    }

    public static class Changelog
    {
        /// <summary>The corner label, e.g. "v0.5.0  ·  Pre-alpha testing".</summary>
        public static string Label(ChangelogFile log)
        {
            var v = log?.Current?.version ?? "0.0.0";
            return string.IsNullOrEmpty(log?.stage) ? $"v{v}" : $"v{v}  ·  {log.stage}";
        }

        /// <summary>Compares "major.minor.patch" numerically: positive when a is newer.</summary>
        public static int Compare(string a, string b)
        {
            var pa = (a ?? "").Split('.');
            var pb = (b ?? "").Split('.');
            for (int i = 0; i < Math.Max(pa.Length, pb.Length); i++)
            {
                int x = i < pa.Length && int.TryParse(pa[i], out var xa) ? xa : 0;
                int y = i < pb.Length && int.TryParse(pb[i], out var yb) ? yb : 0;
                if (x != y) return x.CompareTo(y);
            }
            return 0;
        }
    }
}

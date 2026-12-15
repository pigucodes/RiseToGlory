using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using RiseToGlory.Core;

/// <summary>The changelog data the version label and changelog screen read.</summary>
static class ChangelogTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    public static int Run(string dataDir, string projectSettings)
    {
        failures = 0;
        var log = JsonSerializer.Deserialize<ChangelogFile>(File.ReadAllText(Path.Combine(dataDir, "changelog.json")), new JsonSerializerOptions { IncludeFields = true });
        Check(log != null && log.versions != null && log.versions.Count > 0, "changelog has versions");
        Check(log.stage == "Pre-alpha testing", "stage says pre-alpha testing");
        Check(log.Current?.version == log.versions[0].version, "current version is the first (newest) entry");
        for (int i = 1; i < log.versions.Count; i++)
            Check(Changelog.Compare(log.versions[i - 1].version, log.versions[i].version) > 0, $"{log.versions[i - 1].version} is newer than {log.versions[i].version}");
        Check(log.versions.All(v => v.changes != null && v.changes.Count > 0 && !string.IsNullOrWhiteSpace(v.title)), "every version has a title and changes");
        Check(Changelog.Label(log) == $"v{log.Current.version}  ·  Pre-alpha testing", "label reads v<version> · Pre-alpha testing, got " + Changelog.Label(log));
        Check(Changelog.Compare("0.10.0", "0.9.0") > 0, "versions compare as numbers, not text");

        // Builds report Application.version: keep it the same as the changelog.
        var m = Regex.Match(File.ReadAllText(projectSettings), @"bundleVersion: (\S+)");
        Check(m.Success && m.Groups[1].Value == log.Current.version, $"project bundleVersion {m.Groups[1].Value} matches changelog {log.Current.version}");

        Console.WriteLine(failures == 0 ? "ChangelogTests: all passed" : $"ChangelogTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the Windows game with the Rise to Glory icon.
/// In the Editor: menu Rise to Glory > Build Windows exe.
/// From the command line: Unity -batchmode -quit -projectPath . -executeMethod BuildGame.BuildWindows [-buildOutput path\RiseToGlory.exe]
/// </summary>
public static class BuildGame
{
    const string IconPath = "Assets/Art/Icon/AppIcon.png";
    const string DefaultOutput = "Builds/Windows/RiseToGlory.exe";

    [MenuItem("Rise to Glory/Build Windows exe")]
    public static void BuildFromMenu()
    {
        var report = Build(DefaultOutput);
        if (report.summary.result == BuildResult.Succeeded)
            EditorUtility.RevealInFinder(Path.GetFullPath(DefaultOutput));
    }

    /// <summary>Command-line entry point; exits non-zero when the build fails.</summary>
    public static void BuildWindows()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-buildOutput");
        var output = i >= 0 && i + 1 < args.Length ? args[i + 1] : DefaultOutput;
        var report = Build(output);
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    /// <summary>Uses AppIcon.png as the default icon for every platform (the exe and the window).</summary>
    [MenuItem("Rise to Glory/Apply game icon")]
    public static void ApplyIcon()
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null) throw new FileNotFoundException("Game icon not found", IconPath);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();
    }

    static BuildReport Build(string output)
    {
        ApplyIcon();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log($"Rise to Glory build {s.result}: {s.outputPath} ({s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime.TotalSeconds:0}s)");
        return report;
    }
}

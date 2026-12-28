using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Phase 10: one-click Windows build.
//   Emberway > Build Release (Windows)   -> Builds/Emberway-<version>/Emberway.exe
//   Emberway > Build Release (Dev)       -> same, development build with the profiler attachable
// Before building it regenerates every room (so the build always matches the .txt layouts), refreshes the
// scene list (Title first), and sets release-friendly player settings.
public static class ReleaseBuildTool
{
    private const string ProductName = "Emberway";
    private const string BuildsFolder = "Builds";

    [MenuItem("Emberway/Build Release (Windows)", priority = 200)]
    public static void BuildRelease() => Build(false);

    [MenuItem("Emberway/Build Release (Dev)", priority = 201)]
    public static void BuildDev() => Build(true);

    // Batch mode: Unity.exe -batchmode -quit -projectPath . -executeMethod ReleaseBuildTool.BuildFromCommandLine
    public static void BuildFromCommandLine()
    {
        bool ok = Build(false, interactive: false);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    private static bool Build(bool development, bool interactive = true)
    {
        if (interactive && !EditorUtility.DisplayDialog("Build Release",
                "Rebuild all rooms and make a " + (development ? "development" : "release") + " Windows build?\n\nThe open scene will be saved first.",
                "Build", "Cancel"))
            return false;

        UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        WorldBuilder.RebuildRooms();
        WorldBuilder.UpdateBuildSettings();
        ApplyPlayerSettings();

        string[] scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
        scenes = Array.FindAll(scenes, p => !p.EndsWith("SampleScene.unity"));   // the old test course stays out of releases
        if (scenes.Length == 0 || !scenes[0].EndsWith("Title.unity"))
        {
            Debug.LogError("[ReleaseBuildTool] The Title scene must boot first. Run Emberway > Setup > Phase 8 Presentation.");
            return false;
        }

        string folder = Path.Combine(BuildsFolder, $"{ProductName}-{PlayerSettings.bundleVersion}" + (development ? "-dev" : ""));
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, ProductName + ".exe"),
            target = BuildTarget.StandaloneWindows64,
            options = development ? BuildOptions.Development | BuildOptions.ConnectWithProfiler : BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary sum = report.summary;
        bool ok = sum.result == BuildResult.Succeeded;
        string line = $"[ReleaseBuildTool] {sum.result}: {options.locationPathName}  ({sum.totalSize / (1024f * 1024f):0.0} MB, " +
                      $"{sum.totalTime.TotalSeconds:0}s, {sum.totalErrors} errors, {sum.totalWarnings} warnings)";
        if (ok) Debug.Log(line); else Debug.LogError(line);
        if (ok && interactive) EditorUtility.RevealInFinder(options.locationPathName);
        return ok;
    }

    private static void ApplyPlayerSettings()
    {
        PlayerSettings.productName = ProductName;
        if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
            PlayerSettings.companyName = "AceAryan";
        if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1")
            PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.runInBackground = false;
        PlayerSettings.visibleInBackground = true;
        // Plain logs are expensive with stack traces; keep them for warnings and errors only.
        PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.ScriptOnly);
        PlayerSettings.SetStackTraceLogType(LogType.Error, StackTraceLogType.ScriptOnly);
        QualitySettings.vSyncCount = 1;
    }
}

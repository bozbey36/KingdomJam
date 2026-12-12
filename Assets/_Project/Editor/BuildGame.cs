using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// One-click Windows build into Builds/Windows (git-ignored). The first scene is the one the game starts in.
public static class BuildGame
{
    static readonly string[] Scenes =
    {
        "Assets/_Project/Scenes/Blockout_Workshop.unity",
        "Assets/_Project/Scenes/Graybox_Movement.unity",
    };

    [MenuItem("KingdomJam/Build/Windows")]
    public static void Windows()
    {
        EditorBuildSettings.scenes = System.Array.ConvertAll(Scenes, s => new EditorBuildSettingsScene(s, true));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = "Builds/Windows/KingdomJam.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        var s = report.summary;
        Debug.Log($"BuildGame: {s.result}, {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0}s -> {s.outputPath}");
    }
}

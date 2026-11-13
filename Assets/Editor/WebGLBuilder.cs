using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One-click WebGL build for the itch.io jam submission.
/// Applies the settings that avoid itch.io loading errors (Gzip + decompression fallback).
/// </summary>
public static class WebGLBuilder
{
    const string OutputPath = "Builds/WebGL";

    [MenuItem("LuckyNumber/Build WebGL")]
    public static void Build()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        // itch.io embeds the game in a frame of about this size (with a fullscreen button);
        // a 1920x1080 canvas would be cropped there. The UI and camera scale with the canvas.
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 540;
        PlayerSettings.runInBackground = true;
        // The browser tab and loader show the product name; "LuckyNumber" was the project's working title.
        PlayerSettings.productName = "Jinx Fairy";
        // Assets/WebGLTemplates/ItchFit: fills the itch.io frame (and its fullscreen) at 16:9 with a loading bar.
        PlayerSettings.WebGL.template = "PROJECT:ItchFit";

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });

        var s = report.summary;
        Debug.Log($"[WebGLBuilder] {s.result}: {s.totalErrors} errors, {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime} -> {OutputPath}");
        if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}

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
        PlayerSettings.defaultWebScreenWidth = 1920;
        PlayerSettings.defaultWebScreenHeight = 1080;
        PlayerSettings.runInBackground = true;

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

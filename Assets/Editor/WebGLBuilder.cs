using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebGLBuilder
{
    [MenuItem("Build/WebGL")]
    public static void Build()
    {
        const string scene = "Assets/Scenes/GameScene.unity";
        string outputPath = Path.GetFullPath("Builds/WebGL");
        Directory.CreateDirectory(outputPath);

        PlayerSettings.companyName = "Sergey Efremov";
        PlayerSettings.productName = "Crossroad Trainer";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { scene },
            locationPathName = outputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log($"WebGL build: {summary.result}, size: {summary.totalSize} bytes, output: {outputPath}");
        if (summary.result != BuildResult.Succeeded)
        {
            throw new Exception("WebGL build failed: " + summary.result);
        }
    }
}

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Command-line builds: unity build QuackInTheCase --target WebGL --execute-method BuildScript.BuildWebGL -o <folder>
public static class BuildScript
{
    public static void BuildWebGL() => Build(BuildTarget.WebGL, "Build/WebGL");

    public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Build/Mac/QuackInTheCase.app");

    private static void Build(BuildTarget target, string defaultOutput)
    {
        string output = GetArg("-buildOutput") ?? GetArg("-customBuildPath") ?? defaultOutput;
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = target,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"Build {report.summary.result}: {report.summary.totalErrors} errors, {report.summary.totalSize} bytes, {output}");
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }

    private static string GetArg(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}

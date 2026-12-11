using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Command-line builds: unity build QuackInTheCase --target WebGL --execute-method BuildScript.BuildWebGL -o <folder>
// (also BuildWindows, BuildMacIntel and BuildMacSilicon, each with -o <file>)
public static class BuildScript
{
    public static void BuildWebGL() => Build(BuildTarget.WebGL, "Build/WebGL");

    public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Build/Mac/QuackInTheCase.app");

    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Build/Windows/A Quack in the Case.exe");

    // The itch.io page offers separate Intel and Apple Silicon downloads.
    public static void BuildMacIntel()
    {
        SetMacArchitecture("x64");
        BuildMac();
    }

    public static void BuildMacSilicon()
    {
        SetMacArchitecture("ARM64");
        BuildMac();
    }

    // UnityEditor.OSXStandalone only exists when the Mac build module is installed (the WebGL CI image has none),
    // so set the architecture by reflection rather than referencing it directly.
    private static void SetMacArchitecture(string architecture)
    {
        Type settings = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("UnityEditor.OSXStandalone.UserBuildSettings"))
            .FirstOrDefault(t => t != null);
        var property = settings?.GetProperty("architecture");
        if (property == null)
        {
            throw new InvalidOperationException("Mac build support is not installed.");
        }
        property.SetValue(null, Enum.Parse(property.PropertyType, architecture));
        Debug.Log("Mac architecture: " + property.GetValue(null));
    }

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

using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WildRun.EditorTools
{
    /// <summary>
    /// Builds an installable Android APK. Used by CI (-executeMethod WildRun.EditorTools.AndroidBuild.BuildApk)
    /// and available from the menu. Without a configured keystore Unity signs with its debug key, which is fine
    /// for side-loading and testing but not for the Play Store.
    /// </summary>
    public static class AndroidBuild
    {
        private const string DefaultOutput = "Builds/Android/WildRun.apk";

        [MenuItem("Wild Run/Build Android APK", priority = 40)]
        public static void BuildFromMenu()
        {
            Build(DefaultOutput, exitOnFinish: false);
        }

        /// <summary>Batch-mode entry point. Accepts -customBuildPath &lt;file.apk&gt; (passed by GameCI).</summary>
        public static void BuildApk()
        {
            string output = ReadArgument("-customBuildPath") ?? DefaultOutput;
            if (!output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            {
                output = Path.Combine(output, "WildRun.apk");
            }

            Build(output, exitOnFinish: Application.isBatchMode);
        }

        private static void Build(string output, bool exitOnFinish)
        {
            try
            {
                // Setup normally runs on editor load; batch builds run it explicitly first.
                WildRunProjectSetup.Configure();
                EditorUserBuildSettings.buildAppBundle = false;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { WildRunProjectSetup.ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                Debug.Log(string.Format("[WildRun] Android build {0}: {1} ({2:0.0} MB) in {3}",
                    summary.result, output, summary.totalSize / (1024f * 1024f), summary.totalTime));

                if (exitOnFinish) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (exitOnFinish) EditorApplication.Exit(1);
            }
        }

        private static string ReadArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }

            return null;
        }
    }
}

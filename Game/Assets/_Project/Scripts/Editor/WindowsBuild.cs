using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Makes a Windows build to share with playtesters: only the hub and the dungeon, no testing
    /// keys, the how-to-play sheet alongside, and a zip ready to send. Output goes to
    /// <c>Builds/DEEPFALL-&lt;version&gt;/</c> at the top of the repository, which Git ignores.
    /// </summary>
    public static class WindowsBuild
    {
        private static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/Hub.unity",
            "Assets/_Project/Scenes/Dungeon.unity",
        };

        private static string RepositoryRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        /// <summary>True if a copy of the game is running from <paramref name="folder"/>.</summary>
        private static bool IsRunning(string folder)
        {
            string exe = Path.GetFullPath(Path.Combine(folder, "DEEPFALL.exe"));
            foreach (System.Diagnostics.Process process in System.Diagnostics.Process.GetProcessesByName("DEEPFALL"))
            {
                try
                {
                    if (string.Equals(Path.GetFullPath(process.MainModule.FileName), exe, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                catch (System.Exception)
                {
                    // Can't read that process: assume it is someone else's.
                }
                finally
                {
                    process.Dispose();
                }
            }

            return false;
        }

        /// <summary>-deepfallBuildName: a name in place of the version, so a build to try things in never replaces another.</summary>
        private static string Named()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-deepfallBuildName");
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        [MenuItem("DEEPFALL/Build Windows")]
        public static void Build()
        {
            GameIcon.Apply();
            string version = PlayerSettings.bundleVersion;
            string name = $"DEEPFALL-{Named() ?? version}";
            string buildsFolder = Path.Combine(RepositoryRoot, "Builds");
            string folder = Path.Combine(buildsFolder, name);
            string zip = Path.Combine(buildsFolder, name + ".zip");

            if (IsRunning(folder))
            {
                // Overwriting a game while it runs breaks it (its scenes fail to load mid-play), so stop instead.
                throw new IOException($"DEEPFALL {version} is running from {folder}. Close it, then build again.");
            }

            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }

            if (File.Exists(zip))
            {
                File.Delete(zip);
            }

            Directory.CreateDirectory(folder);

            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = Path.Combine(folder, "DEEPFALL.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Fail($"DEEPFALL: Windows build failed ({report.summary.result}, {report.summary.totalErrors} errors).");
                return;
            }

            // Debugging information Unity leaves beside the game; not for players.
            foreach (string leftover in Directory.GetDirectories(folder))
            {
                string leftoverName = Path.GetFileName(leftover);
                if (leftoverName.Contains("DontShip") || leftoverName.Contains("DoNotShip"))
                {
                    Directory.Delete(leftover, true);
                }
            }

            string sheet = Path.Combine(RepositoryRoot, "Docs", "Playtesting", "How to play.txt");
            if (File.Exists(sheet))
            {
                File.Copy(sheet, Path.Combine(folder, "How to play.txt"), true);
            }

            string form = Path.Combine(RepositoryRoot, "Tests", "Playtest_Report_Template.md");
            if (File.Exists(form))
            {
                File.Copy(form, Path.Combine(folder, "Playtest report.txt"), true);
            }

            ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: true);
            long megabytes = new FileInfo(zip).Length / (1024 * 1024);
            Debug.Log($"DEEPFALL: built {folder} and {zip} ({megabytes} MB).");
        }

        private static void Fail(string message)
        {
            Debug.LogError(message);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}

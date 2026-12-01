using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ReflectionOfAmber.Scripts.Editor
{
    public sealed class GameVersionBuildProcessor : IPreprocessBuildWithReport
    {
        private const string StatePath = "ProjectSettings/GameBuildVersion.json";
        private const string MetadataPath = "Assets/StreamingAssets/game-build-version.json";
        private const string SettingsPath = "ProjectSettings/ProjectSettings.asset";
        public int callbackOrder => -10000;

        [Serializable]
        private sealed class BuildIdentity
        {
            public string version;
            public string commit;
            public bool dirty;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            try
            {
                // Flush edited assets before detecting changes that will ship in this build.
                AssetDatabase.SaveAssets();
                var root = Path.GetDirectoryName(Application.dataPath);
                var commit = Git(root, "rev-parse --verify HEAD").Trim();
                var previous = File.Exists(StatePath)
                    ? JsonUtility.FromJson<BuildIdentity>(File.ReadAllText(StatePath)) : null;
                // Capture dirty state before writing build-generated files/settings.
                var dirty = HasSourceChanges(root);
                var version = GameVersionPolicy.Next(PlayerSettings.bundleVersion,
                    previous?.version, previous?.commit, commit);
                var identity = new BuildIdentity { version = version, commit = commit, dirty = dirty };
                var json = JsonUtility.ToJson(identity, true);
                Directory.CreateDirectory(Path.GetDirectoryName(MetadataPath));
                File.WriteAllText(MetadataPath, json);
                AssetDatabase.ImportAsset(MetadataPath, ImportAssetOptions.ForceSynchronousImport);
                PlayerSettings.bundleVersion = version;
                AssetDatabase.SaveAssets();
                // Persist immediately so a failed build retry does not increment again.
                File.WriteAllText(StatePath, json);
                UnityEngine.Debug.Log($"Game build: v{version} | {report.summary.platform} | {commit.Substring(0, 7)}{(dirty ? " dirty" : "")}");
            }
            catch (Exception exception)
            {
                throw new BuildFailedException("Cannot prepare game version. Check Git and Player Settings > Version. " + exception.Message);
            }
        }

        private static bool HasSourceChanges(string root)
        {
            var status = Git(root, "status --porcelain --untracked-files=normal -- . " +
                "\":(exclude)ProjectSettings/ProjectSettings.asset\" " +
                "\":(exclude)ProjectSettings/GameBuildVersion.json\" " +
                "\":(exclude)Assets/StreamingAssets/game-build-version.json\" " +
                "\":(exclude)Assets/StreamingAssets/game-build-version.json.meta\" " +
                "\":(exclude)Assets/StreamingAssets.meta\"");
            if (!string.IsNullOrWhiteSpace(status))
                return true;
            // Ignore only the generated version line, retaining all other PlayerSettings edits.
            var settingsDiff = Git(root, "diff HEAD --unified=0 -- " + SettingsPath);
            return settingsDiff.Split('\n').Any(line =>
                (line.StartsWith("+") && !line.StartsWith("+++")) ||
                (line.StartsWith("-") && !line.StartsWith("---"))
                    ? !line.Substring(1).TrimStart().StartsWith("bundleVersion:") : false);
        }

        private static string Git(string root, string arguments)
        {
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo("git", arguments)
                {
                    WorkingDirectory = root,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                process.Start();
                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(15000))
                {
                    process.Kill();
                    throw new TimeoutException("Git did not respond within 15 seconds.");
                }
                if (process.ExitCode != 0)
                    throw new InvalidOperationException(error.GetAwaiter().GetResult());
                return output.GetAwaiter().GetResult();
            }
        }
    }
}


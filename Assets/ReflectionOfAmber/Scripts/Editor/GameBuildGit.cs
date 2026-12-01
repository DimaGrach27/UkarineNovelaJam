using System;
using System.Diagnostics;

namespace ReflectionOfAmber.Scripts.Editor
{
    // Keep Git inspection independent of Unity so it can be tested against real repositories.
    public static class GameBuildGit
    {
        public static string ReadCommit(string root) { return Git(root, "rev-parse --verify HEAD").Trim(); }

        public static bool HasSourceChanges(string root)
        {
            // ProjectSettings intentionally does not contribute to the build's dirty marker.
            // Explicit artifact exclusions also cover files still tracked in older checkouts.
            return !string.IsNullOrWhiteSpace(Git(root,
                "status --porcelain --untracked-files=all -- . " +
                "\":(exclude)ProjectSettings/**\" " +
                "\":(exclude)Assets/AddressableAssetsData/**/addressables_content_state.bin\" " +
                "\":(exclude)Assets/AddressableAssetsData/**/addressables_content_state.bin.meta\" " +
                "\":(exclude)Assets/AddressableAssetsData/link.xml\" " +
                "\":(exclude)Assets/AddressableAssetsData/link.xml.meta\" " +
                "\":(exclude)Assets/StreamingAssets/game-build-version.json\" " +
                "\":(exclude)Assets/StreamingAssets/game-build-version.json.meta\" " +
                "\":(exclude)Assets/StreamingAssets.meta\""));
        }
        public static bool HasBuildChanges(string root, string previousCommit, string commit)
        {
            if (string.IsNullOrEmpty(previousCommit)) return true;
            // State comes from a tracked JSON file; accept object IDs, not arbitrary Git arguments.
            foreach (var value in new[] { previousCommit, commit })
                if (value == null || !System.Text.RegularExpressions.Regex.IsMatch(value, "\\A[0-9a-fA-F]{40}([0-9a-fA-F]{24})?\\z"))
                    throw new ArgumentException("Invalid recorded Git commit. Expected a full object ID.");
            if (previousCommit == commit) return false;
            var range = previousCommit + " " + commit;
            var paths = Git(root, "diff --no-ext-diff --no-textconv --name-only " + range + " -- . " +
                "\":(exclude)ProjectSettings/ProjectSettings.asset\" " +
                "\":(exclude)ProjectSettings/GameBuildVersion.json\" " +
                "\":(exclude)Assets/AddressableAssetsData/**/addressables_content_state.bin\" " +
                "\":(exclude)Assets/AddressableAssetsData/**/addressables_content_state.bin.meta\" " +
                "\":(exclude)Assets/AddressableAssetsData/link.xml\" " +
                "\":(exclude)Assets/AddressableAssetsData/link.xml.meta\" " +
                "\":(exclude)Assets/StreamingAssets/game-build-version.json\" " +
                "\":(exclude)Assets/StreamingAssets/game-build-version.json.meta\" " +
                "\":(exclude)Assets/StreamingAssets.meta\"");
            if (!string.IsNullOrWhiteSpace(paths)) return true;
            // Other PlayerSettings edits matter; only the automatically assigned version is ignored.
            var settings = Git(root, "diff --no-ext-diff --no-textconv --no-color --unified=0 " + range +
                " -- ProjectSettings/ProjectSettings.asset");
            foreach (var line in settings.Split('\n'))
            {
                if (line.StartsWith("+++") || line.StartsWith("---")) continue;
                if ((line.StartsWith("+") || line.StartsWith("-")) &&
                    !line.Substring(1).TrimStart().StartsWith("bundleVersion:", StringComparison.Ordinal))
                    return true;
            }
            return false;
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

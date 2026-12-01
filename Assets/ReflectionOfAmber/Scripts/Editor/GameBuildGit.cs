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




using System;
using System.Globalization;

namespace ReflectionOfAmber.Scripts.Editor
{
    public static class GameVersionPolicy
    {
        public static string Next(string current, string previous, string previousCommit, string commit)
        {
            var version = Parse(current);
            if (!string.IsNullOrEmpty(previous))
            {
                var last = Parse(previous);
                if (version[0] != last[0] || version[1] != last[1])
                    return version[0] + "." + version[1] + ".0";
            }
            if (string.IsNullOrEmpty(commit))
                throw new ArgumentException("Git commit is missing.");
            if (commit != previousCommit)
                version[2] = checked(version[2] + 1);
            return string.Join(".", version);
        }

        private static int[] Parse(string value)
        {
            var parts = (value ?? "").Split('.');
            var result = new int[3];
            if (parts.Length != 3)
                throw new ArgumentException("Game version must contain three non-negative numbers: major.minor.patch.");
            for (var i = 0; i < parts.Length; i++)
                if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out result[i]))
                    throw new ArgumentException("Invalid game version: " + value);
            return result;
        }
    }
}

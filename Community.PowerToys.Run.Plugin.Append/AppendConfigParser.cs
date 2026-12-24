using System.IO;

namespace Community.PowerToys.Run.Plugin.Append
{
    public static class AppendConfigParser
    {
        private static readonly string[] LineSeparators = ["\r\n", "\r", "\n"];

        public static AppendSettings Parse(
            string? prefixMappingsText,
            IReadOnlyList<string>? prefixMappingsFallbackLines,
            string? defaultFilePath,
            bool includeTimestamp,
            bool autoCreateFile)
        {
            var rawLines = !string.IsNullOrEmpty(prefixMappingsText)
                ? prefixMappingsText.Split(LineSeparators, StringSplitOptions.None)
                : prefixMappingsFallbackLines ?? Array.Empty<string>();

            var targets = ParseMappings(rawLines);
            var normalizedDefaultPath = NormalizePath(defaultFilePath);

            return new AppendSettings(targets, normalizedDefaultPath, includeTimestamp, autoCreateFile);
        }

        public static IReadOnlyList<PrefixTarget> ParseMappings(string? rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
            {
                return Array.Empty<PrefixTarget>();
            }

            var lines = rawText.Split(LineSeparators, StringSplitOptions.None);
            return ParseMappings(lines);
        }

        public static IReadOnlyList<PrefixTarget> ParseMappings(IEnumerable<string> lines)
        {
            ArgumentNullException.ThrowIfNull(lines);

            var orderedTargets = new List<PrefixTarget>();
            var indexByPrefix = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var rawLine in lines)
            {
                var line = rawLine?.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                {
                    continue;
                }

                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0)
                {
                    continue;
                }

                var prefix = line[..separatorIndex].Trim();
                if (string.IsNullOrEmpty(prefix) || prefix.Any(char.IsWhiteSpace))
                {
                    continue;
                }

                var rawPath = line[(separatorIndex + 1)..];
                var normalizedPath = NormalizePath(rawPath);
                if (normalizedPath is null)
                {
                    continue;
                }

                var target = new PrefixTarget(prefix, normalizedPath);
                if (indexByPrefix.TryGetValue(prefix, out var existingIndex))
                {
                    orderedTargets[existingIndex] = target;
                }
                else
                {
                    indexByPrefix[prefix] = orderedTargets.Count;
                    orderedTargets.Add(target);
                }
            }

            return orderedTargets;
        }

        public static string? NormalizePath(string? rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return null;
            }

            var path = rawPath.Trim();
            if (path.Length >= 2 && path[0] == '"' && path[^1] == '"')
            {
                path = path[1..^1].Trim();
            }

            if (string.IsNullOrWhiteSpace(path) || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                return null;
            }

            if (path == "~")
            {
                path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
            else if (path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal))
            {
                var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                path = Path.Combine(userProfile, path[2..]);
            }

            path = Environment.ExpandEnvironmentVariables(path);

            if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                return null;
            }

            try
            {
                return Path.GetFullPath(path);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }
        }
    }
}

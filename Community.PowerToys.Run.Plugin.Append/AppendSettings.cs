namespace Community.PowerToys.Run.Plugin.Append
{
    public sealed record PrefixTarget(string Prefix, string FilePath);

    public sealed class AppendSettings
    {
        public static AppendSettings Empty { get; } = new(
            Array.Empty<PrefixTarget>(),
            null,
            includeTimestamp: false,
            autoCreateFile: true);

        private readonly Dictionary<string, PrefixTarget> _prefixLookup;

        public AppendSettings(
            IReadOnlyList<PrefixTarget> targets,
            string? defaultFilePath,
            bool includeTimestamp,
            bool autoCreateFile)
        {
            Targets = targets ?? throw new ArgumentNullException(nameof(targets));
            DefaultFilePath = string.IsNullOrWhiteSpace(defaultFilePath) ? null : defaultFilePath;
            IncludeTimestamp = includeTimestamp;
            AutoCreateFile = autoCreateFile;

            _prefixLookup = new Dictionary<string, PrefixTarget>(StringComparer.OrdinalIgnoreCase);
            foreach (var target in Targets)
            {
                _prefixLookup[target.Prefix] = target;
            }
        }

        public IReadOnlyList<PrefixTarget> Targets { get; }

        public string? DefaultFilePath { get; }

        public bool IncludeTimestamp { get; }

        public bool AutoCreateFile { get; }

        public bool HasAnyDestination => Targets.Count > 0 || DefaultFilePath is not null;

        public bool TryGetTarget(string prefix, out PrefixTarget? target)
        {
            return _prefixLookup.TryGetValue(prefix, out target);
        }
    }
}

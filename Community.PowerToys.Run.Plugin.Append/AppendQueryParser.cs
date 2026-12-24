namespace Community.PowerToys.Run.Plugin.Append
{
    public enum AppendQueryItemKind
    {
        AppendAction,
        PrefixCompletion,
        EmptyPrefixPrompt,
        NoConfigHint,
        NoMatchHint,
    }

    public sealed record AppendQueryItem(
        AppendQueryItemKind Kind,
        string? Prefix,
        string? TargetFilePath,
        string? Content,
        string? CompletionText,
        int Score,
        bool IsDefaultTarget = false);

    public static class AppendQueryParser
    {
        public static IReadOnlyList<AppendQueryItem> Resolve(string? search, AppendSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            var trimmedStart = (search ?? string.Empty).TrimStart();
            if (string.IsNullOrWhiteSpace(trimmedStart))
            {
                return BuildEmptySearchResults(settings);
            }

            var (firstToken, content, hasWhitespace) = SplitFirstToken(trimmedStart);

            if (settings.TryGetTarget(firstToken, out var exactTarget) && exactTarget is not null)
            {
                if (string.IsNullOrEmpty(content))
                {
                    return
                    [
                        new AppendQueryItem(
                            AppendQueryItemKind.EmptyPrefixPrompt,
                            exactTarget.Prefix,
                            exactTarget.FilePath,
                            null,
                            $"{exactTarget.Prefix} ",
                            Score: 100),
                    ];
                }

                return
                [
                    new AppendQueryItem(
                        AppendQueryItemKind.AppendAction,
                        exactTarget.Prefix,
                        exactTarget.FilePath,
                        content,
                        null,
                        Score: 100),
                ];
            }

            if (!hasWhitespace)
            {
                var partialMatches = settings.Targets
                    .Where(t => t.Prefix.StartsWith(firstToken, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (partialMatches.Count > 0)
                {
                    var items = new List<AppendQueryItem>(partialMatches.Count + 1);
                    for (var i = 0; i < partialMatches.Count; i++)
                    {
                        var match = partialMatches[i];
                        items.Add(new AppendQueryItem(
                            AppendQueryItemKind.PrefixCompletion,
                            match.Prefix,
                            match.FilePath,
                            null,
                            $"{match.Prefix} ",
                            Score: 80 - i));
                    }

                    if (settings.DefaultFilePath is not null)
                    {
                        items.Add(new AppendQueryItem(
                            AppendQueryItemKind.AppendAction,
                            null,
                            settings.DefaultFilePath,
                            trimmedStart.TrimEnd(),
                            null,
                            Score: 50,
                            IsDefaultTarget: true));
                    }

                    return items;
                }
            }

            if (settings.DefaultFilePath is not null)
            {
                return
                [
                    new AppendQueryItem(
                        AppendQueryItemKind.AppendAction,
                        null,
                        settings.DefaultFilePath,
                        trimmedStart.TrimEnd(),
                        null,
                        Score: 100,
                        IsDefaultTarget: true),
                ];
            }

            return
            [
                new AppendQueryItem(
                    AppendQueryItemKind.NoMatchHint,
                    firstToken,
                    null,
                    null,
                    null,
                    Score: 0),
            ];
        }

        private static IReadOnlyList<AppendQueryItem> BuildEmptySearchResults(AppendSettings settings)
        {
            if (settings.Targets.Count == 0 && settings.DefaultFilePath is null)
            {
                return
                [
                    new AppendQueryItem(
                        AppendQueryItemKind.NoConfigHint,
                        null,
                        null,
                        null,
                        null,
                        Score: 0),
                ];
            }

            var items = new List<AppendQueryItem>(settings.Targets.Count + 1);
            for (var i = 0; i < settings.Targets.Count; i++)
            {
                var target = settings.Targets[i];
                items.Add(new AppendQueryItem(
                    AppendQueryItemKind.PrefixCompletion,
                    target.Prefix,
                    target.FilePath,
                    null,
                    $"{target.Prefix} ",
                    Score: 100 - i));
            }

            if (settings.Targets.Count == 0 && settings.DefaultFilePath is not null)
            {
                items.Add(new AppendQueryItem(
                    AppendQueryItemKind.EmptyPrefixPrompt,
                    null,
                    settings.DefaultFilePath,
                    null,
                    null,
                    Score: 100,
                    IsDefaultTarget: true));
            }

            return items;
        }

        private static (string FirstToken, string Content, bool HasWhitespace) SplitFirstToken(string input)
        {
            var whitespaceIndex = -1;
            for (var i = 0; i < input.Length; i++)
            {
                if (char.IsWhiteSpace(input[i]))
                {
                    whitespaceIndex = i;
                    break;
                }
            }

            if (whitespaceIndex < 0)
            {
                return (input, string.Empty, false);
            }

            var firstToken = input[..whitespaceIndex];
            var remainder = input[whitespaceIndex..].TrimStart();
            return (firstToken, remainder, true);
        }
    }
}

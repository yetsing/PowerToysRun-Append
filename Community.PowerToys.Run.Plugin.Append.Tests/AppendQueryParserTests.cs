using Community.PowerToys.Run.Plugin.Append;
using Xunit;

namespace Community.PowerToys.Run.Plugin.Append.Tests
{
    public class AppendQueryParserTests
    {
        private static AppendSettings CreateSettings(string? defaultFile = @"C:\notes\inbox.md") =>
            new(
                [
                    new PrefixTarget("todo", @"C:\notes\todo.md"),
                    new PrefixTarget("topic", @"C:\notes\topic.md"),
                    new PrefixTarget("log", @"C:\notes\log.md"),
                ],
                defaultFile,
                includeTimestamp: false,
                autoCreateFile: true);

        [Fact]
        public void Resolve_EmptySearch_ListsAllConfiguredPrefixesInOrder()
        {
            var items = AppendQueryParser.Resolve(string.Empty, CreateSettings());

            Assert.Equal(3, items.Count);
            Assert.All(items, i => Assert.Equal(AppendQueryItemKind.PrefixCompletion, i.Kind));
            Assert.Equal(["todo", "topic", "log"], items.Select(i => i.Prefix!).ToArray());
            Assert.True(items[0].Score > items[1].Score);
            Assert.True(items[1].Score > items[2].Score);
            Assert.Equal("todo ", items[0].CompletionText);
        }

        [Fact]
        public void Resolve_EmptySearchWithNoConfig_ReturnsNoConfigHint()
        {
            var items = AppendQueryParser.Resolve("   ", AppendSettings.Empty);

            var single = Assert.Single(items);
            Assert.Equal(AppendQueryItemKind.NoConfigHint, single.Kind);
        }

        [Fact]
        public void Resolve_ExactPrefixWithContent_CaseInsensitiveAndPreservesContent()
        {
            var items = AppendQueryParser.Resolve(@"ToDo   buy milk  \n  now", CreateSettings());

            var single = Assert.Single(items);
            Assert.Equal(AppendQueryItemKind.AppendAction, single.Kind);
            Assert.Equal("todo", single.Prefix);
            Assert.Equal(@"C:\notes\todo.md", single.TargetFilePath);
            Assert.Equal(@"buy milk  \n  now", single.Content);
            Assert.False(single.IsDefaultTarget);
        }

        [Theory]
        [InlineData("todo")]
        [InlineData("todo ")]
        [InlineData("TODO   ")]
        public void Resolve_ExactPrefixWithoutContent_ReturnsEmptyPrefixPrompt(string search)
        {
            var items = AppendQueryParser.Resolve(search, CreateSettings());

            var single = Assert.Single(items);
            Assert.Equal(AppendQueryItemKind.EmptyPrefixPrompt, single.Kind);
            Assert.Equal("todo", single.Prefix);
            Assert.Equal(@"C:\notes\todo.md", single.TargetFilePath);
            Assert.Equal("todo ", single.CompletionText);
        }

        [Fact]
        public void Resolve_PartialPrefixWithDefaultFile_RanksPrefixCompletionAboveDefault()
        {
            var items = AppendQueryParser.Resolve("to", CreateSettings());

            Assert.Equal(3, items.Count);
            Assert.Equal(AppendQueryItemKind.PrefixCompletion, items[0].Kind);
            Assert.Equal("todo", items[0].Prefix);
            Assert.Equal(AppendQueryItemKind.PrefixCompletion, items[1].Kind);
            Assert.Equal("topic", items[1].Prefix);
            Assert.Equal(AppendQueryItemKind.AppendAction, items[2].Kind);
            Assert.True(items[2].IsDefaultTarget);
            Assert.Equal("to", items[2].Content);
            Assert.True(items[1].Score > items[2].Score);
        }

        [Fact]
        public void Resolve_PartialPrefixWithoutDefaultFile_ReturnsOnlyPrefixCompletions()
        {
            var items = AppendQueryParser.Resolve("to", CreateSettings(defaultFile: null));

            Assert.Equal(2, items.Count);
            Assert.All(items, i => Assert.Equal(AppendQueryItemKind.PrefixCompletion, i.Kind));
            Assert.Equal(["todo", "topic"], items.Select(i => i.Prefix!).ToArray());
        }

        [Fact]
        public void Resolve_UnmatchedMultiWordWithDefaultFile_AppendsFullTextToDefault()
        {
            var items = AppendQueryParser.Resolve("to buy bread", CreateSettings());

            var single = Assert.Single(items);
            Assert.Equal(AppendQueryItemKind.AppendAction, single.Kind);
            Assert.True(single.IsDefaultTarget);
            Assert.Equal(@"C:\notes\inbox.md", single.TargetFilePath);
            Assert.Equal("to buy bread", single.Content);
        }

        [Fact]
        public void Resolve_UnmatchedWithoutDefaultFile_ReturnsNoMatchHint()
        {
            var items = AppendQueryParser.Resolve("unknown hello", CreateSettings(defaultFile: null));

            var single = Assert.Single(items);
            Assert.Equal(AppendQueryItemKind.NoMatchHint, single.Kind);
            Assert.Equal("unknown", single.Prefix);
        }
    }
}

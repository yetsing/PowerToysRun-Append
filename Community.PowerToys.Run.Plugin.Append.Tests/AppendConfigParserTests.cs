using System.IO;
using Community.PowerToys.Run.Plugin.Append;
using Xunit;

namespace Community.PowerToys.Run.Plugin.Append.Tests
{
    public class AppendConfigParserTests
    {
        [Theory]
        [InlineData("todo=C:\\notes\\todo.md\rlog=C:\\notes\\log.md")]
        [InlineData("todo=C:\\notes\\todo.md\r\nlog=C:\\notes\\log.md")]
        [InlineData("todo=C:\\notes\\todo.md\nlog=C:\\notes\\log.md")]
        public void ParseMappings_HandlesCrCrLfAndLfLineEndings(string raw)
        {
            var result = AppendConfigParser.ParseMappings(raw);

            Assert.Equal(2, result.Count);
            Assert.Equal("todo", result[0].Prefix);
            Assert.Equal(@"C:\notes\todo.md", result[0].FilePath);
            Assert.Equal("log", result[1].Prefix);
            Assert.Equal(@"C:\notes\log.md", result[1].FilePath);
        }

        [Fact]
        public void ParseMappings_SkipsCommentsBlankAndInvalidLines()
        {
            var raw = string.Join("\n",
            [
                "",
                "   ",
                "# comment line",
                "   # indented comment",
                "no_equals_sign",
                "=C:\\missing-prefix.md",
                "bad prefix=C:\\space-in-prefix.md",
                "empty=",
                "emptyQuoted=\"   \"",
                "valid=C:\\notes\\ok.md",
            ]);

            var result = AppendConfigParser.ParseMappings(raw);

            var single = Assert.Single(result);
            Assert.Equal("valid", single.Prefix);
            Assert.Equal(@"C:\notes\ok.md", single.FilePath);
        }

        [Fact]
        public void ParseMappings_DuplicatePrefix_LastWinsCaseInsensitively()
        {
            var raw = "todo=C:\\notes\\first.md\nTODO=C:\\notes\\second.md\nlog=C:\\notes\\log.md";

            var result = AppendConfigParser.ParseMappings(raw);

            Assert.Equal(2, result.Count);
            Assert.Equal("TODO", result[0].Prefix);
            Assert.Equal(@"C:\notes\second.md", result[0].FilePath);
            Assert.Equal("log", result[1].Prefix);
        }

        [Fact]
        public void NormalizePath_ExpandsQuotesTildeAndEnvironmentVariables()
        {
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var envVarName = "APPEND_TEST_DIR_" + Guid.NewGuid().ToString("N");
            var tempDir = Path.Combine(Path.GetTempPath(), "append-env-test");
            Environment.SetEnvironmentVariable(envVarName, tempDir);

            try
            {
                Assert.Equal(
                    Path.GetFullPath(Path.Combine(userProfile, "notes", "todo.md")),
                    AppendConfigParser.NormalizePath("\"~/notes/todo.md\""));

                Assert.Equal(
                    Path.GetFullPath(Path.Combine(tempDir, "inbox.md")),
                    AppendConfigParser.NormalizePath($"\"%{envVarName}%\\inbox.md\""));

                Assert.Equal(
                    Path.GetFullPath(userProfile),
                    AppendConfigParser.NormalizePath("~"));

                Assert.Null(AppendConfigParser.NormalizePath("   "));
                Assert.Null(AppendConfigParser.NormalizePath("C:\\invalid\0path.md"));
            }
            finally
            {
                Environment.SetEnvironmentVariable(envVarName, null);
            }
        }

        [Fact]
        public void Parse_UsesFallbackLinesWhenTextValueIsEmpty()
        {
            var settings = AppendConfigParser.Parse(
                prefixMappingsText: string.Empty,
                prefixMappingsFallbackLines: ["todo=C:\\notes\\todo.md"],
                defaultFilePath: "C:\\notes\\inbox.md",
                includeTimestamp: true,
                autoCreateFile: false);

            Assert.Single(settings.Targets);
            Assert.Equal(@"C:\notes\inbox.md", settings.DefaultFilePath);
            Assert.True(settings.IncludeTimestamp);
            Assert.False(settings.AutoCreateFile);
        }
    }
}

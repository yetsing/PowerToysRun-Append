using System.IO;
using Community.PowerToys.Run.Plugin.Append;
using Microsoft.PowerToys.Settings.UI.Library;
using Wox.Plugin;
using Xunit;

namespace Community.PowerToys.Run.Plugin.Append.Tests
{
    public sealed class MainPluginTests : IDisposable
    {
        private readonly string _tempDir;

        public MainPluginTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "PowerToysRunAppendMainTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        [Fact]
        public void UpdateSettings_WithCrDelimitedTextValue_AppendsAndClosesWindow()
        {
            var todoPath = Path.Combine(_tempDir, "todo.md");
            var logPath = Path.Combine(_tempDir, "log.md");
            using var plugin = new Main();

            plugin.UpdateSettings(new PowerLauncherPluginSettings
            {
                AdditionalOptions =
                [
                    new PluginAdditionalOption
                    {
                        Key = "PrefixMappings",
                        PluginOptionType = PluginAdditionalOption.AdditionalOptionType.MultilineTextbox,
                        TextValue = $"todo={todoPath}\rlog={logPath}",
                    },
                    new PluginAdditionalOption
                    {
                        Key = "IncludeTimestamp",
                        PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
                        Value = false,
                    },
                    new PluginAdditionalOption
                    {
                        Key = "AutoCreateFile",
                        PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
                        Value = true,
                    },
                ],
            });

            var results = plugin.Query(new Query(">> todo buy coffee", ">>"));
            var item = Assert.Single(results);
            Assert.True(item.DisableUsageBasedScoring);

            var shouldClose = item.Action(new ActionContext());

            Assert.True(shouldClose);
            Assert.Equal("buy coffee\r\n", File.ReadAllText(todoPath));
        }

        [Fact]
        public void UpdateSettings_WithMultilineListFallback_WorksWhenTextValueNull()
        {
            var inboxPath = Path.Combine(_tempDir, "inbox.md");
            var opt = new PluginAdditionalOption
            {
                Key = "PrefixMappings",
                PluginOptionType = PluginAdditionalOption.AdditionalOptionType.MultilineTextbox,
                TextValueAsMultilineList = [$"note={inboxPath}"],
            };
            using var plugin = new Main();

            plugin.UpdateSettings(new PowerLauncherPluginSettings
            {
                AdditionalOptions = [opt],
            });

            var results = plugin.Query(new Query(">> note hello", ">>"));
            var item = Assert.Single(results);
            Assert.True(item.Action(new ActionContext()));
            Assert.Equal("hello\r\n", File.ReadAllText(inboxPath));
        }

        [Fact]
        public void Query_EmptyPrefixAndUnmatchedWithoutDefault_ReturnFalseOnEnter()
        {
            var todoPath = Path.Combine(_tempDir, "todo.md");
            using var plugin = new Main();
            plugin.UpdateSettings(new PowerLauncherPluginSettings
            {
                AdditionalOptions =
                [
                    new PluginAdditionalOption
                    {
                        Key = "PrefixMappings",
                        PluginOptionType = PluginAdditionalOption.AdditionalOptionType.MultilineTextbox,
                        TextValue = $"todo={todoPath}",
                    },
                ],
            });

            var emptyPrefixItem = Assert.Single(plugin.Query(new Query(">> todo", ">>")));
            Assert.False(emptyPrefixItem.Action(new ActionContext()));
            Assert.False(File.Exists(todoPath));
            Assert.Equal(3, plugin.LoadContextMenus(emptyPrefixItem).Count);

            var unmatchedItem = Assert.Single(plugin.Query(new Query(">> nope test", ">>")));
            Assert.False(unmatchedItem.Action(new ActionContext()));
            Assert.Empty(plugin.LoadContextMenus(unmatchedItem));
        }

        [Fact]
        public void PluginId_MatchesPluginJson()
        {
            var pluginJsonPath = Path.Combine(AppContext.BaseDirectory, "plugin.json");
            var json = File.ReadAllText(pluginJsonPath);
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var id = doc.RootElement.GetProperty("ID").GetString();

            Assert.Equal(Main.PluginID, id);
            Assert.DoesNotContain("-", Main.PluginID);
        }
    }
}

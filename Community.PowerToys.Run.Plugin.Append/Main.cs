using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Community.PowerToys.Run.Plugin.Append.Properties;
using ManagedCommon;
using Microsoft.PowerToys.Settings.UI.Library;
using Wox.Plugin;

namespace Community.PowerToys.Run.Plugin.Append
{
    public sealed record FileContextData(string FilePath);

    public class Main : IPlugin, IPluginI18n, IContextMenu, ISettingProvider, IReloadable, IDisposable
    {
        private const string PrefixMappingsKey = "PrefixMappings";
        private const string DefaultFilePathKey = "DefaultFilePath";
        private const string IncludeTimestampKey = "IncludeTimestamp";
        private const string AutoCreateFileKey = "AutoCreateFile";

        public static string PluginID => "B8F4E2D19C7A46B3A5E0D21F8C3A9E47";

        private AppendSettings _settings = AppendSettings.Empty;
        private PluginInitContext? _context;
        private string _iconPath = "Images/Append.dark.png";
        private bool _disposed;

        public string Name => Resources.plugin_name;

        public string Description => Resources.plugin_description;

        public IEnumerable<PluginAdditionalOption> AdditionalOptions =>
        [
            new PluginAdditionalOption
            {
                PluginOptionType = PluginAdditionalOption.AdditionalOptionType.MultilineTextbox,
                Key = PrefixMappingsKey,
                DisplayLabel = Resources.setting_prefix_mappings_label,
                DisplayDescription = Resources.setting_prefix_mappings_description,
                PlaceholderText = Resources.setting_prefix_mappings_placeholder,
                TextValue = string.Empty,
            },
            new PluginAdditionalOption
            {
                PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Textbox,
                Key = DefaultFilePathKey,
                DisplayLabel = Resources.setting_default_file_label,
                DisplayDescription = Resources.setting_default_file_description,
                PlaceholderText = Resources.setting_default_file_placeholder,
                TextValue = string.Empty,
            },
            new PluginAdditionalOption
            {
                PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
                Key = IncludeTimestampKey,
                DisplayLabel = Resources.setting_include_timestamp_label,
                DisplayDescription = Resources.setting_include_timestamp_description,
                Value = false,
            },
            new PluginAdditionalOption
            {
                PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
                Key = AutoCreateFileKey,
                DisplayLabel = Resources.setting_auto_create_file_label,
                DisplayDescription = Resources.setting_auto_create_file_description,
                Value = true,
            },
        ];

        public void UpdateSettings(PowerLauncherPluginSettings settings)
        {
            var options = settings?.AdditionalOptions;
            var mappingsOption = options?.FirstOrDefault(x => x.Key == PrefixMappingsKey);
            var defaultFileOption = options?.FirstOrDefault(x => x.Key == DefaultFilePathKey);
            var includeTimestampOption = options?.FirstOrDefault(x => x.Key == IncludeTimestampKey);
            var autoCreateOption = options?.FirstOrDefault(x => x.Key == AutoCreateFileKey);

            _settings = AppendConfigParser.Parse(
                mappingsOption?.TextValue,
                mappingsOption?.TextValueAsMultilineList,
                defaultFileOption?.TextValue,
                includeTimestampOption?.Value ?? false,
                autoCreateOption?.Value ?? true);
        }

        public List<Result> Query(Query query)
        {
            ArgumentNullException.ThrowIfNull(query);

            var items = AppendQueryParser.Resolve(query.Search, _settings);
            var results = new List<Result>(items.Count);

            foreach (var item in items)
            {
                results.Add(CreateResult(query, item));
            }

            return results;
        }

        public List<ContextMenuResult> LoadContextMenus(Result selectedResult)
        {
            if (selectedResult?.ContextData is not FileContextData fileData)
            {
                return new List<ContextMenuResult>(0);
            }

            var filePath = fileData.FilePath;
            return
            [
                new ContextMenuResult
                {
                    PluginName = Name,
                    Title = Resources.context_open_file,
                    Glyph = "\xE8E5",
                    FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                    AcceleratorKey = Key.O,
                    AcceleratorModifiers = ModifierKeys.Control,
                    Action = _ => OpenFile(filePath),
                },
                new ContextMenuResult
                {
                    PluginName = Name,
                    Title = Resources.context_reveal_file,
                    Glyph = "\xE838",
                    FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                    AcceleratorKey = Key.O,
                    AcceleratorModifiers = ModifierKeys.Control | ModifierKeys.Shift,
                    Action = _ => RevealFile(filePath),
                },
                new ContextMenuResult
                {
                    PluginName = Name,
                    Title = Resources.context_copy_path,
                    Glyph = "\xE8C8",
                    FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                    AcceleratorKey = Key.C,
                    AcceleratorModifiers = ModifierKeys.Control,
                    Action = _ => CopyPath(filePath),
                },
            ];
        }

        public void Init(PluginInitContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            if (_context.API is not null)
            {
                _context.API.ThemeChanged += OnThemeChanged;
                UpdateIconPath(_context.API.GetCurrentTheme());
            }
        }

        public string GetTranslatedPluginTitle() => Resources.plugin_name;

        public string GetTranslatedPluginDescription() => Resources.plugin_description;

        public Control CreateSettingPanel() => throw new NotImplementedException();

        public void ReloadData()
        {
            if (_context?.API is null)
            {
                return;
            }

            UpdateIconPath(_context.API.GetCurrentTheme());
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                if (_context?.API is not null)
                {
                    _context.API.ThemeChanged -= OnThemeChanged;
                }

                _disposed = true;
            }
        }

        private Result CreateResult(Query query, AppendQueryItem item)
        {
            var settings = _settings;

            return item.Kind switch
            {
                AppendQueryItemKind.AppendAction => new Result
                {
                    Title = string.Format(
                        CultureInfo.CurrentCulture,
                        Resources.result_append_title,
                        item.IsDefaultTarget ? Resources.result_default_target_name : item.Prefix,
                        item.Content),
                    SubTitle = string.Format(
                        CultureInfo.CurrentCulture,
                        Resources.result_append_subtitle,
                        item.TargetFilePath,
                        FileAppender.FormatLine(item.Content ?? string.Empty, settings.IncludeTimestamp)),
                    IcoPath = _iconPath,
                    Score = item.Score,
                    DisableUsageBasedScoring = true,
                    ContextData = item.TargetFilePath is not null ? new FileContextData(item.TargetFilePath) : null,
                    Action = _ => ExecuteAppend(item.TargetFilePath!, item.Content ?? string.Empty, settings),
                },
                AppendQueryItemKind.PrefixCompletion => new Result
                {
                    Title = string.Format(CultureInfo.CurrentCulture, Resources.result_complete_prefix_title, item.Prefix),
                    SubTitle = string.Format(CultureInfo.CurrentCulture, Resources.result_complete_prefix_subtitle, item.TargetFilePath),
                    IcoPath = _iconPath,
                    Score = item.Score,
                    DisableUsageBasedScoring = true,
                    ContextData = item.TargetFilePath is not null ? new FileContextData(item.TargetFilePath) : null,
                    Action = _ => CompleteQuery(query.ActionKeyword, item.CompletionText),
                },
                AppendQueryItemKind.EmptyPrefixPrompt => new Result
                {
                    Title = string.Format(
                        CultureInfo.CurrentCulture,
                        Resources.result_empty_prefix_title,
                        item.IsDefaultTarget ? Resources.result_default_target_name : item.Prefix),
                    SubTitle = string.Format(CultureInfo.CurrentCulture, Resources.result_empty_prefix_subtitle, item.TargetFilePath),
                    IcoPath = _iconPath,
                    Score = item.Score,
                    DisableUsageBasedScoring = true,
                    ContextData = item.TargetFilePath is not null ? new FileContextData(item.TargetFilePath) : null,
                    Action = _ => CompleteQuery(query.ActionKeyword, item.CompletionText),
                },
                AppendQueryItemKind.NoConfigHint => new Result
                {
                    Title = Resources.result_no_config_title,
                    SubTitle = Resources.result_no_config_subtitle,
                    IcoPath = _iconPath,
                    Score = item.Score,
                    DisableUsageBasedScoring = true,
                    Action = _ => false,
                },
                _ => new Result
                {
                    Title = string.Format(CultureInfo.CurrentCulture, Resources.result_no_match_title, item.Prefix ?? query.Search),
                    SubTitle = Resources.result_no_match_subtitle,
                    IcoPath = _iconPath,
                    Score = item.Score,
                    DisableUsageBasedScoring = true,
                    Action = _ => false,
                },
            };
        }

        private bool ExecuteAppend(string filePath, string content, AppendSettings settings)
        {
            var result = FileAppender.Append(filePath, content, settings.IncludeTimestamp, settings.AutoCreateFile);
            if (!result.Success)
            {
                _context?.API?.ShowMsg(Resources.error_append_failed_title, result.ErrorMessage ?? string.Empty, _iconPath);
                return false;
            }

            return true;
        }

        private bool CompleteQuery(string? actionKeyword, string? completionText)
        {
            if (string.IsNullOrEmpty(completionText))
            {
                return false;
            }

            var newQuery = string.IsNullOrEmpty(actionKeyword)
                ? completionText
                : $"{actionKeyword} {completionText}";
            _context?.API?.ChangeQuery(newQuery, requery: true);
            return false;
        }

        private bool OpenFile(string filePath)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true,
                });
                return true;
            }
            catch (Exception ex)
            {
                _context?.API?.ShowMsg(
                    Resources.plugin_name,
                    string.Format(CultureInfo.CurrentCulture, Resources.error_open_file_failed, ex.Message),
                    _iconPath);
                return false;
            }
        }

        private bool RevealFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"/select,\"{filePath}\"",
                        UseShellExecute = true,
                    });
                }
                else
                {
                    var directory = Path.GetDirectoryName(filePath);
                    if (string.IsNullOrEmpty(directory))
                    {
                        return false;
                    }

                    Process.Start(new ProcessStartInfo
                    {
                        FileName = directory,
                        UseShellExecute = true,
                    });
                }

                return true;
            }
            catch (Exception ex)
            {
                _context?.API?.ShowMsg(
                    Resources.plugin_name,
                    string.Format(CultureInfo.CurrentCulture, Resources.error_reveal_file_failed, ex.Message),
                    _iconPath);
                return false;
            }
        }

        private bool CopyPath(string filePath)
        {
            try
            {
                Clipboard.SetText(filePath);
                return true;
            }
            catch (Exception ex)
            {
                _context?.API?.ShowMsg(
                    Resources.plugin_name,
                    string.Format(CultureInfo.CurrentCulture, Resources.error_copy_path_failed, ex.Message),
                    _iconPath);
                return false;
            }
        }

        private void OnThemeChanged(Theme oldTheme, Theme newTheme)
        {
            UpdateIconPath(newTheme);
        }

        private void UpdateIconPath(Theme theme)
        {
            _iconPath = theme is Theme.Light or Theme.HighContrastWhite
                ? "Images/Append.light.png"
                : "Images/Append.dark.png";
        }
    }
}

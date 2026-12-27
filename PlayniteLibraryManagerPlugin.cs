
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

namespace PlayniteLibraryManager
{
    public class PlayniteLibraryManagerPlugin : GenericPlugin
    {
        public override Guid Id { get; } =
            Guid.Parse("B2F84A61-93D7-4C15-AE21-6D73F08C912A");

        private readonly PluginSettings settings;
        private readonly AutoExtractMonitor autoExtractMonitor;

        // Allows plugin windows to access the current settings.
        public static PluginSettings CurrentSettings { get; private set; }

        public PlayniteLibraryManagerPlugin(IPlayniteAPI api)
            : base(api)
        {
            settings = new PluginSettings(this);

            CurrentSettings = settings;

            autoExtractMonitor = new AutoExtractMonitor(
                () => settings.AutoExtractGames,
                HandleArchiveReady);

            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return settings;
        }

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            var view = new PluginSettingsView
            {
                DataContext = settings
            };

            return view;
        }
        public override IEnumerable<MainMenuItem> GetMainMenuItems(
            GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem
            {
                Description = "Add Web Game",
                MenuSection = "@Playnite Library Manager|Game Management",
                Action = (menuArgs) =>
                {
                    var window = new AddWebGameWindow();

                    if (window.ShowDialog() == true)
                    {
                        var game = new Game(window.GameName)
                        {
                            IsInstalled = false,
                            Links = new ObservableCollection<Link>
                            {
                                new Link(
                                    "Download Website",
                                    window.WebsiteUrl)
                            }
                        };

                        PlayniteApi.Database.Games.Add(game);

                        PlayniteApi.Dialogs.ShowMessage(
                            "Game added successfully!");
                    }
                }
            };

            yield return new MainMenuItem
            {
                Description = "Extractor Manager",
                MenuSection = "@Playnite Library Manager|Extraction Management",
                Action = (menuArgs) =>
                {
                    var window = new ExtractorManagerWindow();
                    window.ShowDialog();
                }
            };
        }

        public override IEnumerable<GameMenuItem> GetGameMenuItems(
            GetGameMenuItemsArgs args)
        {
            if (args.Games == null || args.Games.Count != 1)
                yield break;

            Game game = args.Games[0];

            if (game.Links != null &&
                game.Links.Any(x => x.Name == "Download Website"))
            {
                yield return new GameMenuItem
                {
                    Description = "Manage Web Game",
                    MenuSection = "Playnite Library Manager",
                    Action = (menuArgs) =>
                    {
                        Game selectedGame =
                            menuArgs.Games.FirstOrDefault();

                        if (selectedGame != null)
                        {
                            var window = new WebGameManagementWindow(
                                selectedGame,
                                PlayniteApi);

                            window.ShowDialog();
                        }
                    }
                };
            }

            AutoExtractGameSettings gameSettings =
                GetGameSettings(game);

            yield return new GameMenuItem
            {
                Description = gameSettings.Enabled
                    ? "☑ Auto Extract"
                    : "☐ Auto Extract",

                MenuSection = "Playnite Library Manager",

                Action = (menuArgs) =>
                {
                    Game selectedGame =
                        menuArgs.Games.FirstOrDefault();

                    if (selectedGame == null)
                        return;

                    var selectedSettings =
                        GetGameSettings(selectedGame);

                    if (!selectedSettings.Enabled)
                    {
                        string fileName =
                            PromptForArchiveFileName(
                                selectedSettings.ArchiveFileName);

                        if (string.IsNullOrWhiteSpace(fileName))
                            return;

                        if (fileName != Path.GetFileName(fileName))
                        {
                            PlayniteApi.Dialogs.ShowMessage(
                                "Enter only the archive filename, not a folder path.");

                            return;
                        }

                        string downloadFolder =
                            PromptForDownloadFolder(
                                selectedSettings.DownloadFolder);

                        if (string.IsNullOrWhiteSpace(downloadFolder))
                            return;

                        if (!Directory.Exists(downloadFolder))
                        {
                            PlayniteApi.Dialogs.ShowMessage(
                                "The selected download folder does not exist.");

                            return;
                        }

                        selectedSettings.ArchiveFileName = fileName;
                        selectedSettings.DownloadFolder = downloadFolder;
                        selectedSettings.Enabled = true;

                        SaveSettings();

                        PlayniteApi.Dialogs.ShowMessage(
                            "Auto Extract enabled!\n\n" +
                            "Archive: " + fileName +
                            "\nDownload location: " + downloadFolder);
                    }
                    else
                    {
                        selectedSettings.Enabled = false;

                        SaveSettings();

                        PlayniteApi.Dialogs.ShowMessage(
                            "Auto Extract disabled.");
                    }
                }
            };
        }

        private string PromptForArchiveFileName(string currentFileName)
        {
            var window = new Window
            {
                Title = "Set Exact Archive Filename",
                Width = 420,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(
                    Color.FromRgb(35, 35, 35)),
                Foreground = Brushes.White
            };

            var panel = new StackPanel
            {
                Margin = new Thickness(18)
            };

            panel.Children.Add(new TextBlock
            {
                Text = "Enter the exact archive filename:",
                Margin = new Thickness(0, 0, 0, 10),
                Foreground = Brushes.White
            });

            var input = new TextBox
            {
                Text = currentFileName ?? "",
                Height = 28,
                Margin = new Thickness(0, 0, 0, 15)
            };

            panel.Children.Add(input);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var saveButton = new Button
            {
                Content = "Save",
                Width = 85,
                Height = 28,
                Margin = new Thickness(5)
            };

            var cancelButton = new Button
            {
                Content = "Cancel",
                Width = 85,
                Height = 28,
                Margin = new Thickness(5)
            };

            saveButton.Click += (sender, args) =>
            {
                if (string.IsNullOrWhiteSpace(input.Text))
                {
                    MessageBox.Show("Please enter a filename.");
                    return;
                }

                window.DialogResult = true;
                window.Close();
            };

            cancelButton.Click += (sender, args) =>
            {
                window.DialogResult = false;
                window.Close();
            };

            buttons.Children.Add(saveButton);
            buttons.Children.Add(cancelButton);

            panel.Children.Add(buttons);
            window.Content = panel;

            return window.ShowDialog() == true
                ? input.Text.Trim()
                : null;
        }

        private string PromptForDownloadFolder(string previousFolder)
        {
            var window = new Window
            {
                Title = "Set Download Location",
                Width = 540,
                Height = 240,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(
                    Color.FromRgb(35, 35, 35)),
                Foreground = Brushes.White
            };

            var panel = new StackPanel
            {
                Margin = new Thickness(18)
            };

            panel.Children.Add(new TextBlock
            {
                Text = "Select the folder where this game's archive will be downloaded:",
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var folderInput = new TextBox
            {
                Text = previousFolder ?? "",
                Height = 30,
                Margin = new Thickness(0, 0, 0, 12)
            };

            panel.Children.Add(folderInput);

            var browseButton = new Button
            {
                Content = "Browse...",
                Width = 90,
                Height = 30,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 15)
            };

            browseButton.Click += (sender, args) =>
            {
                string selectedFolder =
                    PlayniteApi.Dialogs.SelectFolder();

                if (!string.IsNullOrWhiteSpace(selectedFolder))
                {
                    folderInput.Text = selectedFolder;
                }
            };

            panel.Children.Add(browseButton);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var saveButton = new Button
            {
                Content = "Confirm",
                Width = 85,
                Height = 30,
                Margin = new Thickness(5)
            };

            var cancelButton = new Button
            {
                Content = "Cancel",
                Width = 85,
                Height = 30,
                Margin = new Thickness(5)
            };

            saveButton.Click += (sender, args) =>
            {
                if (string.IsNullOrWhiteSpace(folderInput.Text))
                {
                    MessageBox.Show(
                        "Please select a download folder.");

                    return;
                }

                if (!Directory.Exists(folderInput.Text.Trim()))
                {
                    MessageBox.Show(
                        "The selected folder does not exist.");

                    return;
                }

                window.DialogResult = true;
                window.Close();
            };

            cancelButton.Click += (sender, args) =>
            {
                window.DialogResult = false;
                window.Close();
            };

            buttons.Children.Add(saveButton);
            buttons.Children.Add(cancelButton);

            panel.Children.Add(buttons);

            window.Content = panel;

            return window.ShowDialog() == true
                ? folderInput.Text.Trim()
                : null;
        }

        private AutoExtractGameSettings GetGameSettings(Game game)
        {
            string gameId = game.Id.ToString();

            if (!settings.AutoExtractGames.ContainsKey(gameId))
            {
                settings.AutoExtractGames[gameId] =
                    new AutoExtractGameSettings();
            }

            return settings.AutoExtractGames[gameId];
        }

        private void SaveSettings()
        {
            settings.EndEdit();
        }

        private void HandleArchiveReady(
            string gameId,
            string archivePath,
            AutoExtractGameSettings gameSettings)
        {
            Application.Current.Dispatcher.BeginInvoke(
                new Action(async () =>
                {
                    ExtractionProgressWindow progressWindow = null;

                    try
                    {
                        var prompt = new AutoExtractPromptWindow(
                            Path.GetFileName(archivePath));

                        prompt.ShowDialog();

                        if (!prompt.ShouldExtract)
                        {
                            PlayniteApi.Dialogs.ShowMessage(
                                "Automatic extraction cancelled.");

                            return;
                        }

                        string extension =
                            Path.GetExtension(archivePath)
                                .ToLowerInvariant();

                        string defaultName =
                            settings.GetDefaultExtractorForExtension(
                                extension);

                        DetectedExtractor selectedExtractor = null;

                        var availableExtractors =
                            ExtractorDiscovery.DetectAll();

                        if (!string.IsNullOrWhiteSpace(defaultName))
                        {
                            selectedExtractor =
                                availableExtractors.FirstOrDefault(x =>
                                    string.Equals(
                                        x.Name,
                                        defaultName,
                                        StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(
                                        x.ExecutablePath,
                                        defaultName,
                                        StringComparison.OrdinalIgnoreCase));
                        }

                        if (selectedExtractor == null)
                        {
                            var selectionWindow =
                                new ExtractorSelectionWindow(extension);

                            if (selectionWindow.ShowDialog() != true)
                            {
                                PlayniteApi.Dialogs.ShowMessage(
                                    "Extractor selection cancelled.");

                                return;
                            }

                            selectedExtractor =
                                selectionWindow.SelectedExtractor;

                            if (selectedExtractor == null)
                                return;

                            if (selectionWindow.MakeDefault)
                            {
                                settings.SetDefaultExtractorForExtension(
                                    extension,
                                    selectedExtractor.Name);
                            }
                        }

                        string extractionLocation =
                            settings.DefaultExtractionLocation;

                        if (string.IsNullOrWhiteSpace(extractionLocation) ||
                            !Directory.Exists(extractionLocation))
                        {
                            PlayniteApi.Dialogs.ShowMessage(
                                "Please select the default extraction location.");

                            extractionLocation =
                                PlayniteApi.Dialogs.SelectFolder();

                            if (string.IsNullOrWhiteSpace(extractionLocation))
                            {
                                PlayniteApi.Dialogs.ShowMessage(
                                    "Extraction cancelled. No extraction folder selected.");

                                return;
                            }

                            settings.DefaultExtractionLocation =
                                extractionLocation;

                            SaveSettings();
                        }

                        Directory.CreateDirectory(extractionLocation);

                        if (selectedExtractor.IsWindowsBuiltIn)
                        {
                            progressWindow =
                                new ExtractionProgressWindow(
                                    selectedExtractor.Name);

                            progressWindow.Show();
                        }

                        var currentProgressWindow = progressWindow;

                        var result = await Task.Run(() =>
                        {
                            bool extracted =
                                AutoExtractEngine.Extract(
                                    archivePath,
                                    extractionLocation,
                                    selectedExtractor,
                                    currentProgressWindow,
                                    out string extractionMessage);

                            return new
                            {
                                Success = extracted,
                                Message = extractionMessage
                            };
                        });

                        if (progressWindow != null)
                        {
                            progressWindow.Close();
                            progressWindow = null;
                        }

                        PlayniteApi.Dialogs.ShowMessage(result.Message);

                        if (!result.Success)
                            return;

                        if (settings.DeleteArchiveAfterExtraction)
                        {
                            try
                            {
                                File.Delete(archivePath);
                            }
                            catch (Exception ex)
                            {
                                PlayniteApi.Dialogs.ShowMessage(
                                    "Could not delete archive:\n" +
                                    ex.Message);
                            }
                        }

                        if (settings.OpenFolderAfterExtraction)
                        {
                            string folder = Path.Combine(
                                extractionLocation,
                                Path.GetFileNameWithoutExtension(
                                    archivePath));

                            if (Directory.Exists(folder))
                            {
                                Process.Start(
                                    "explorer.exe",
                                    folder);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        PlayniteApi.Dialogs.ShowMessage(
                            "Automatic extraction error:\n" +
                            ex.Message);
                    }
                    finally
                    {
                        if (progressWindow != null)
                        {
                            try
                            {
                                progressWindow.Close();
                            }
                            catch
                            {
                            }
                        }

                        try
                        {
                            DisableAutoExtract(gameId);
                        }
                        finally
                        {
                            autoExtractMonitor.CompleteProcessing(gameId);
                        }
                    }
                }));
        }

        private void DisableAutoExtract(string gameId)
        {
            if (settings.AutoExtractGames.ContainsKey(gameId))
            {
                settings.AutoExtractGames[gameId].Enabled = false;
                SaveSettings();
            }
        }

        public override IEnumerable<InstallController> GetInstallActions(
            GetInstallActionsArgs args)
        {
            if (args.Game.Links == null ||
                !args.Game.Links.Any(
                    x => x.Name == "Download Website"))
            {
                yield break;
            }

            yield return new WebGameInstallController(
                args.Game,
                PlayniteApi,
                settings);
        }
    }
}

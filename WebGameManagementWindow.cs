
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Playnite.SDK;
using Playnite.SDK.Models;

using FolderBrowserDialog = System.Windows.Forms.FolderBrowserDialog;
using FormsDialogResult = System.Windows.Forms.DialogResult;

namespace PlayniteLibraryManager
{
    public class WebGameManagementWindow : Window
    {
        private readonly Game game;
        private readonly IPlayniteAPI api;

        private readonly Brush windowBrush =
            new SolidColorBrush(Color.FromRgb(35, 35, 35));

        private readonly Brush foregroundBrush =
            Brushes.White;

        private readonly Brush accentBrush =
            Brushes.Gray;

        private readonly Brush buttonBrush =
            new SolidColorBrush(Color.FromRgb(55, 55, 55));

        private readonly Brush inputBrush =
            new SolidColorBrush(Color.FromRgb(48, 48, 48));

        private readonly Brush inputForegroundBrush =
            Brushes.White;

        private readonly Brush mutedBrush =
            Brushes.LightGray;

        private TextBox nameBox;
        private TextBox websiteBox;
        private TextBlock statusText;

        public WebGameManagementWindow(
            Game selectedGame,
            IPlayniteAPI playniteApi)
        {
            game = selectedGame;
            api = playniteApi;

            Title = "Manage Web Game";
            Width = 530;
            Height = 760;

            WindowStartupLocation =
                WindowStartupLocation.CenterScreen;

            ResizeMode = ResizeMode.NoResize;

            Background = windowBrush;
            Foreground = foregroundBrush;

            BuildInterface();
            UpdateStatus();
        }

        private void BuildInterface()
        {
            var panel = new StackPanel
            {
                Margin = new Thickness(25)
            };

            panel.Children.Add(new TextBlock
            {
                Text = "Manage Web Game",
                FontSize = 22,
                FontWeight = FontWeights.SemiBold,
                Foreground = foregroundBrush,
                Margin = new Thickness(0, 0, 0, 15)
            });

            statusText = new TextBlock
            {
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 18)
            };

            panel.Children.Add(statusText);

            AddLabel(panel, "Game Name");

            nameBox = CreateTextBox(game.Name);
            panel.Children.Add(nameBox);

            AddLabel(panel, "Download Website");

            var websiteLink = game.Links?.FirstOrDefault(
                x => x.Name == "Download Website");

            websiteBox = CreateTextBox(
                websiteLink?.Url ?? "");

            panel.Children.Add(websiteBox);

            AddButton(panel, "Open Download Website",
                OpenWebsite);

            AddButton(panel, "Open Installation Folder",
                OpenInstallationFolder);

            AddButton(panel, "Set or Repair Game EXE",
                SetOrRepairGameExe);

            AddButton(panel, "Change Installation Location",
                ChangeInstallationLocation);

            AddButton(panel, "Uninstall Game (Keep Files)",
                UninstallGameKeepFiles);

            AddButton(panel, "Uninstall Game (Delete Files)",
                UninstallGame);

            AddButton(panel, "Remove Web Game from Library",
                RemoveGame);

            // Bottom action buttons
            var bottomButtonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 15, 0, 0)
            };

            var saveButton = CreateButton("Save Changes");
            saveButton.Width = 125;
            saveButton.Height = 36;
            saveButton.Margin = new Thickness(0, 0, 10, 0);

            saveButton.Click += (sender, args) =>
            {
                SaveChanges();
            };

            var cancelButton = CreateButton("Cancel");
            cancelButton.Width = 110;
            cancelButton.Height = 36;

            cancelButton.Click += (sender, args) => Close();

            bottomButtonPanel.Children.Add(saveButton);
            bottomButtonPanel.Children.Add(cancelButton);

            panel.Children.Add(bottomButtonPanel);

            Content = new ScrollViewer
            {
                Background = windowBrush,
                VerticalScrollBarVisibility =
                    ScrollBarVisibility.Auto,
                Content = panel
            };
        }

        private TextBox CreateTextBox(string value)
        {
            return new TextBox
            {
                Text = value,
                Height = 32,
                FontSize = 14,
                Padding = new Thickness(7),
                Margin = new Thickness(0, 5, 0, 15),
                Background = inputBrush,
                Foreground = inputForegroundBrush,
                BorderBrush = SystemColors.ActiveBorderBrush
            };
        }

        private Button CreateButton(string text)
        {
            return new Button
            {
                Content = text,
                Background = buttonBrush,
                Foreground = foregroundBrush,
                BorderBrush = accentBrush,
                Padding = new Thickness(8, 4, 8, 4),
                Cursor = System.Windows.Input.Cursors.Hand
            };
        }

        private void UpdateStatus()
        {
            statusText.Text = game.IsInstalled
                ? "Status: INSTALLED"
                : "Status: NOT INSTALLED";

            statusText.Foreground = game.IsInstalled
                ? Brushes.LightGreen
                : Brushes.DarkOrange;
        }

        private void AddLabel(StackPanel panel, string text)
        {
            panel.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = 13,
                Foreground = foregroundBrush,
                FontWeight = FontWeights.SemiBold
            });
        }

        private void AddButton(
            StackPanel panel,
            string text,
            Action action)
        {
            var button = CreateButton(text);

            button.Height = 36;
            button.Margin = new Thickness(0, 5, 0, 5);

            button.HorizontalContentAlignment =
                HorizontalAlignment.Center;

            button.Click += (sender, args) => action();

            panel.Children.Add(button);
        }

        private bool SaveChanges()
        {
            string newName = nameBox.Text.Trim();
            string newWebsite = websiteBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(newName))
            {
                MessageBox.Show("Game name cannot be empty.");
                return false;
            }

            Uri websiteUri;

            if (!Uri.TryCreate(
                newWebsite,
                UriKind.Absolute,
                out websiteUri) ||
                (websiteUri.Scheme != Uri.UriSchemeHttp &&
                 websiteUri.Scheme != Uri.UriSchemeHttps))
            {
                MessageBox.Show(
                    "Enter a valid HTTP or HTTPS website URL.");

                return false;
            }

            try
            {
                game.Name = newName;

                if (game.Links == null)
                {
                    game.Links =
                        new ObservableCollection<Link>();
                }

                var oldLinks = game.Links
                    .Where(x => x.Name == "Download Website")
                    .ToList();

                foreach (var link in oldLinks)
                {
                    game.Links.Remove(link);
                }

                game.Links.Add(
                    new Link("Download Website", newWebsite));

                api.Database.Games.Update(game);

                MessageBox.Show(
                    "Game details saved successfully!");

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to save changes:\n\n" + ex.Message);

                return false;
            }
        }

        private void OpenWebsite()
        {
            if (!SaveChanges())
                return;

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = websiteBox.Text.Trim(),
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to open website:\n\n" + ex.Message);
            }
        }

        private void OpenInstallationFolder()
        {
            try
            {
                string folder = game.InstallDirectory;

                if (string.IsNullOrWhiteSpace(folder) ||
                    !Directory.Exists(folder))
                {
                    MessageBox.Show(
                        "Installation folder does not exist.");

                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = folder,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to open installation folder:\n\n" +
                    ex.Message);
            }
        }

        private void SetOrRepairGameExe()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select or Repair Game Executable",
                Filter = "Game Executable (*.exe)|*.exe",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                SetGameExecutable(dialog.FileName);

                MessageBox.Show(
                    "Game executable set successfully!\n\n" +
                    "Play action and installation location updated.",
                    "Game EXE Updated",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to update game executable:\n\n" +
                    ex.Message);
            }
        }

        private void SetGameExecutable(string exePath)
        {
            string installFolder =
                Path.GetDirectoryName(exePath);

            if (game.GameActions == null)
            {
                game.GameActions =
                    new ObservableCollection<GameAction>();
            }

            var oldActions = game.GameActions
                .Where(x => x.IsPlayAction)
                .ToList();

            foreach (var action in oldActions)
            {
                game.GameActions.Remove(action);
            }

            game.GameActions.Add(new GameAction
            {
                Name = "Play",
                Type = GameActionType.File,
                Path = exePath,
                WorkingDir = installFolder,
                IsPlayAction = true,
                TrackingMode = TrackingMode.Default
            });

            game.InstallDirectory = installFolder;
            game.IsInstalled = true;

            api.Database.Games.Update(game);

            UpdateStatus();
        }

        private void CopyDirectory(
            string source,
            string destination)
        {
            Directory.CreateDirectory(destination);

            foreach (string file in Directory.GetFiles(source))
            {
                string destinationFile = Path.Combine(
                    destination,
                    Path.GetFileName(file));

                File.Copy(file, destinationFile, false);
            }

            foreach (string directory in
                Directory.GetDirectories(source))
            {
                string destinationDirectory = Path.Combine(
                    destination,
                    Path.GetFileName(directory));

                CopyDirectory(
                    directory,
                    destinationDirectory);
            }
        }

        private void ChangeInstallationLocation()
        {
            if (!game.IsInstalled ||
                string.IsNullOrWhiteSpace(game.InstallDirectory) ||
                !Directory.Exists(game.InstallDirectory))
            {
                MessageBox.Show(
                    "No valid installation folder was found.");

                return;
            }

            string source = Path.GetFullPath(game.InstallDirectory)
                .TrimEnd(Path.DirectorySeparatorChar);

            var dialog = new FolderBrowserDialog
            {
                Description =
                    "Select the destination parent folder for this game.",
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog() != FormsDialogResult.OK)
                return;

            string destinationParent =
                Path.GetFullPath(dialog.SelectedPath);

            string folderName = Path.GetFileName(source);

            string destination = Path.Combine(
                destinationParent,
                folderName);

            if (string.Equals(
                source,
                destination.TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "The game is already in this location.");

                return;
            }

            if (destination.StartsWith(
                source + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "You cannot move a folder inside itself.");

                return;
            }

            if (Directory.Exists(destination) ||
                File.Exists(destination))
            {
                MessageBox.Show(
                    "A folder or file with the same name already exists " +
                    "at the destination.");

                return;
            }

            var playAction = game.GameActions?
                .FirstOrDefault(x => x.IsPlayAction);

            if (playAction == null ||
                string.IsNullOrWhiteSpace(playAction.Path))
            {
                MessageBox.Show(
                    "No Play EXE action was found. Set or repair the game EXE first.");

                return;
            }

            string oldExePath = Path.GetFullPath(playAction.Path);

            if (!oldExePath.StartsWith(
                source + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "The game EXE is outside the installation folder. " +
                    "Automatic relocation is not safe.");

                return;
            }

            string relativeExePath =
                oldExePath.Substring(source.Length)
                    .TrimStart(Path.DirectorySeparatorChar);

            string newExePath = Path.Combine(
                destination,
                relativeExePath);

            var confirmation = MessageBox.Show(
                "Move the entire game folder?\n\n" +
                "From:\n" + source +
                "\n\nTo:\n" + destination +
                "\n\nThe game will remain installed.",
                "Change Installation Location",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
                return;

            bool copiedAcrossDrives = false;

            try
            {
                string sourceRoot = Path.GetPathRoot(source);
                string destinationRoot =
                    Path.GetPathRoot(destination);

                if (string.Equals(
                    sourceRoot,
                    destinationRoot,
                    StringComparison.OrdinalIgnoreCase))
                {
                    Directory.Move(source, destination);
                }
                else
                {
                    CopyDirectory(source, destination);
                    copiedAcrossDrives = true;
                }

                playAction.Path = newExePath;
                playAction.WorkingDir =
                    Path.GetDirectoryName(newExePath);

                game.InstallDirectory = destination;

                api.Database.Games.Update(game);

                if (copiedAcrossDrives)
                {
                    Directory.Delete(source, true);
                }

                UpdateStatus();

                MessageBox.Show(
                    "Game moved successfully!\n\n" +
                    "New location:\n" + destination);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to complete the move:\n\n" +
                    ex.Message +
                    "\n\nCheck both folders before trying again.");
            }
        }

        private bool IsSafeInstallationFolder(string folder)
        {
            string fullPath = Path.GetFullPath(folder)
                .TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar);

            string root = Path.GetPathRoot(fullPath)
                .TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar);

            if (string.Equals(
                fullPath,
                root,
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string[] protectedFolders =
            {
                Environment.GetFolderPath(
                    Environment.SpecialFolder.Windows),

                Environment.GetFolderPath(
                    Environment.SpecialFolder.ProgramFiles),

                Environment.GetFolderPath(
                    Environment.SpecialFolder.ProgramFilesX86),

                Environment.GetFolderPath(
                    Environment.SpecialFolder.UserProfile)
            };

            foreach (string protectedFolder in protectedFolders)
            {
                if (string.IsNullOrWhiteSpace(protectedFolder))
                    continue;

                string protectedPath =
                    Path.GetFullPath(protectedFolder)
                        .TrimEnd(
                            Path.DirectorySeparatorChar,
                            Path.AltDirectorySeparatorChar);

                if (string.Equals(
                    fullPath,
                    protectedPath,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (protectedPath.StartsWith(
                    fullPath + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        private void UninstallGameKeepFiles()
        {
            if (!game.IsInstalled)
            {
                MessageBox.Show(
                    "This game is already marked as not installed.");

                return;
            }

            string folder = game.InstallDirectory;

            if (string.IsNullOrWhiteSpace(folder) ||
                !Directory.Exists(folder))
            {
                MessageBox.Show(
                    "The installation folder could not be found.");

                return;
            }

            var result = MessageBox.Show(
                "The game will be marked as NOT INSTALLED in Playnite.\n\n" +
                "All game files will remain untouched at:\n\n" +
                folder +
                "\n\nYou can set the EXE again later to mark it as installed.\n\n" +
                "Continue?",
                "Uninstall Game (Keep Files)",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                if (game.GameActions != null)
                {
                    var playActions = game.GameActions
                        .Where(x => x.IsPlayAction)
                        .ToList();

                    foreach (var action in playActions)
                    {
                        game.GameActions.Remove(action);
                    }
                }

                game.InstallDirectory = null;
                game.IsInstalled = false;

                api.Database.Games.Update(game);

                UpdateStatus();

                MessageBox.Show(
                    "Game marked as NOT INSTALLED.\n\n" +
                    "Your game files have not been deleted.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to update game status:\n\n" +
                    ex.Message);
            }
        }

        private void UninstallGame()
        {
            string folder = game.InstallDirectory;

            if (string.IsNullOrWhiteSpace(folder))
            {
                MessageBox.Show(
                    "No installation folder is assigned to this game.");

                return;
            }

            string fullFolder;

            try
            {
                fullFolder = Path.GetFullPath(folder);
            }
            catch
            {
                MessageBox.Show(
                    "The installation folder path is invalid.");

                return;
            }

            if (!IsSafeInstallationFolder(fullFolder))
            {
                MessageBox.Show(
                    "For safety, this folder cannot be deleted:\n\n" +
                    fullFolder);

                return;
            }

            var result = MessageBox.Show(
                "This will permanently delete the entire installation folder:\n\n" +
                fullFolder +
                "\n\nThe game entry and download website will remain in Playnite.\n\n" +
                "Continue?",
                "Uninstall Game",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                if (Directory.Exists(fullFolder))
                {
                    Directory.Delete(fullFolder, true);
                }
                else if (File.Exists(fullFolder))
                {
                    File.Delete(fullFolder);
                }

                if (game.GameActions != null)
                {
                    var playActions = game.GameActions
                        .Where(x => x.IsPlayAction)
                        .ToList();

                    foreach (var action in playActions)
                    {
                        game.GameActions.Remove(action);
                    }
                }

                game.InstallDirectory = null;
                game.IsInstalled = false;

                api.Database.Games.Update(game);

                UpdateStatus();

                MessageBox.Show(
                    "Game uninstalled successfully.\n\n" +
                    "Installation files were deleted.\n" +
                    "The game remains in your Playnite library.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Uninstallation failed:\n\n" +
                    ex.Message +
                    "\n\nCheck the installation folder before trying again.");
            }
        }

        private void RemoveGame()
        {
            var result = MessageBox.Show(
                "Are you sure you want to remove this Web Game?\n\n" +
                "This removes the game entry from Playnite's library.\n" +
                "It does not delete downloaded or installed files.",
                "Remove Web Game",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                api.Database.Games.Remove(game);

                MessageBox.Show(
                    "Web Game removed from Playnite successfully.");

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to remove Web Game:\n\n" + ex.Message);
            }
        }
    }
}

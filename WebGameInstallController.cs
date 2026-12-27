
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

namespace PlayniteLibraryManager
{
    public class WebGameInstallController : InstallController
    {
        private readonly IPlayniteAPI api;
        private readonly PluginSettings settings;

        public WebGameInstallController(
     Game game,
     IPlayniteAPI playniteApi,
     PluginSettings settings)
     : base(game)
        {
            api = playniteApi;
            this.settings = settings;
        }

        public override void Install(InstallActionArgs args)
        {
            var window = new InstallOptionsWindow();

            if (window.ShowDialog() != true)
            {
                CancelInstallation();
                return;
            }

            switch (window.SelectedAction)
            {
                case InstallChoice.OpenDownloadSite:
                    OpenDownloadSite();
                    break;

                case InstallChoice.ExtractFile:
                    ExtractArchive();
                    break;

                case InstallChoice.SelectExe:
                    SelectGameExe();
                    break;
            }
        }

        private void CancelInstallation()
        {
            InvokeOnInstallationCancelled(
                new GameInstallationCancelledEventArgs());
        }

        private void OpenDownloadSite()
        {
            try
            {
                var link = Game.Links?.FirstOrDefault(
                    x => x.Name == "Download Website");

                if (link == null)
                {
                    MessageBox.Show("Download website not found.");
                }
                else
                {
                    Process.Start(new ProcessStartInfo(link.Url)
                    {
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
            finally
            {
                CancelInstallation();
            }
        }


        private void ExtractArchive()
        {
            try
            {
                var dialog = new OpenFileDialog
                {
                    Title = "Select Game Archive",
                    Filter =
                        "Archive files|" +
                        "*.zip;*.rar;*.7z;*.tar;*.gz;*.bz2;*.xz;" +
                        "*.cab;*.iso;*.daa;*.bin;*.nrg;*.cue;*.mdf;*.mds;*.img|" +
                        "All files|*.*",
                    CheckFileExists = true
                };

                if (dialog.ShowDialog() != true)
                {
                    CancelInstallation();
                    return;
                }

                string archivePath = dialog.FileName;

                string extension =
                    Path.GetExtension(archivePath).ToLowerInvariant();

                DetectedExtractor extractor = null;

                // Read the default saved for this particular extension.
                string defaultName =
                    settings.GetDefaultExtractorForExtension(extension);

                // Try to find the saved extractor.
                if (!string.IsNullOrWhiteSpace(defaultName))
                {
                    extractor = FindDefaultExtractor(
                        defaultName,
                        extension);
                }

                // Ask the user if no saved default exists or it is unavailable.
                if (extractor == null)
                {
                    var selector = new ExtractorSelectionWindow(extension);

                    if (selector.ShowDialog() != true ||
                        selector.SelectedExtractor == null)
                    {
                        CancelInstallation();
                        return;
                    }

                    extractor = selector.SelectedExtractor;

                    // Save the choice only for this extension.
                    if (selector.MakeDefault)
                    {
                        string settingName =
                            GetExtractorSettingName(extractor);

                        if (!string.IsNullOrWhiteSpace(settingName))
                        {
                            settings.SetDefaultExtractorForExtension(
                                extension,
                                settingName);
                        }
                    }
                }

                if (extractor.IsWindowsBuiltIn)
                {
                    if (extension != ".zip")
                    {
                        MessageBox.Show(
                            "Windows built-in extraction currently supports ZIP only.");

                        CancelInstallation();
                        return;
                    }

                    ExtractZip(archivePath);
                    return;
                }

                string identity =
                    (extractor.Name ?? "") + " " +
                    (extractor.ExecutablePath ?? "");

                if (identity.IndexOf(
                    "WinRAR",
                    StringComparison.OrdinalIgnoreCase) >= 0 ||
                    identity.IndexOf(
                    "Rar.exe",
                    StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ExtractWithWinRAR(
                        archivePath,
                        extractor.ExecutablePath);
                    return;
                }

                if (IsSevenZip(identity))
                {
                    ExtractWith7Zip(
                        archivePath,
                        extractor.ExecutablePath);
                    return;
                }

                if (IsPowerISO(identity))
                {
                    ExtractWithPowerISO(
                        archivePath,
                        extractor.ExecutablePath,
                        extension);
                    return;
                }

                if (IsHatchZip(identity))
                {
                    OpenWithHatchZip(
                        archivePath,
                        extractor.ExecutablePath);
                    return;
                }

                MessageBox.Show(
                    "This extractor is detected, but does not yet have " +
                    "a dedicated integration.");

                CancelInstallation();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to process archive:\n\n" + ex.Message);

                CancelInstallation();
            }
        }

        private DetectedExtractor FindDefaultExtractor(
    string defaultName,
    string extension)
        {
            var extractors = ExtractorDiscovery.DetectAll();

            if (defaultName == "Windows Extractor")
            {
                if (extension != ".zip")
                    return null;

                return extractors.FirstOrDefault(
                    x => x.IsWindowsBuiltIn);
            }

            foreach (var extractor in extractors)
            {
                string identity =
                    (extractor.Name ?? "") + " " +
                    (extractor.ExecutablePath ?? "");

                if (defaultName == "WinRAR" &&
                    (identity.IndexOf(
                        "WinRAR",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                     identity.IndexOf(
                        "Rar.exe",
                        StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return extractor;
                }

                if (defaultName == "7-Zip" &&
                    IsSevenZip(identity))
                {
                    return extractor;
                }

                if (defaultName == "PowerISO" &&
                    IsPowerISO(identity))
                {
                    return extractor;
                }

                if (defaultName == "HatchZip" &&
                    IsHatchZip(identity))
                {
                    return extractor;
                }
            }

            return null;
        }

        private string GetExtractorSettingName(
            DetectedExtractor extractor)
        {
            if (extractor.IsWindowsBuiltIn)
                return "Windows Extractor";

            string identity =
                (extractor.Name ?? "") + " " +
                (extractor.ExecutablePath ?? "");

            if (identity.IndexOf(
                "WinRAR",
                StringComparison.OrdinalIgnoreCase) >= 0 ||
                identity.IndexOf(
                "Rar.exe",
                StringComparison.OrdinalIgnoreCase) >= 0)
                return "WinRAR";

            if (IsSevenZip(identity))
                return "7-Zip";

            if (IsPowerISO(identity))
                return "PowerISO";

            if (IsHatchZip(identity))
                return "HatchZip";

            return null;
        }

        private string CreateDestinationFolder(string archivePath)
        {
            string selectedFolder = api.Dialogs.SelectFolder();

            if (string.IsNullOrWhiteSpace(selectedFolder))
                return null;

            string folderName =
                Path.GetFileNameWithoutExtension(archivePath);

            string destination = Path.Combine(
                selectedFolder, folderName);

            if (Directory.Exists(destination) &&
                Directory.EnumerateFileSystemEntries(destination).Any())
            {
                MessageBox.Show(
                    "The destination folder already contains files.\n" +
                    "Please choose another destination.");

                return null;
            }

            Directory.CreateDirectory(destination);

            return destination;
        }

        // WinRAR original GUI remains visible.
        private void ExtractWithWinRAR(
            string archivePath,
            string executablePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    MessageBox.Show("WinRAR executable path is missing.");
                    CancelInstallation();
                    return;
                }

                string winRARExecutable = executablePath;

                if (string.Equals(
                    Path.GetFileName(winRARExecutable),
                    "Rar.exe",
                    StringComparison.OrdinalIgnoreCase))
                {
                    winRARExecutable = Path.Combine(
                        Path.GetDirectoryName(winRARExecutable),
                        "WinRAR.exe");
                }

                if (!File.Exists(winRARExecutable))
                {
                    MessageBox.Show("WinRAR.exe could not be found.");
                    CancelInstallation();
                    return;
                }

                string destination =
                    CreateDestinationFolder(archivePath);

                if (destination == null)
                {
                    CancelInstallation();
                    return;
                }

                string arguments =
                    "x -y -o+ " +
                    QuoteArgument(archivePath) + " " +
                    QuoteArgument(destination + Path.DirectorySeparatorChar);

                RunExtractor(
                    winRARExecutable,
                    arguments,
                    "WinRAR",
                    destination);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "WinRAR extraction failed:\n\n" + ex.Message);

                CancelInstallation();
            }
        }

        // 7-Zip original GUI.
        private void ExtractWith7Zip(
            string archivePath,
            string selectedPath)
        {
            try
            {
                string executable = ResolveExecutable(
                    selectedPath,
                    "7zFM.exe",
                    new[]
                    {
                        Path.Combine(
                            Environment.GetFolderPath(
                                Environment.SpecialFolder.ProgramFiles),
                            "7-Zip", "7zFM.exe"),

                        Path.Combine(
                            Environment.GetFolderPath(
                                Environment.SpecialFolder.ProgramFilesX86),
                            "7-Zip", "7zFM.exe")
                    });

                if (executable == null)
                {
                    MessageBox.Show(
                        "7-Zip File Manager (7zFM.exe) was not found.");

                    CancelInstallation();
                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = QuoteArgument(archivePath),
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to open 7-Zip:\n\n" + ex.Message);
            }

            CancelInstallation();
        }

        // PowerISO original GUI.
        private void ExtractWithPowerISO(
            string archivePath,
            string selectedPath,
            string extension)
        {
            try
            {
                string[] supportedFormats =
                {
                    ".iso", ".daa", ".bin", ".nrg",
                    ".cue", ".mdf", ".mds", ".img"
                };

                if (!supportedFormats.Contains(extension))
                {
                    MessageBox.Show(
                        "PowerISO is intended for supported disc-image formats.");

                    CancelInstallation();
                    return;
                }

                string executable = ResolveExecutable(
                    selectedPath,
                    "PowerISO.exe",
                    new[]
                    {
                        Path.Combine(
                            Environment.GetFolderPath(
                                Environment.SpecialFolder.ProgramFiles),
                            "PowerISO", "PowerISO.exe"),

                        Path.Combine(
                            Environment.GetFolderPath(
                                Environment.SpecialFolder.ProgramFilesX86),
                            "PowerISO", "PowerISO.exe")
                    });

                if (executable == null)
                {
                    MessageBox.Show(
                        "PowerISO.exe could not be found.");

                    CancelInstallation();
                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = QuoteArgument(archivePath),
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to open PowerISO:\n\n" + ex.Message);
            }

            CancelInstallation();
        }

        // HatchZip original GUI.
        private void OpenWithHatchZip(
            string archivePath,
            string selectedPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(selectedPath) ||
                    !File.Exists(selectedPath))
                {
                    MessageBox.Show(
                        "HatchZip executable could not be found.");

                    CancelInstallation();
                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = selectedPath,
                    Arguments = QuoteArgument(archivePath),
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to open HatchZip:\n\n" + ex.Message);
            }

            CancelInstallation();
        }

        private void RunExtractor(
            string executable,
            string arguments,
            string extractorName,
            string destination)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = arguments,
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Normal
                });

                MessageBox.Show(
                    extractorName + " has been opened.\n\n" +
                    "Complete the extraction in its original window.\n\n" +
                    "Destination:\n" + destination);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    extractorName + " failed to open:\n\n" +
                    ex.Message);
            }

            CancelInstallation();
        }

        private bool IsSevenZip(string identity)
        {
            return identity.IndexOf(
                "7-Zip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                identity.IndexOf(
                "7Zip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                identity.IndexOf(
                "7zFM.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                identity.IndexOf(
                "7z.exe", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool IsPowerISO(string identity)
        {
            return identity.IndexOf(
                "PowerISO", StringComparison.OrdinalIgnoreCase) >= 0 ||
                identity.IndexOf(
                "piso.exe", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool IsHatchZip(string identity)
        {
            return identity.IndexOf(
                "HatchZip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                identity.IndexOf(
                "hatchzip.exe", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private string ResolveExecutable(
            string selectedPath,
            string requiredName,
            string[] extraPaths)
        {
            if (!string.IsNullOrWhiteSpace(selectedPath))
            {
                if (File.Exists(selectedPath) &&
                    string.Equals(
                        Path.GetFileName(selectedPath),
                        requiredName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return selectedPath;
                }

                string folder = Path.GetDirectoryName(selectedPath);

                if (!string.IsNullOrWhiteSpace(folder))
                {
                    string sibling = Path.Combine(
                        folder, requiredName);

                    if (File.Exists(sibling))
                        return sibling;
                }
            }

            foreach (string path in extraPaths)
            {
                if (File.Exists(path))
                    return path;
            }

            string pathVariable =
                Environment.GetEnvironmentVariable("PATH");

            if (!string.IsNullOrWhiteSpace(pathVariable))
            {
                foreach (string folder in pathVariable.Split(';'))
                {
                    if (string.IsNullOrWhiteSpace(folder))
                        continue;

                    try
                    {
                        string candidate = Path.Combine(
                            folder.Trim().Trim('"'), requiredName);

                        if (File.Exists(candidate))
                            return candidate;
                    }
                    catch
                    {
                    }
                }
            }

            return null;
        }

        private string QuoteArgument(string value)
        {
            string escaped = value.Replace("\"", "\\\"");

            int trailingSlashes = 0;

            for (int i = escaped.Length - 1; i >= 0; i--)
            {
                if (escaped[i] == '\\')
                    trailingSlashes++;
                else
                    break;
            }

            escaped = escaped.Substring(
                0, escaped.Length - trailingSlashes);

            escaped += new string('\\', trailingSlashes * 2);

            return "\"" + escaped + "\"";
        }

        // Windows ZIP extraction with genuine byte-based percentage progress.
        private async void ExtractZip(string archivePath)
        {
            string destination = null;
            ExtractionProgressWindow progressWindow = null;

            try
            {
                destination = CreateDestinationFolder(archivePath);

                if (destination == null)
                {
                    CancelInstallation();
                    return;
                }

                progressWindow = new ExtractionProgressWindow(
                    "Windows ZIP Extractor");

                progressWindow.Show();

                string finalDestination = destination;
                ExtractionProgressWindow window = progressWindow;

                await Task.Run(() =>
                {
                    using (ZipArchive archive = ZipFile.OpenRead(archivePath))
                    {
                        long totalBytes = archive.Entries.Sum(
                            entry => entry.Length);

                        long extractedBytes = 0;

                        string destinationFullPath =
                            Path.GetFullPath(finalDestination)
                            .TrimEnd(Path.DirectorySeparatorChar)
                            + Path.DirectorySeparatorChar;

                        foreach (ZipArchiveEntry entry in archive.Entries)
                        {
                            window.CancellationToken.ThrowIfCancellationRequested();

                            string outputPath = Path.GetFullPath(
                                Path.Combine(finalDestination, entry.FullName));

                            if (!outputPath.StartsWith(
                                destinationFullPath,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                throw new InvalidDataException(
                                    "Invalid archive entry path.");
                            }

                            if (string.IsNullOrEmpty(entry.Name))
                            {
                                Directory.CreateDirectory(outputPath);
                                continue;
                            }

                            string parent = Path.GetDirectoryName(outputPath);
                            Directory.CreateDirectory(parent);

                            using (Stream input = entry.Open())
                            using (FileStream output = new FileStream(
                                outputPath,
                                FileMode.Create,
                                FileAccess.Write))
                            {
                                byte[] buffer = new byte[81920];
                                int bytesRead;

                                while ((bytesRead = input.Read(
                                    buffer, 0, buffer.Length)) > 0)
                                {
                                    window.CancellationToken
                                        .ThrowIfCancellationRequested();

                                    output.Write(buffer, 0, bytesRead);

                                    extractedBytes += bytesRead;

                                    int percentage = totalBytes > 0
                                        ? (int)(extractedBytes * 100 / totalBytes)
                                        : 100;

                                    window.UpdateProgress(percentage);
                                }
                            }
                        }
                    }
                });

                progressWindow.Complete();

                await Task.Delay(700);

                progressWindow.Close();
                progressWindow = null;

                MessageBox.Show(
                    "Extraction completed successfully!\n\n" +
                    "Location:\n" + destination +
                    "\n\nNow use Select EXE to choose the game's executable.");
            }
            catch (OperationCanceledException)
            {
                if (progressWindow != null)
                {
                    progressWindow.Close();
                    progressWindow = null;
                }

                MessageBox.Show(
                    "Extraction cancelled.\n\n" +
                    "Some files may have already been extracted to:\n" +
                    destination);
            }
            catch (Exception ex)
            {
                if (progressWindow != null)
                {
                    progressWindow.Close();
                    progressWindow = null;
                }

                MessageBox.Show(
                    "ZIP extraction failed:\n\n" + ex.Message);
            }

            CancelInstallation();
        }

        private void SelectGameExe()
        {
            string exePath = api.Dialogs.SelectFile(
                "Game Executable (*.exe)|*.exe");

            if (string.IsNullOrWhiteSpace(exePath))
            {
                CancelInstallation();
                return;
            }

            if (!File.Exists(exePath))
            {
                MessageBox.Show(
                    "The selected executable does not exist.");

                CancelInstallation();
                return;
            }

            try
            {
                string installFolder =
                    Path.GetDirectoryName(exePath);

                if (Game.GameActions == null)
                {
                    Game.GameActions =
                        new ObservableCollection<GameAction>();
                }

                var oldActions = Game.GameActions
                    .Where(x => x.IsPlayAction)
                    .ToList();

                foreach (var action in oldActions)
                {
                    Game.GameActions.Remove(action);
                }

                Game.GameActions.Add(new GameAction
                {
                    Name = "Play",
                    Type = GameActionType.File,
                    Path = exePath,
                    WorkingDir = installFolder,
                    IsPlayAction = true,
                    TrackingMode = TrackingMode.Default
                });

                Game.InstallDirectory = installFolder;
                Game.IsInstalled = true;

                api.Database.Games.Update(Game);

                InvokeOnInstalled(
                    new GameInstalledEventArgs(
                        new GameInstallationData
                        {
                            InstallDirectory = installFolder
                        }));

                MessageBox.Show(
                    "Executable saved successfully!\n" +
                    "Game is now installed.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to save executable:\n" + ex.Message);

                CancelInstallation();
            }
        }
    }
}

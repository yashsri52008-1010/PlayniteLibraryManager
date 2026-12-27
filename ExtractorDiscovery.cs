
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace PlayniteLibraryManager
{
    public class DetectedExtractor
    {
        public string Name { get; set; }
        public string ExecutablePath { get; set; }
        public List<string> SupportedFormats { get; set; }
        public bool IsWindowsBuiltIn { get; set; }
        public bool IsVerified { get; set; }
    }

    public static class ExtractorDiscovery
    {
        private static readonly string[] ArchiveExtensions =
        {
            ".zip", ".rar", ".7z", ".tar", ".gz",
            ".bz2", ".xz", ".cab", ".iso", ".wim",
            ".arj", ".lzh", ".tgz", ".z"
        };

        private static readonly string[] ArchiveKeywords =
        {
            "archive", "extract", "compression", "compress",
            "zip", "rar", "7z", "unpack", "unzip",
            "archiver", "file extractor"
        };

        public static List<DetectedExtractor> DetectAll()
        {
            var results = new List<DetectedExtractor>();

            results.Add(new DetectedExtractor
            {
                Name = "Windows Built-in Extractor",
                ExecutablePath = "",
                SupportedFormats = new List<string> { ".zip" },
                IsWindowsBuiltIn = true,
                IsVerified = true
            });

            foreach (string extension in ArchiveExtensions)
            {
                DetectFileAssociation(extension, results);
            }

            DetectInstalledApplications(results);

            VerifyCommandLineExtractors(results);

            return results
                .GroupBy(x => x.IsWindowsBuiltIn
                    ? "WINDOWS_BUILT_IN"
                    : (x.ExecutablePath ?? "").ToLowerInvariant())
                .Select(g => g.First())
                .ToList();
        }

        private static void DetectFileAssociation(
            string extension,
            List<DetectedExtractor> results)
        {
            try
            {
                string progId = null;

                using (RegistryKey userChoice =
                    Registry.CurrentUser.OpenSubKey(
                        @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\"
                        + extension + @"\UserChoice"))
                {
                    if (userChoice != null)
                        progId = userChoice.GetValue("ProgId") as string;
                }

                if (string.IsNullOrWhiteSpace(progId))
                {
                    using (RegistryKey extKey =
                        Registry.ClassesRoot.OpenSubKey(extension))
                    {
                        if (extKey != null)
                            progId = extKey.GetValue("") as string;
                    }
                }

                if (string.IsNullOrWhiteSpace(progId))
                    return;

                using (RegistryKey commandKey =
                    Registry.ClassesRoot.OpenSubKey(
                        progId + @"\shell\open\command"))
                {
                    if (commandKey == null)
                        return;

                    string command =
                        commandKey.GetValue("") as string;

                    string exe = GetExecutableFromCommand(command);

                    if (string.IsNullOrWhiteSpace(exe) ||
                        !File.Exists(exe))
                        return;

                    var existing = results.FirstOrDefault(x =>
                        !x.IsWindowsBuiltIn &&
                        string.Equals(
                            x.ExecutablePath,
                            exe,
                            StringComparison.OrdinalIgnoreCase));

                    if (existing == null)
                    {
                        existing = new DetectedExtractor
                        {
                            Name = Path.GetFileNameWithoutExtension(exe),
                            ExecutablePath = exe,
                            SupportedFormats = new List<string>(),
                            IsWindowsBuiltIn = false,
                            IsVerified = false
                        };

                        results.Add(existing);
                    }

                    if (!existing.SupportedFormats.Contains(extension))
                        existing.SupportedFormats.Add(extension);
                }
            }
            catch
            {
                // Ignore invalid registry entries.
            }
        }

        private static void DetectInstalledApplications(
            List<DetectedExtractor> results)
        {
            RegistryHive[] hives =
            {
                RegistryHive.LocalMachine,
                RegistryHive.CurrentUser
            };

            RegistryView[] views =
            {
                RegistryView.Registry64,
                RegistryView.Registry32
            };

            foreach (RegistryHive hive in hives)
            {
                foreach (RegistryView view in views)
                {
                    try
                    {
                        using (RegistryKey baseKey =
                            RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey uninstallKey =
                            baseKey.OpenSubKey(
                                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                        {
                            if (uninstallKey == null)
                                continue;

                            foreach (string subName in
                                uninstallKey.GetSubKeyNames())
                            {
                                try
                                {
                                    using (RegistryKey app =
                                        uninstallKey.OpenSubKey(subName))
                                    {
                                        if (app == null)
                                            continue;

                                        string displayName =
                                            app.GetValue("DisplayName") as string;

                                        if (string.IsNullOrWhiteSpace(displayName) ||
                                            !LooksLikeExtractor(displayName))
                                            continue;

                                        string location =
                                            app.GetValue("InstallLocation") as string;

                                        string icon =
                                            app.GetValue("DisplayIcon") as string;

                                        string exe =
                                            GetExecutableFromCommand(icon);

                                        if (string.IsNullOrWhiteSpace(exe) ||
                                            !File.Exists(exe))
                                        {
                                            exe = FindApplicationExecutable(location);
                                        }

                                        if (string.IsNullOrWhiteSpace(exe))
                                            continue;

                                        if (results.Any(x =>
                                            !x.IsWindowsBuiltIn &&
                                            string.Equals(
                                                x.ExecutablePath,
                                                exe,
                                                StringComparison.OrdinalIgnoreCase)))
                                            continue;

                                        results.Add(new DetectedExtractor
                                        {
                                            Name = displayName,
                                            ExecutablePath = exe,
                                            SupportedFormats = new List<string>(),
                                            IsWindowsBuiltIn = false,
                                            IsVerified = false
                                        });
                                    }
                                }
                                catch
                                {
                                    // Skip invalid application records.
                                }
                            }
                        }
                    }
                    catch
                    {
                        // Skip inaccessible registry locations.
                    }
                }
            }
        }

        private static bool LooksLikeExtractor(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            if (name.IndexOf(
                "Explorer",
                StringComparison.OrdinalIgnoreCase) >= 0)
                return false;

            return ArchiveKeywords.Any(keyword =>
                name.IndexOf(
                    keyword,
                    StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string FindApplicationExecutable(string location)
        {
            if (string.IsNullOrWhiteSpace(location) ||
                !Directory.Exists(location))
                return null;

            try
            {
                string[] files = Directory.GetFiles(
                    location,
                    "*.exe",
                    SearchOption.TopDirectoryOnly);

                return files.FirstOrDefault();
            }
            catch
            {
                return null;
            }
        }

        private static string GetExecutableFromCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return null;

            command = Environment.ExpandEnvironmentVariables(
                command.Trim());

            if (command.StartsWith("\""))
            {
                int endQuote = command.IndexOf('"', 1);

                if (endQuote > 1)
                    return command.Substring(1, endQuote - 1);
            }

            int exeIndex = command.IndexOf(
                ".exe",
                StringComparison.OrdinalIgnoreCase);

            if (exeIndex >= 0)
                return command.Substring(0, exeIndex + 4).Trim('"');

            return null;
        }

        private static void VerifyCommandLineExtractors(
            List<DetectedExtractor> extractors)
        {
            foreach (var extractor in extractors)
            {
                if (extractor.IsWindowsBuiltIn ||
                    string.IsNullOrWhiteSpace(extractor.ExecutablePath))
                    continue;

                string directory =
                    Path.GetDirectoryName(extractor.ExecutablePath);

                string fileName =
                    Path.GetFileName(extractor.ExecutablePath);

                string commandLinePath = null;

                if (string.Equals(
                    fileName, "WinRAR.exe",
                    StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(
                    fileName, "Rar.exe",
                    StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(
                    fileName, "7z.exe",
                    StringComparison.OrdinalIgnoreCase))
                {
                    commandLinePath = extractor.ExecutablePath;
                }
                else if (string.Equals(
                    fileName, "7zFM.exe",
                    StringComparison.OrdinalIgnoreCase))
                {
                    string possiblePath =
                        Path.Combine(directory, "7z.exe");

                    if (File.Exists(possiblePath))
                        commandLinePath = possiblePath;
                }

                if (!string.IsNullOrWhiteSpace(commandLinePath) &&
                    File.Exists(commandLinePath))
                {
                    extractor.ExecutablePath = commandLinePath;
                    extractor.IsVerified = true;
                }
            }
        }
    }
}

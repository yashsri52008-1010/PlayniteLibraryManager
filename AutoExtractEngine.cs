
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Threading;

namespace PlayniteLibraryManager
{
    public static class AutoExtractEngine
    {
        // Keeps compatibility with existing calls.
        public static bool Extract(
            string archivePath,
            string extractionRoot,
            DetectedExtractor extractor,
            out string message)
        {
            return Extract(
                archivePath,
                extractionRoot,
                extractor,
                null,
                out message);
        }

        public static bool Extract(
            string archivePath,
            string extractionRoot,
            DetectedExtractor extractor,
            ExtractionProgressWindow progressWindow,
            out string message)
        {
            message = "";

            try
            {
                if (!File.Exists(archivePath))
                {
                    message = "Archive file was not found.";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(extractionRoot))
                {
                    message = "Default extraction location is not configured.";
                    return false;
                }

                if (extractor == null)
                {
                    message = "No extractor was selected.";
                    return false;
                }

                Directory.CreateDirectory(extractionRoot);

                string archiveName =
                    Path.GetFileNameWithoutExtension(archivePath);

                string destination = Path.Combine(
                    extractionRoot,
                    GetSafeFolderName(archiveName));

                if (Directory.Exists(destination) &&
                    Directory.EnumerateFileSystemEntries(destination).GetEnumerator().MoveNext())
                {
                    message =
                        "The extraction folder already contains files:\n" +
                        destination;

                    return false;
                }

                Directory.CreateDirectory(destination);

                if (extractor.IsWindowsBuiltIn)
                {
                    if (!string.Equals(
                        Path.GetExtension(archivePath),
                        ".zip",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        message =
                            "Windows built-in extraction supports ZIP files only.";

                        return false;
                    }

                    if (progressWindow == null)
                    {
                        message = "Extraction progress window was not provided.";
                        return false;
                    }

                    ExtractZipWithProgress(
                        archivePath,
                        destination,
                        progressWindow);

                    message =
                        "ZIP archive extracted successfully:\n" +
                        destination;

                    return true;
                }

                string executable = extractor.ExecutablePath;

                if (string.IsNullOrWhiteSpace(executable) ||
                    !File.Exists(executable))
                {
                    message = "The selected extractor executable was not found.";
                    return false;
                }

                string executableName =
                    Path.GetFileName(executable);

                string arguments;

                if (string.Equals(
                    executableName,
                    "WinRAR.exe",
                    StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(
                    executableName,
                    "Rar.exe",
                    StringComparison.OrdinalIgnoreCase))
                {
                    arguments =
                        "x -y -o- \"" + archivePath +
                        "\" \"" + destination + "\\\"";
                }
                else if (string.Equals(
                    executableName,
                    "7z.exe",
                    StringComparison.OrdinalIgnoreCase))
                {
                    arguments =
                        "x -y -o\"" + destination +
                        "\" \"" + archivePath + "\"";
                }
                else
                {
                    message =
                        "This extractor does not have a supported command-line interface.";

                    return false;
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = false,
                    WindowStyle = ProcessWindowStyle.Normal
                };

                using (Process process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        message = "Could not start the extractor.";
                        return false;
                    }

                    process.WaitForExit();

                    if (process.ExitCode != 0)
                    {
                        message =
                            "Extraction failed. Exit code: " +
                            process.ExitCode;

                        return false;
                    }
                }

                message =
                    "Archive extracted successfully:\n" +
                    destination;

                return true;
            }
            catch (OperationCanceledException)
            {
                message = "Extraction was cancelled.";
                return false;
            }
            catch (Exception ex)
            {
                message = "Extraction error:\n" + ex.Message;
                return false;
            }
        }

        private static void ExtractZipWithProgress(
            string archivePath,
            string destination,
            ExtractionProgressWindow progressWindow)
        {
            using (ZipArchive archive =
                ZipFile.OpenRead(archivePath))
            {
                long totalBytes = 0;

                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    totalBytes += entry.Length;
                }

                long extractedBytes = 0;
                byte[] buffer = new byte[81920];

                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    progressWindow.CancellationToken
                        .ThrowIfCancellationRequested();

                    string fullPath = Path.GetFullPath(
                        Path.Combine(destination, entry.FullName));

                    string destinationPrefix =
                        Path.GetFullPath(destination)
                        .TrimEnd(Path.DirectorySeparatorChar) +
                        Path.DirectorySeparatorChar;

                    if (!fullPath.StartsWith(
                        destinationPrefix,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException(
                            "The archive contains an unsafe file path.");
                    }

                    if (entry.FullName.EndsWith("/") ||
                        entry.FullName.EndsWith("\\"))
                    {
                        Directory.CreateDirectory(fullPath);
                        continue;
                    }

                    string parent = Path.GetDirectoryName(fullPath);

                    if (!string.IsNullOrEmpty(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }

                    progressWindow.SetStatus(
                        "Extracting: " + entry.Name);

                    using (Stream input = entry.Open())
                    using (FileStream output = new FileStream(
                        fullPath,
                        FileMode.Create,
                        FileAccess.Write,
                        FileShare.None))
                    {
                        int bytesRead;

                        while ((bytesRead = input.Read(
                            buffer, 0, buffer.Length)) > 0)
                        {
                            progressWindow.CancellationToken
                                .ThrowIfCancellationRequested();

                            output.Write(buffer, 0, bytesRead);
                            extractedBytes += bytesRead;

                            int percentage = totalBytes > 0
                                ? (int)(extractedBytes * 100 / totalBytes)
                                : 100;

                            progressWindow.UpdateProgress(percentage);
                        }
                    }
                }
            }

            progressWindow.CancellationToken
                .ThrowIfCancellationRequested();

            progressWindow.Complete();
        }

        private static string GetSafeFolderName(string name)
        {
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, '_');
            }

            return string.IsNullOrWhiteSpace(name)
                ? "Extracted Archive"
                : name;
        }
    }
}

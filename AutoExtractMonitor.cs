
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace PlayniteLibraryManager
{
    public class AutoExtractMonitor : IDisposable
    {
        private readonly Func<
            Dictionary<string, AutoExtractGameSettings>> getSettings;

        private readonly Action<
            string, string, AutoExtractGameSettings> onArchiveReady;

        private readonly Timer timer;
        private readonly object syncLock = new object();

        private readonly Dictionary<string, FileCheckState> fileStates =
            new Dictionary<string, FileCheckState>(
                StringComparer.OrdinalIgnoreCase);

        private readonly HashSet<string> processingGames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private int isChecking = 0;
        private bool disposed;

        private const int CheckInterval = 3000;
        private const int RequiredStableChecks = 3;

        public AutoExtractMonitor(
            Func<Dictionary<string, AutoExtractGameSettings>> getSettings,
            Action<string, string, AutoExtractGameSettings> onArchiveReady)
        {
            this.getSettings = getSettings;
            this.onArchiveReady = onArchiveReady;

            timer = new Timer(
                CheckDownloads,
                null,
                CheckInterval,
                CheckInterval);
        }

        private void CheckDownloads(object state)
        {
            if (disposed ||
                Interlocked.Exchange(ref isChecking, 1) == 1)
            {
                return;
            }

            try
            {
                var gameSettings = getSettings();

                if (gameSettings == null)
                    return;

                foreach (var item in gameSettings)
                {
                    string gameId = item.Key;
                    AutoExtractGameSettings settings = item.Value;

                    if (settings == null ||
                        !settings.Enabled ||
                        string.IsNullOrWhiteSpace(settings.DownloadFolder) ||
                        string.IsNullOrWhiteSpace(settings.ArchiveFileName))
                    {
                        continue;
                    }

                    lock (syncLock)
                    {
                        if (processingGames.Contains(gameId))
                            continue;
                    }

                    CheckGameDownloads(gameId, settings);
                }
            }
            catch
            {
                // Keep monitoring even if one check fails.
            }
            finally
            {
                Interlocked.Exchange(ref isChecking, 0);
            }
        }

        private void CheckGameDownloads(
            string gameId,
            AutoExtractGameSettings settings)
        {
            try
            {
                if (!Directory.Exists(settings.DownloadFolder))
                    return;

                string fileName = settings.ArchiveFileName.Trim();

                // Only allow an exact filename, not a folder path.
                if (fileName != Path.GetFileName(fileName))
                    return;

                string filePath = Path.Combine(
                    settings.DownloadFolder,
                    fileName);

                // Wait until the exact requested file exists.
                if (!File.Exists(filePath))
                    return;

                CheckArchiveFile(gameId, filePath, settings);
            }
            catch
            {
                // Ignore individual folder errors.
            }
        }

        private void CheckArchiveFile(
            string gameId,
            string filePath,
            AutoExtractGameSettings settings)
        {
            try
            {
                var info = new FileInfo(filePath);

                long fileSize = info.Length;
                DateTime lastWrite = info.LastWriteTimeUtc;

                lock (syncLock)
                {
                    if (processingGames.Contains(gameId))
                        return;

                    if (!fileStates.TryGetValue(
                        filePath,
                        out FileCheckState state))
                    {
                        state = new FileCheckState();
                        fileStates[filePath] = state;
                    }

                    if (state.FileSize != fileSize ||
                        state.LastWriteTime != lastWrite)
                    {
                        state.FileSize = fileSize;
                        state.LastWriteTime = lastWrite;
                        state.StableChecks = 0;
                        state.Processed = false;
                    }
                    else
                    {
                        state.StableChecks++;
                    }

                    if (state.Processed ||
                        state.StableChecks < RequiredStableChecks)
                    {
                        return;
                    }
                }

                // Make sure the file is no longer being written.
                using (var stream = new FileStream(
                    filePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.None))
                {
                }

                lock (syncLock)
                {
                    if (processingGames.Contains(gameId))
                        return;

                    if (!fileStates.TryGetValue(
                        filePath,
                        out FileCheckState state))
                    {
                        return;
                    }

                    if (state.Processed)
                        return;

                    state.Processed = true;
                    processingGames.Add(gameId);
                }

                try
                {
                    onArchiveReady?.Invoke(
                        gameId,
                        filePath,
                        settings);
                }
                catch
                {
                    CompleteProcessing(gameId);
                    throw;
                }
            }
            catch (IOException)
            {
                // File is probably still downloading or in use.
            }
            catch
            {
                // Ignore individual file errors.
            }
        }

        public void CompleteProcessing(string gameId)
        {
            lock (syncLock)
            {
                processingGames.Remove(gameId);
            }
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            timer.Dispose();

            lock (syncLock)
            {
                fileStates.Clear();
                processingGames.Clear();
            }
        }

        private class FileCheckState
        {
            public long FileSize { get; set; }
            public DateTime LastWriteTime { get; set; }
            public int StableChecks { get; set; }
            public bool Processed { get; set; }
        }
    }
}

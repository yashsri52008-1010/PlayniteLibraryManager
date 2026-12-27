
using System.Collections.Generic;
using Playnite.SDK;

namespace PlayniteLibraryManager
{
    public class AutoExtractGameSettings
    {
        public bool Enabled { get; set; } = false;
        public string DownloadFolder { get; set; } = "";
        public string ArchiveFileName { get; set; } = "";
    }

    public class PluginSettings : ISettings
    {
        private PlayniteLibraryManagerPlugin plugin;

        public bool ShowConfirmationMessages { get; set; } = true;

        public string DefaultExtractor { get; set; } = "Ask Every Time";

        public Dictionary<string, string> DefaultExtractorsByExtension
        {
            get;
            set;
        } = new Dictionary<string, string>();

        public bool DeleteArchiveAfterExtraction { get; set; } = false;

        public bool OpenFolderAfterExtraction { get; set; } = true;

        public string DefaultExtractionLocation { get; set; } = "";

        public Dictionary<string, AutoExtractGameSettings> AutoExtractGames
        {
            get;
            set;
        } = new Dictionary<string, AutoExtractGameSettings>();

        private bool oldShowConfirmationMessages;
        private string oldDefaultExtractor;
        private Dictionary<string, string> oldDefaultExtractorsByExtension;
        private bool oldDeleteArchiveAfterExtraction;
        private bool oldOpenFolderAfterExtraction;
        private string oldDefaultExtractionLocation;
        private Dictionary<string, AutoExtractGameSettings> oldAutoExtractGames;

        public PluginSettings()
        {
        }

        public PluginSettings(PlayniteLibraryManagerPlugin plugin)
        {
            this.plugin = plugin;

            var savedSettings =
                plugin.LoadPluginSettings<PluginSettings>();

            if (savedSettings == null)
                return;

            ShowConfirmationMessages =
                savedSettings.ShowConfirmationMessages;

            DefaultExtractor =
                string.IsNullOrWhiteSpace(savedSettings.DefaultExtractor)
                    ? "Ask Every Time"
                    : savedSettings.DefaultExtractor;

            DefaultExtractorsByExtension =
                savedSettings.DefaultExtractorsByExtension != null
                    ? new Dictionary<string, string>(
                        savedSettings.DefaultExtractorsByExtension)
                    : new Dictionary<string, string>();

            DeleteArchiveAfterExtraction =
                savedSettings.DeleteArchiveAfterExtraction;

            OpenFolderAfterExtraction =
                savedSettings.OpenFolderAfterExtraction;

            DefaultExtractionLocation =
                savedSettings.DefaultExtractionLocation ?? "";

            AutoExtractGames =
                CloneAutoExtractGames(savedSettings.AutoExtractGames);
        }

        private Dictionary<string, AutoExtractGameSettings>
            CloneAutoExtractGames(
                Dictionary<string, AutoExtractGameSettings> source)
        {
            var result =
                new Dictionary<string, AutoExtractGameSettings>();

            if (source == null)
                return result;

            foreach (var entry in source)
            {
                if (entry.Value == null)
                    continue;

                result[entry.Key] = new AutoExtractGameSettings
                {
                    Enabled = entry.Value.Enabled,
                    DownloadFolder = entry.Value.DownloadFolder ?? "",
                    ArchiveFileName = entry.Value.ArchiveFileName ?? ""
                };
            }

            return result;
        }

        public void BeginEdit()
        {
            oldShowConfirmationMessages = ShowConfirmationMessages;
            oldDefaultExtractor = DefaultExtractor;

            oldDefaultExtractorsByExtension =
                new Dictionary<string, string>(
                    DefaultExtractorsByExtension ??
                    new Dictionary<string, string>());

            oldDeleteArchiveAfterExtraction =
                DeleteArchiveAfterExtraction;

            oldOpenFolderAfterExtraction =
                OpenFolderAfterExtraction;

            oldDefaultExtractionLocation =
                DefaultExtractionLocation;

            oldAutoExtractGames =
                CloneAutoExtractGames(AutoExtractGames);
        }

        public void CancelEdit()
        {
            ShowConfirmationMessages = oldShowConfirmationMessages;
            DefaultExtractor = oldDefaultExtractor ?? "Ask Every Time";

            DefaultExtractorsByExtension =
                new Dictionary<string, string>(
                    oldDefaultExtractorsByExtension ??
                    new Dictionary<string, string>());

            DeleteArchiveAfterExtraction =
                oldDeleteArchiveAfterExtraction;

            OpenFolderAfterExtraction =
                oldOpenFolderAfterExtraction;

            DefaultExtractionLocation =
                oldDefaultExtractionLocation ?? "";

            AutoExtractGames =
                CloneAutoExtractGames(oldAutoExtractGames);
        }

        public void EndEdit()
        {
            if (plugin != null)
            {
                plugin.SavePluginSettings(this);
            }
        }

        public void SetDefaultExtractor(string extractor)
        {
            if (string.IsNullOrWhiteSpace(extractor))
                return;

            DefaultExtractor = extractor;

            if (plugin != null)
                plugin.SavePluginSettings(this);
        }

        public string GetDefaultExtractorForExtension(string extension)
        {
            if (string.IsNullOrWhiteSpace(extension))
                return null;

            if (DefaultExtractorsByExtension == null)
                DefaultExtractorsByExtension =
                    new Dictionary<string, string>();

            extension = extension.ToLowerInvariant();

            return DefaultExtractorsByExtension.TryGetValue(
                extension, out string extractor)
                    ? extractor
                    : null;
        }

        public void SetDefaultExtractorForExtension(
            string extension,
            string extractor)
        {
            if (string.IsNullOrWhiteSpace(extension) ||
                string.IsNullOrWhiteSpace(extractor))
                return;

            if (DefaultExtractorsByExtension == null)
                DefaultExtractorsByExtension =
                    new Dictionary<string, string>();

            extension = extension.ToLowerInvariant();

            DefaultExtractorsByExtension[extension] = extractor;

            if (plugin != null)
                plugin.SavePluginSettings(this);
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();

            if (string.IsNullOrWhiteSpace(DefaultExtractor))
            {
                errors.Add("Please select a default extractor.");
                return false;
            }

            return true;
        }
    }
}

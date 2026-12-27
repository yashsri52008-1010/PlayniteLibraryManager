
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace PlayniteLibraryManager
{
    public class PluginSettingsView : UserControl
    {
        private readonly List<ComboBox> extractorBoxes =
            new List<ComboBox>();

        private readonly List<string> extractorOptions =
            new List<string>
            {
                "Ask Every Time",
                "Windows Extractor",
                "WinRAR",
                "7-Zip",
                "PowerISO",
                "HatchZip"
            };

        private TextBox extractionLocationBox;
        private bool isInitializing;

        public PluginSettingsView()
        {
            var panel = new StackPanel
            {
                Margin = new Thickness(15)
            };

            panel.Children.Add(new TextBlock
            {
                Text = "Playnite Library Manager Settings",
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 20)
            });

            AddCheckBox(
                panel,
                "Show confirmation messages",
                nameof(PluginSettings.ShowConfirmationMessages));

            // Automatic extraction destination.
            panel.Children.Add(new TextBlock
            {
                Text = "Automatic Extraction",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 20, 0, 8)
            });

            panel.Children.Add(new TextBlock
            {
                Text = "Default extraction location",
                Margin = new Thickness(0, 5, 0, 5)
            });

            var locationRow = new DockPanel
            {
                Margin = new Thickness(0, 0, 0, 10)
            };

            var browseButton = new Button
            {
                Content = "Browse...",
                MinWidth = 85,
                Margin = new Thickness(8, 0, 0, 0),
                Padding = new Thickness(8, 4, 8, 4)
            };

            DockPanel.SetDock(browseButton, Dock.Right);
            browseButton.Click += BrowseExtractionLocation_Click;

            extractionLocationBox = new TextBox
            {
                MinWidth = 220,
                VerticalContentAlignment = VerticalAlignment.Center
            };

            extractionLocationBox.SetBinding(
                TextBox.TextProperty,
                new Binding(
                    nameof(PluginSettings.DefaultExtractionLocation))
                {
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger =
                        UpdateSourceTrigger.PropertyChanged
                });

            locationRow.Children.Add(browseButton);
            locationRow.Children.Add(extractionLocationBox);

            panel.Children.Add(locationRow);

            // Extractor settings.
            panel.Children.Add(new TextBlock
            {
                Text = "Default Extractors by File Type",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 20, 0, 5)
            });

            panel.Children.Add(new TextBlock
            {
                Text =
                    "Choose a separate default extractor for each file type.",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            });

            string[] extensions =
            {
                ".zip", ".rar", ".7z", ".tar",
                ".gz", ".bz2", ".xz", ".cab",
                ".iso", ".daa", ".bin", ".nrg",
                ".cue", ".mdf", ".mds", ".img"
            };

            foreach (string extension in extensions)
            {
                AddExtractorRow(panel, extension);
            }

            AddCheckBox(
                panel,
                "Delete archive after successful extraction",
                nameof(PluginSettings.DeleteArchiveAfterExtraction));

            AddCheckBox(
                panel,
                "Open folder after extraction",
                nameof(PluginSettings.OpenFolderAfterExtraction));

            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility =
                    ScrollBarVisibility.Auto,
                Content = panel
            };

            Loaded += PluginSettingsView_Loaded;
        }

        private void AddExtractorRow(
            StackPanel panel,
            string extension)
        {
            var row = new DockPanel
            {
                Margin = new Thickness(0, 5, 0, 5)
            };

            var label = new TextBlock
            {
                Text = extension,
                Width = 75,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold
            };

            var comboBox = new ComboBox
            {
                ItemsSource = extractorOptions,
                MinWidth = 220,
                Tag = extension
            };

            comboBox.SelectionChanged +=
                ExtractorBox_SelectionChanged;

            row.Children.Add(label);
            row.Children.Add(comboBox);

            panel.Children.Add(row);

            extractorBoxes.Add(comboBox);
        }

        private void PluginSettingsView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            var settings = DataContext as PluginSettings;

            if (settings == null)
                return;

            isInitializing = true;

            foreach (var comboBox in extractorBoxes)
            {
                string extension = comboBox.Tag.ToString();

                string savedExtractor =
                    settings.GetDefaultExtractorForExtension(extension);

                if (string.IsNullOrWhiteSpace(savedExtractor))
                {
                    savedExtractor = "Ask Every Time";
                }

                comboBox.SelectedItem =
                    extractorOptions.Contains(savedExtractor)
                        ? savedExtractor
                        : "Ask Every Time";
            }

            isInitializing = false;
        }

        private void ExtractorBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (isInitializing)
                return;

            var settings = DataContext as PluginSettings;

            if (settings == null)
                return;

            var comboBox = sender as ComboBox;

            if (comboBox == null ||
                comboBox.SelectedItem == null)
                return;

            string extension = comboBox.Tag.ToString();
            string extractor = comboBox.SelectedItem.ToString();

            settings.SetDefaultExtractorForExtension(
                extension,
                extractor);
        }

        private void BrowseExtractionLocation_Click(
            object sender,
            RoutedEventArgs e)
        {
            var settings = DataContext as PluginSettings;

            if (settings == null)
                return;

            using (var dialog =
                new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description =
                    "Select the default extraction location";

                dialog.ShowNewFolderButton = true;

                if (!string.IsNullOrWhiteSpace(
                    settings.DefaultExtractionLocation))
                {
                    dialog.SelectedPath =
                        settings.DefaultExtractionLocation;
                }

                if (dialog.ShowDialog() ==
                    System.Windows.Forms.DialogResult.OK)
                {
                    settings.DefaultExtractionLocation =
                        dialog.SelectedPath;

                    extractionLocationBox.Text =
                        dialog.SelectedPath;
                }
            }
        }

        private void AddCheckBox(
            StackPanel panel,
            string text,
            string propertyName)
        {
            var checkBox = new CheckBox
            {
                Content = text,
                Margin = new Thickness(0, 7, 0, 7)
            };

            checkBox.SetBinding(
                CheckBox.IsCheckedProperty,
                new Binding(propertyName)
                {
                    Mode = BindingMode.TwoWay
                });

            panel.Children.Add(checkBox);
        }
    }
}

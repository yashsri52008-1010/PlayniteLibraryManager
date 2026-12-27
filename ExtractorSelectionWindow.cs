
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace PlayniteLibraryManager
{
    public class ExtractorSelectionWindow : Window
    {
        private readonly string archiveExtension;
        private readonly ListBox extractorList;
        private readonly TextBlock selectedName;
        private readonly CheckBox defaultCheckBox;
        private readonly List<DetectedExtractor> extractors;

        private readonly Brush windowBrush =
            new SolidColorBrush(Color.FromRgb(32, 32, 32));

        private readonly Brush foregroundBrush = Brushes.White;

        private readonly Brush mutedBrush = Brushes.LightGray;

        private readonly Brush accentBrush =
            new SolidColorBrush(Color.FromRgb(100, 100, 100));

        private readonly Brush panelBrush =
            new SolidColorBrush(Color.FromRgb(48, 48, 48));

        private readonly Brush inputBrush =
            new SolidColorBrush(Color.FromRgb(45, 45, 45));

        private readonly Brush buttonBrush =
            new SolidColorBrush(Color.FromRgb(65, 65, 65));

        public DetectedExtractor SelectedExtractor { get; private set; }

        public bool MakeDefault { get; private set; }

        public ExtractorSelectionWindow(string extension)
        {
            archiveExtension = extension ?? "";
            extractors = ExtractorDiscovery.DetectAll();

            Title = "Select Extractor";
            Width = 530;
            Height = 570;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Background = windowBrush;
            Foreground = foregroundBrush;

            var mainPanel = new StackPanel
            {
                Margin = new Thickness(22)
            };

            var heading = new TextBlock
            {
                Text = "Choose an extractor",
                FontSize = 21,
                FontWeight = FontWeights.Bold,
                Foreground = foregroundBrush,
                Margin = new Thickness(0, 0, 0, 8)
            };

            var description = new TextBlock
            {
                Text = "Select software to extract " +
                       archiveExtension + " files.",
                FontSize = 13,
                Foreground = mutedBrush,
                Margin = new Thickness(0, 0, 0, 14)
            };

            selectedName = new TextBlock
            {
                Text = "Selected: None",
                FontSize = 14,
                Foreground = foregroundBrush,
                Background = panelBrush,
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 10)
            };

            extractorList = new ListBox
            {
                Height = 230,
                Background = inputBrush,
                Foreground = foregroundBrush,
                BorderBrush = accentBrush,
                BorderThickness = new Thickness(1),
                DisplayMemberPath = "Name"
            };

            foreach (var extractor in extractors)
            {
                extractorList.Items.Add(extractor);
            }

            extractorList.SelectionChanged += (s, e) =>
            {
                SelectedExtractor =
                    extractorList.SelectedItem as DetectedExtractor;

                selectedName.Text = SelectedExtractor == null
                    ? "Selected: None"
                    : "Selected: " + SelectedExtractor.Name;
            };

            defaultCheckBox = new CheckBox
            {
                Content = "Make this the default extractor for this extension",
                Foreground = foregroundBrush,
                Margin = new Thickness(0, 14, 0, 14)
            };

            var browseButton = CreateButton(
                "Browse for extractor manually");

            browseButton.Height = 35;
            browseButton.Margin = new Thickness(0, 0, 0, 12);
            browseButton.Click += BrowseButton_Click;

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var cancelButton = CreateButton("Cancel");

            cancelButton.Width = 90;
            cancelButton.Height = 34;
            cancelButton.Margin = new Thickness(0, 0, 10, 0);

            cancelButton.Click += (s, e) =>
            {
                DialogResult = false;
            };

            var confirmButton = CreateButton("Continue");

            confirmButton.Width = 100;
            confirmButton.Height = 34;
            confirmButton.Margin = new Thickness(0, 0, 10, 0);
            confirmButton.Click += ConfirmSelection;

            buttonPanel.Children.Add(confirmButton);
            buttonPanel.Children.Add(cancelButton);

            mainPanel.Children.Add(heading);
            mainPanel.Children.Add(description);
            mainPanel.Children.Add(selectedName);
            mainPanel.Children.Add(extractorList);
            mainPanel.Children.Add(defaultCheckBox);
            mainPanel.Children.Add(browseButton);
            mainPanel.Children.Add(buttonPanel);

            Content = mainPanel;

            if (extractors.Count > 0)
            {
                extractorList.SelectedIndex = 0;
            }
        }

        private Button CreateButton(string text)
        {
            return new Button
            {
                Content = text,
                Background = buttonBrush,
                Foreground = foregroundBrush,
                BorderBrush = accentBrush,
                BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand
            };
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select Extractor Executable",
                Filter = "Executable files (*.exe)|*.exe",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() != true)
                return;

            string path = dialog.FileName;

            var manualExtractor = new DetectedExtractor
            {
                Name = Path.GetFileNameWithoutExtension(path),
                ExecutablePath = path,
                SupportedFormats = new List<string>(),
                IsWindowsBuiltIn = false,
                IsVerified = false
            };

            var existing = extractors.FirstOrDefault(x =>
                string.Equals(
                    x.ExecutablePath,
                    path,
                    StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                manualExtractor = existing;
            }
            else
            {
                extractors.Add(manualExtractor);
                extractorList.Items.Add(manualExtractor);
            }

            extractorList.SelectedItem = manualExtractor;
            extractorList.ScrollIntoView(manualExtractor);
        }

        private void ConfirmSelection(object sender, RoutedEventArgs e)
        {
            SelectedExtractor =
                extractorList.SelectedItem as DetectedExtractor;

            if (SelectedExtractor == null)
            {
                MessageBox.Show(
                    "Please select an extractor.",
                    "No Extractor Selected",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            MakeDefault = defaultCheckBox.IsChecked == true;

            DialogResult = true;
        }
    }
}

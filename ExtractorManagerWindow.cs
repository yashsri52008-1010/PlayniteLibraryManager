
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PlayniteLibraryManager
{
    public class ExtractorManagerWindow : Window
    {
        private readonly ListBox extractorList;
        private readonly TextBlock selectedName;

        private readonly Brush backgroundBrush =
            new SolidColorBrush(Color.FromRgb(32, 32, 32));

        private readonly Brush cardBrush =
            new SolidColorBrush(Color.FromRgb(48, 48, 48));

        private readonly Brush primaryTextBrush = Brushes.White;

        private readonly Brush secondaryTextBrush = Brushes.LightGray;

        private readonly Brush accentBrush =
            new SolidColorBrush(Color.FromRgb(65, 65, 65));

        private readonly Brush borderBrush =
            new SolidColorBrush(Color.FromRgb(100, 100, 100));

        public ExtractorManagerWindow()
        {
            Title = "Extractor Manager";
            Width = 530;
            Height = 590;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Background = backgroundBrush;
            Foreground = primaryTextBrush;

            var panel = new StackPanel
            {
                Margin = new Thickness(22)
            };

            panel.Children.Add(new TextBlock
            {
                Text = "Extractor Manager",
                FontSize = 23,
                FontWeight = FontWeights.Bold,
                Foreground = primaryTextBrush,
                Margin = new Thickness(0, 0, 0, 10)
            });

            panel.Children.Add(new TextBlock
            {
                Text = "Automatically detected extraction software",
                FontSize = 13,
                Foreground = secondaryTextBrush,
                Margin = new Thickness(0, 0, 0, 15)
            });

            selectedName = new TextBlock
            {
                Text = "Selected: None",
                FontSize = 14,
                Foreground = primaryTextBrush,
                Background = cardBrush,
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 10)
            };

            extractorList = new ListBox
            {
                Height = 290,
                Background = cardBrush,
                Foreground = primaryTextBrush,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                DisplayMemberPath = "Name"
            };

            var detected = ExtractorDiscovery.DetectAll();

            foreach (var extractor in detected)
            {
                extractorList.Items.Add(extractor);
            }

            extractorList.SelectionChanged += (s, e) =>
            {
                var selected =
                    extractorList.SelectedItem as DetectedExtractor;

                selectedName.Text = selected == null
                    ? "Selected: None"
                    : "Selected: " + selected.Name;
            };

            panel.Children.Add(selectedName);
            panel.Children.Add(extractorList);

            panel.Children.Add(new TextBlock
            {
                Text = detected.Count + " extractor(s) detected.",
                Foreground = secondaryTextBrush,
                Margin = new Thickness(0, 12, 0, 10)
            });

            var closeButton = new Button
            {
                Content = "Close",
                Width = 100,
                Height = 36,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0),
                Background = accentBrush,
                Foreground = primaryTextBrush,
                BorderBrush = borderBrush,
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };

            closeButton.Click += (s, e) => Close();

            panel.Children.Add(closeButton);

            Content = panel;

            if (extractorList.Items.Count > 0)
                extractorList.SelectedIndex = 0;
        }
    }
}

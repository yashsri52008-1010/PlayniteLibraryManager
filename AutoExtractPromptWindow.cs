
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace PlayniteLibraryManager
{
    public class AutoExtractPromptWindow : Window
    {
        private readonly DispatcherTimer timer;
        private readonly TextBlock countdownText;
        private readonly TextBlock mutedText;

        private int remainingSeconds = 10;

        private readonly Brush windowBrush =
            new SolidColorBrush(Color.FromRgb(35, 35, 35));

        private readonly Brush foregroundBrush = Brushes.White;

        private readonly Brush mutedBrush = Brushes.LightGray;

        private readonly Brush buttonBrush =
            new SolidColorBrush(Color.FromRgb(55, 55, 55));

        private readonly Brush accentBrush =
            new SolidColorBrush(Color.FromRgb(90, 140, 200));

        public bool ShouldExtract { get; private set; }

        public AutoExtractPromptWindow(string archiveName)
        {
            Title = "Archive Detected";
            Width = 430;
            Height = 250;
            MinHeight = 240;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            Background = windowBrush;
            Foreground = foregroundBrush;

            StackPanel mainPanel = new StackPanel
            {
                Margin = new Thickness(24),
                VerticalAlignment = VerticalAlignment.Center
            };

            TextBlock titleText = new TextBlock
            {
                Text = "Archive Download Completed",
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = foregroundBrush,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };

            TextBlock archiveText = new TextBlock
            {
                Text = archiveName,
                FontSize = 13,
                Foreground = mutedBrush,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            };

            mutedText = new TextBlock
            {
                Text = "Do you want to extract this archive now?",
                FontSize = 13,
                Foreground = foregroundBrush,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };

            countdownText = new TextBlock
            {
                Text = "Automatic extraction in 10 seconds...",
                FontSize = 12,
                Foreground = accentBrush,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 18)
            };

            StackPanel buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            Button extractButton = CreateButton("Extract Now", accentBrush);
            extractButton.Margin = new Thickness(0, 0, 10, 0);

            extractButton.Click += (sender, args) =>
            {
                ShouldExtract = true;
                Close();
            };

            Button cancelButton = CreateButton("Cancel", buttonBrush);

            cancelButton.Click += (sender, args) =>
            {
                ShouldExtract = false;
                Close();
            };

            buttonPanel.Children.Add(extractButton);
            buttonPanel.Children.Add(cancelButton);

            mainPanel.Children.Add(titleText);
            mainPanel.Children.Add(archiveText);
            mainPanel.Children.Add(mutedText);
            mainPanel.Children.Add(countdownText);
            mainPanel.Children.Add(buttonPanel);

            Content = mainPanel;

            timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };

            timer.Tick += Timer_Tick;

            Loaded += (sender, args) =>
            {
                Activate();
                timer.Start();
            };

            Closed += (sender, args) =>
            {
                timer.Stop();
            };
        }

        private Button CreateButton(string text, Brush background)
        {
            return new Button
            {
                Content = text,
                Width = 115,
                Height = 34,
                Background = background,
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(
                    Color.FromRgb(85, 85, 85)),
                BorderThickness = new Thickness(1),
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            remainingSeconds--;

            if (remainingSeconds <= 0)
            {
                timer.Stop();
                ShouldExtract = true;
                Close();
                return;
            }

            countdownText.Text =
                "Automatic extraction in " +
                remainingSeconds +
                " seconds...";
        }
    }
}

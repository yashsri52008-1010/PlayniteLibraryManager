
using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PlayniteLibraryManager
{
    public class ExtractionProgressWindow : Window
    {
        private readonly ProgressBar progressBar;
        private readonly TextBlock percentageText;
        private readonly TextBlock statusText;
        private readonly Button cancelButton;
        private readonly CancellationTokenSource cancellationSource;

        public CancellationToken CancellationToken
        {
            get { return cancellationSource.Token; }
        }

        public bool IsCancellationRequested
        {
            get { return cancellationSource.IsCancellationRequested; }
        }

        public ExtractionProgressWindow(string extractorName)
        {
            cancellationSource = new CancellationTokenSource();

            Title = "Extracting Archive";
            Width = 480;
            Height = 280;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Background = new SolidColorBrush(
                Color.FromRgb(35, 35, 35));
            Foreground = Brushes.White;

            var panel = new StackPanel
            {
                Margin = new Thickness(25)
            };

            var heading = new TextBlock
            {
                Text = "Extracting with " + extractorName,
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 20)
            };

            statusText = new TextBlock
            {
                Text = "Preparing extraction...",
                FontSize = 13,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 12)
            };

            progressBar = new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Height = 22,
                IsIndeterminate = true
            };

            percentageText = new TextBlock
            {
                Text = "Waiting...",
                FontSize = 13,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 15)
            };

            cancelButton = new Button
            {
                Content = "Cancel",
                Width = 100,
                Height = 32,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            cancelButton.Click += (sender, args) =>
            {
                RequestCancellation();
            };

            panel.Children.Add(heading);
            panel.Children.Add(statusText);
            panel.Children.Add(progressBar);
            panel.Children.Add(percentageText);
            panel.Children.Add(cancelButton);

            Content = panel;

            Closing += (sender, args) =>
            {
                if (!cancellationSource.IsCancellationRequested)
                {
                    cancellationSource.Cancel();
                }
            };
        }

        private void RequestCancellation()
        {
            if (!cancellationSource.IsCancellationRequested)
            {
                cancellationSource.Cancel();
                cancelButton.IsEnabled = false;
                cancelButton.Content = "Cancelling...";
                statusText.Text = "Stopping extraction...";
            }
        }

        public void UpdateProgress(int percentage)
        {
            Dispatcher.Invoke(() =>
            {
                if (IsCancellationRequested)
                    return;

                percentage = Math.Max(0, Math.Min(100, percentage));

                progressBar.IsIndeterminate = false;
                progressBar.Value = percentage;

                percentageText.Text = percentage + "%";
                statusText.Text = "Extracting files...";
            });
        }

        public void SetStatus(string message)
        {
            Dispatcher.Invoke(() =>
            {
                statusText.Text = message;
            });
        }

        public void Complete()
        {
            Dispatcher.Invoke(() =>
            {
                progressBar.IsIndeterminate = false;
                progressBar.Value = 100;
                percentageText.Text = "100%";
                statusText.Text = "Extraction completed!";
                cancelButton.IsEnabled = false;
            });
        }
    }
}

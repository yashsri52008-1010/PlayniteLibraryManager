
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PlayniteLibraryManager
{
    public class AddWebGameWindow : Window
    {
        private TextBox gameNameBox;
        private TextBox websiteUrlBox;

        private readonly Brush windowBrush =
            new SolidColorBrush(Color.FromRgb(35, 35, 35));

        private readonly Brush foregroundBrush =
            Brushes.White;

        private readonly Brush inputBrush =
            new SolidColorBrush(Color.FromRgb(48, 48, 48));

        private readonly Brush accentBrush =
            Brushes.Gray;

        private readonly Brush buttonBrush =
            new SolidColorBrush(Color.FromRgb(55, 55, 55));

        private readonly Brush mutedBrush =
            Brushes.LightGray;

        public string GameName { get; private set; }

        public string WebsiteUrl { get; private set; }

        public AddWebGameWindow()
        {
            Title = "Add Web Game";
            Width = 530;
            Height = 590;

            WindowStartupLocation =
                WindowStartupLocation.CenterScreen;

            ResizeMode = ResizeMode.NoResize;

            Background = windowBrush;
            Foreground = foregroundBrush;

            var panel = new StackPanel
            {
                Margin = new Thickness(25)
            };

            panel.Children.Add(new TextBlock
            {
                Text = "Add a Web Game",
                FontSize = 23,
                FontWeight = FontWeights.Bold,
                Foreground = foregroundBrush,
                Margin = new Thickness(0, 0, 0, 22)
            });

            panel.Children.Add(CreateLabel("Game Name"));

            gameNameBox = CreateTextBox("Enter game name");
            panel.Children.Add(gameNameBox);

            panel.Children.Add(CreateLabel("Download Website"));

            websiteUrlBox = CreateTextBox("Enter website URL");
            panel.Children.Add(websiteUrlBox);

            panel.Children.Add(new TextBlock
            {
                Text = "The game will be added as uninstalled.",
                Foreground = mutedBrush,
                Margin = new Thickness(0, 12, 0, 20)
            });

            var addButton = new Button
            {
                Content = "Add Game",
                Height = 42,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Background = buttonBrush,
                Foreground = foregroundBrush,
                BorderBrush = accentBrush,
                Cursor = System.Windows.Input.Cursors.Hand
            };

            addButton.Click += AddButton_Click;

            panel.Children.Add(addButton);

            Content = panel;

            Loaded += (s, e) => gameNameBox.Focus();
        }

        private TextBlock CreateLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = foregroundBrush,
                Margin = new Thickness(0, 10, 0, 7)
            };
        }

        private TextBox CreateTextBox(string placeholder)
        {
            return new TextBox
            {
                Height = 38,
                FontSize = 14,
                Padding = new Thickness(8),
                Background = inputBrush,
                Foreground = foregroundBrush,
                CaretBrush = foregroundBrush,
                BorderBrush = accentBrush,
                ToolTip = placeholder
            };
        }

        private void AddButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string name = gameNameBox.Text.Trim();
            string url = websiteUrlBox.Text.Trim();

            Uri parsedUri;

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Please enter a game name.");
                return;
            }

            if (!Uri.TryCreate(
                    url,
                    UriKind.Absolute,
                    out parsedUri) ||
                (parsedUri.Scheme != "http" &&
                 parsedUri.Scheme != "https"))
            {
                MessageBox.Show(
                    "Please enter a valid website URL.");

                return;
            }

            GameName = name;
            WebsiteUrl = url;

            DialogResult = true;
        }
    }
}

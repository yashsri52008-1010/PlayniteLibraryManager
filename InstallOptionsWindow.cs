
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PlayniteLibraryManager
{
    public enum InstallChoice
    {
        None,
        OpenDownloadSite,
        ExtractFile,
        SelectExe
    }

    public class InstallOptionsWindow : Window
    {
        public InstallChoice SelectedAction { get; private set; }

        public InstallOptionsWindow()
        {
            Title = "Game Installation";
            Width = 530;
            Height = 500;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Background = new SolidColorBrush(
                Color.FromRgb(30, 30, 30));
            Foreground = Brushes.White;

            var panel = new StackPanel
            {
                Margin = new Thickness(25)
            };

            panel.Children.Add(new TextBlock
            {
                Text = "Game Installation",
                FontSize = 23,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 10)
            });

            panel.Children.Add(new TextBlock
            {
                Text = "Choose what you want to do:",
                FontSize = 14,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 22)
            });

            AddOption(
                panel,
                "Open Download Site",
                "Open the game's download webpage.",
                InstallChoice.OpenDownloadSite);

            AddOption(
                panel,
                "Extract File",
                "Choose an archive and extract its contents.",
                InstallChoice.ExtractFile);

            AddOption(
                panel,
                "Select EXE",
                "Choose the game's executable file.",
                InstallChoice.SelectExe);

            var cancelButton = new Button
            {
                Content = "Cancel",
                Height = 38,
                Width = 100,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };

            cancelButton.Click += (s, e) =>
            {
                DialogResult = false;
            };

            panel.Children.Add(cancelButton);

            Content = panel;
        }

        private void AddOption(
            StackPanel panel,
            string title,
            string description,
            InstallChoice choice)
        {
            var button = new Button
            {
                Height = 92,
                Margin = new Thickness(0, 0, 0, 13),
                Padding = new Thickness(14),
                HorizontalContentAlignment =
                    HorizontalAlignment.Left,
                Background = new SolidColorBrush(
                    Color.FromRgb(48, 48, 48)),
                Foreground = Brushes.White,
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1)
            };

            var content = new StackPanel();

            content.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });

            content.Children.Add(new TextBlock
            {
                Text = description,
                FontSize = 12,
                Foreground = Brushes.LightGray,
                Margin = new Thickness(0, 6, 0, 0)
            });

            button.Content = content;

            button.Click += (s, e) =>
            {
                SelectedAction = choice;
                DialogResult = true;
            };

            panel.Children.Add(button);
        }
    }
}

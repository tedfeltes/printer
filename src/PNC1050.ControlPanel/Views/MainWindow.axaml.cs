using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace PNC1050.ControlPanel.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void OnMinimizeClick(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private async void OnAboutClick(object? sender, RoutedEventArgs e)
    {
        var close = new Button
        {
            Content = "OK",
            Width = 75,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
        };
        close.Classes.Add("win95");

        var dlg = new Window
        {
            Title = "About PNC-1050",
            Width = 360,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Brushes.Teal,
            Content = new Border
            {
                Margin = new Avalonia.Thickness(8),
                Background = Brush.Parse("#C0C0C0"),
                BorderBrush = Brushes.Black,
                BorderThickness = new Avalonia.Thickness(1),
                Padding = new Avalonia.Thickness(12),
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = "PNC-1050 Control Panel",
                            FontWeight = FontWeight.Bold,
                            FontSize = 12
                        },
                        new TextBlock { Text = "Windows 95-style configuration & plot queue", FontSize = 11 },
                        new TextBlock { Text = $"Version {PNC1050.Core.VersionInfo.Version}", FontSize = 11 },
                        new TextBlock { Text = "Vector plotting for Roland PNC-1050", FontSize = 11 },
                        close
                    }
                }
            }
        };

        // Avalonia 12: borderless via WindowDecorations if available
        try { dlg.SetValue(Window.WindowDecorationsProperty, WindowDecorations.None); }
        catch { /* older API */ }

        close.Click += (_, _) => dlg.Close();
        await dlg.ShowDialog(this);
    }
}

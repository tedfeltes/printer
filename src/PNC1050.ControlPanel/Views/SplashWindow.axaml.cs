using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace PNC1050.ControlPanel.Views;

public partial class SplashWindow : Window
{
    private readonly TextBlock _statusText;
    private readonly Border _progressBlocks;
    private readonly TextBlock _marquee;
    private readonly Image _hourglass;
    private bool _running = true;

    public SplashWindow()
    {
        AvaloniaXamlLoader.Load(this);
        _statusText = this.FindControl<TextBlock>("StatusText")!;
        _progressBlocks = this.FindControl<Border>("ProgressBlocks")!;
        _marquee = this.FindControl<TextBlock>("Marquee")!;
        _hourglass = this.FindControl<Image>("Hourglass")!;
    }

    public async Task RunIntroAsync()
    {
        var messages = new[]
        {
            "Loading configuration store…",
            "Detecting COM ports…",
            "Starting plot queue…",
            "Applying Windows 95 look & feel…",
            "Ready."
        };

        _ = AnimateMarqueeAsync();
        _ = AnimateHourglassAsync();

        for (var i = 0; i < messages.Length; i++)
        {
            _statusText.Text = messages[i];
            var target = (i + 1) * (360.0 / messages.Length);
            await AnimateProgressAsync(target);
            await Task.Delay(280);
        }

        _running = false;
        await Task.Delay(200);
    }

    private async Task AnimateProgressAsync(double targetWidth)
    {
        while (_progressBlocks.Width < targetWidth - 1)
        {
            _progressBlocks.Width = Math.Min(targetWidth, _progressBlocks.Width + 12);
            await Task.Delay(40);
        }
        _progressBlocks.Width = targetWidth;
    }

    private async Task AnimateMarqueeAsync()
    {
        var baseText = "■ ■ ■  Please wait  ■ ■ ■     ";
        var i = 0;
        while (_running)
        {
            _marquee.Text = baseText[i..] + baseText[..i];
            i = (i + 1) % baseText.Length;
            await Task.Delay(120);
        }
    }

    private async Task AnimateHourglassAsync()
    {
        while (_running)
        {
            _hourglass.Opacity = 1;
            await Task.Delay(400);
            if (!_running) break;
            _hourglass.Opacity = 0.35;
            await Task.Delay(200);
        }
        _hourglass.Opacity = 1;
    }
}

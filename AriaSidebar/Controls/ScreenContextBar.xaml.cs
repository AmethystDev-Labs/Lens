using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AriaSidebar.Controls;

public sealed partial class ScreenContextBar : UserControl
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public bool IsAware => AwarenessToggle.IsOn;
    public event EventHandler<bool>? AwarenessChanged;

    private DispatcherTimer _pollTimer;

    public ScreenContextBar()
    {
        InitializeComponent();

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _pollTimer.Tick += (_, _) => UpdateForegroundApp();
        _pollTimer.Start();
    }

    private void UpdateForegroundApp()
    {
        if (!IsAware) return;

        var hwnd = GetForegroundWindow();
        var sb = new StringBuilder(256);
        GetWindowText(hwnd, sb, 256);
        var title = sb.ToString();

        GetWindowThreadProcessId(hwnd, out uint pid);
        try
        {
            var proc = System.Diagnostics.Process.GetProcessById((int)pid);
            var name = proc.ProcessName;
            AppNameText.Text = string.IsNullOrEmpty(title)
                ? $"Watching: {name}"
                : $"Watching: {title.TruncateAt(35)}";
        }
        catch { }
    }

    private void AwarenessToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (IsAware)
        {
            _pollTimer.Start();
            AppNameText.Text = "Screen awareness ON";
        }
        else
        {
            _pollTimer.Stop();
            AppNameText.Text = "Screen awareness OFF";
        }

        AwarenessChanged?.Invoke(this, IsAware);
    }
}

internal static class StringExtensions
{
    public static string TruncateAt(this string s, int max) =>
        s.Length <= max ? s : s[..max] + "…";
}

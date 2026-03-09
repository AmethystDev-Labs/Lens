using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

namespace AriaSidebar.Helpers;

/// <summary>
/// Registers a system-wide hotkey and raises Pressed when triggered.
/// Dispose to unregister.
/// </summary>
public sealed class GlobalHotkey : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private static int _idCounter = 9000;

    private readonly IntPtr _hwnd;
    private readonly int _id;
    private bool _disposed;

    public event EventHandler? Pressed;

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public GlobalHotkey(IntPtr hwnd, uint modifiers, uint vk)
    {
        _hwnd = hwnd;
        _id = System.Threading.Interlocked.Increment(ref _idCounter);

        if (!RegisterHotKey(hwnd, _id, modifiers, vk))
            throw new InvalidOperationException($"Could not register hotkey (id={_id}). Another app may have claimed it.");

        // Hook the window message pump
        WinProc.Subscribe(hwnd, WM_HOTKEY, OnMessage);
    }

    private void OnMessage(IntPtr wParam, IntPtr lParam)
    {
        if ((int)wParam == _id)
            Pressed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        UnregisterHotKey(_hwnd, _id);
        WinProc.Unsubscribe(_hwnd, WM_HOTKEY, OnMessage);
    }
}

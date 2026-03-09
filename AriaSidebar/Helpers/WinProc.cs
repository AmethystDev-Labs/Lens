using System.Runtime.InteropServices;

namespace AriaSidebar.Helpers;

/// <summary>
/// Minimal Win32 subclassing helper.
/// Lets multiple subscribers listen for specific WM_ messages on a window.
/// </summary>
public static class WinProc
{
    private delegate IntPtr WndProcDelegate(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")] static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, WndProcDelegate newProc);
    [DllImport("user32.dll")] static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    private const int GWLP_WNDPROC = -4;

    private static readonly Dictionary<IntPtr, IntPtr> _original = new();
    private static readonly Dictionary<(IntPtr hwnd, uint msg), List<Action<IntPtr, IntPtr>>> _handlers = new();
    private static WndProcDelegate? _proc; // keep alive

    public static void Subscribe(IntPtr hwnd, uint msg, Action<IntPtr, IntPtr> handler)
    {
        var key = (hwnd, msg);
        if (!_handlers.TryGetValue(key, out var list))
        {
            _handlers[key] = list = new List<Action<IntPtr, IntPtr>>();
        }
        list.Add(handler);

        if (!_original.ContainsKey(hwnd))
        {
            _proc = (h, m, w, l) =>
            {
                if (_handlers.TryGetValue((h, m), out var handlers))
                    foreach (var h2 in handlers) h2(w, l);
                return CallWindowProc(_original[h], h, m, w, l);
            };
            _original[hwnd] = SetWindowLongPtr(hwnd, GWLP_WNDPROC, _proc);
        }
    }

    public static void Unsubscribe(IntPtr hwnd, uint msg, Action<IntPtr, IntPtr> handler)
    {
        var key = (hwnd, msg);
        if (_handlers.TryGetValue(key, out var list))
            list.Remove(handler);
    }
}

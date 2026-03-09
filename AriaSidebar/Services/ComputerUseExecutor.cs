using System.Runtime.InteropServices;
using System.Text.Json;
using AriaSidebar.Models;

namespace AriaSidebar.Services;

/// <summary>
/// Executes computer_use actions received from GPT-5.4.
/// Maps to Win32 SendInput for mouse/keyboard, clipboard for type actions.
/// </summary>
public static class ComputerUseExecutor
{
    // ── Win32 Imports ─────────────────────────────────────────────────────────

    [DllImport("user32.dll")] static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint dwFlags, int dx, int dy, uint cButtons, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] static extern short VkKeyScan(char ch);

    private const uint MOUSEEVENTF_LEFTDOWN  = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP    = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP   = 0x0010;
    private const uint MOUSEEVENTF_WHEEL     = 0x0800;
    private const uint KEYEVENTF_KEYDOWN     = 0x0000;
    private const uint KEYEVENTF_KEYUP       = 0x0002;
    private const uint KEYEVENTF_UNICODE     = 0x0004;
    private const uint INPUT_MOUSE    = 0;
    private const uint INPUT_KEYBOARD = 1;

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

    // ── Dispatch ──────────────────────────────────────────────────────────────

    /// <summary>Executes a single action. Returns a human-readable result string.</summary>
    public static async Task<string> ExecuteAsync(ComputerUseAction action)
    {
        var args = JsonDocument.Parse(action.ArgumentsJson).RootElement;

        return action.Name switch
        {
            "click"          => ExecuteClick(args),
            "double_click"   => ExecuteDoubleClick(args),
            "right_click"    => ExecuteRightClick(args),
            "move"           => ExecuteMove(args),
            "drag"           => ExecuteDrag(args),
            "type"           => await ExecuteTypeAsync(args),
            "key"            => ExecuteKey(args),
            "scroll"         => ExecuteScroll(args),
            "screenshot"     => "screenshot",   // caller handles
            _                => $"Unknown action: {action.Name}"
        };
    }

    // ── Action implementations ────────────────────────────────────────────────

    private static string ExecuteClick(JsonElement args)
    {
        var (x, y) = GetXY(args);
        SetCursorPos(x, y);
        Thread.Sleep(30);
        mouse_event(MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_LEFTUP, x, y, 0, UIntPtr.Zero);
        return $"Clicked ({x},{y})";
    }

    private static string ExecuteDoubleClick(JsonElement args)
    {
        var (x, y) = GetXY(args);
        SetCursorPos(x, y);
        Thread.Sleep(30);
        mouse_event(MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_LEFTUP, x, y, 0, UIntPtr.Zero);
        Thread.Sleep(50);
        mouse_event(MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_LEFTUP, x, y, 0, UIntPtr.Zero);
        return $"Double-clicked ({x},{y})";
    }

    private static string ExecuteRightClick(JsonElement args)
    {
        var (x, y) = GetXY(args);
        SetCursorPos(x, y);
        Thread.Sleep(30);
        mouse_event(MOUSEEVENTF_RIGHTDOWN | MOUSEEVENTF_RIGHTUP, x, y, 0, UIntPtr.Zero);
        return $"Right-clicked ({x},{y})";
    }

    private static string ExecuteMove(JsonElement args)
    {
        var (x, y) = GetXY(args);
        SetCursorPos(x, y);
        return $"Moved cursor to ({x},{y})";
    }

    private static string ExecuteDrag(JsonElement args)
    {
        var startX = args.GetProperty("startX").GetInt32();
        var startY = args.GetProperty("startY").GetInt32();
        var endX   = args.GetProperty("endX").GetInt32();
        var endY   = args.GetProperty("endY").GetInt32();

        SetCursorPos(startX, startY);
        Thread.Sleep(30);
        mouse_event(MOUSEEVENTF_LEFTDOWN, startX, startY, 0, UIntPtr.Zero);
        Thread.Sleep(50);

        // Smooth drag
        int steps = 20;
        for (int i = 1; i <= steps; i++)
        {
            int cx = startX + (endX - startX) * i / steps;
            int cy = startY + (endY - startY) * i / steps;
            SetCursorPos(cx, cy);
            Thread.Sleep(10);
        }

        mouse_event(MOUSEEVENTF_LEFTUP, endX, endY, 0, UIntPtr.Zero);
        return $"Dragged ({startX},{startY}) → ({endX},{endY})";
    }

    private static async Task<string> ExecuteTypeAsync(JsonElement args)
    {
        var text = args.GetProperty("text").GetString() ?? "";

        // Use clipboard paste for speed and Unicode correctness
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(
            new Windows.ApplicationModel.DataTransfer.DataPackage().Also(dp => dp.SetText(text)));

        await Task.Delay(50);

        // Ctrl+V
        SendKeyCombo(0x11 /* VK_CONTROL */, 0x56 /* V */);
        return $"Typed {text.Length} chars";
    }

    private static string ExecuteKey(JsonElement args)
    {
        var key = args.GetProperty("key").GetString() ?? "";
        var vk = KeyNameToVK(key);
        if (vk == 0) return $"Unknown key: {key}";

        SendVK(vk, down: true);
        Thread.Sleep(20);
        SendVK(vk, down: false);
        return $"Pressed key: {key}";
    }

    private static string ExecuteScroll(JsonElement args)
    {
        var (x, y) = GetXY(args);
        var dir = args.TryGetProperty("direction", out var d) ? d.GetString() : "down";
        int amount = args.TryGetProperty("amount", out var a) ? a.GetInt32() : 3;
        uint delta = (uint)(120 * amount * (dir == "up" ? 1 : -1));

        SetCursorPos(x, y);
        mouse_event(MOUSEEVENTF_WHEEL, x, y, delta, UIntPtr.Zero);
        return $"Scrolled {dir} at ({x},{y})";
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static (int x, int y) GetXY(JsonElement args) =>
        (args.GetProperty("x").GetInt32(), args.GetProperty("y").GetInt32());

    private static void SendKeyCombo(byte modifier, byte key)
    {
        SendVK(modifier, true);
        SendVK(key, true);
        Thread.Sleep(20);
        SendVK(key, false);
        SendVK(modifier, false);
    }

    [DllImport("user32.dll")] static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    private static void SendVK(byte vk, bool down) =>
        keybd_event(vk, 0, down ? KEYEVENTF_KEYDOWN : KEYEVENTF_KEYUP, UIntPtr.Zero);

    private static byte KeyNameToVK(string name) => name.ToLower() switch
    {
        "enter" or "return" => 0x0D,
        "escape" or "esc"   => 0x1B,
        "tab"               => 0x09,
        "backspace"         => 0x08,
        "delete"            => 0x2E,
        "space"             => 0x20,
        "ctrl+a"            => 0x41, // handled via combo
        "f5"                => 0x74,
        "f11"               => 0x7A,
        _ when name.Length == 1 => (byte)VkKeyScan(name[0]),
        _ => 0
    };

    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public INPUTUNION u; }
    [StructLayout(LayoutKind.Explicit)] struct INPUTUNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx,dy; public uint mouseData,dwFlags,time; public UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk,wScan; public uint dwFlags,time; public UIntPtr dwExtraInfo; }
}

// Fluent helper
internal static class ObjectExtensions
{
    public static T Also<T>(this T obj, Action<T> action) { action(obj); return obj; }
}

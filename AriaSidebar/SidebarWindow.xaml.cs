using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;
using WinRT.Interop;
using AriaSidebar.Helpers;

namespace AriaSidebar;

/// <summary>
/// The main sidebar window — anchored to the right edge of the primary monitor,
/// always on top, with slide-in/out animation.
/// </summary>
public sealed partial class SidebarWindow : Window
{
    private const int SidebarWidth = 380;
    private const int CollapseHandleWidth = 6; // visible sliver when collapsed

    private AppWindow _appWindow;
    private OverlappedPresenter _presenter;
    private bool _isExpanded = true;

    // Hotkey registration
    private GlobalHotkey? _hotkey;

    public SidebarWindow()
    {
        InitializeComponent();
        _appWindow = GetAppWindow();
        _presenter = OverlappedPresenter.Create();

        ConfigureWindow();
        PositionOnRightEdge();
        RegisterHotkey();
    }

    // ── Window configuration ──────────────────────────────────────────────────

    private void ConfigureWindow()
    {
        // Frameless, always-on-top, no taskbar entry
        _presenter.IsResizable = false;
        _presenter.IsMaximizable = false;
        _presenter.IsMinimizable = false;
        _presenter.SetBorderAndTitleBar(false, false);

        _appWindow.SetPresenter(_presenter);
        _appWindow.IsShownInSwitchers = false; // hide from Alt+Tab

        // Mica Alt backdrop for that Windows 11 feel
        if (MicaController.IsSupported())
        {
            SystemBackdrop = new MicaBackdrop
            {
                Kind = Microsoft.UI.Composition.SystemBackdrops.MicaKind.BaseAlt
            };
        }
        else
        {
            SystemBackdrop = new DesktopAcrylicBackdrop();
        }
    }

    private void PositionOnRightEdge()
    {
        var displayArea = DisplayArea.Primary;
        var workArea = displayArea.WorkArea;

        int height = workArea.Height;
        int x = workArea.X + workArea.Width - SidebarWidth;
        int y = workArea.Y;

        _appWindow.MoveAndResize(new RectInt32(x, y, SidebarWidth, height));
    }

    // ── Expand / Collapse ─────────────────────────────────────────────────────

    public void Toggle()
    {
        if (_isExpanded) Collapse();
        else Expand();
    }

    private void Expand()
    {
        _isExpanded = true;
        var displayArea = DisplayArea.Primary;
        var workArea = displayArea.WorkArea;

        int x = workArea.X + workArea.Width - SidebarWidth;
        _appWindow.MoveAndResize(new RectInt32(x, workArea.Y, SidebarWidth, workArea.Height));

        // Animate content in
        var storyboard = (Storyboard)Resources["SlideInStoryboard"];
        storyboard.Begin();
    }

    private void Collapse()
    {
        _isExpanded = false;
        var displayArea = DisplayArea.Primary;
        var workArea = displayArea.WorkArea;

        // Slide out, leave a tiny drag handle
        int x = workArea.X + workArea.Width - CollapseHandleWidth;
        _appWindow.MoveAndResize(new RectInt32(x, workArea.Y, CollapseHandleWidth, workArea.Height));
    }

    // ── Global Hotkey (Win + Shift + A) ───────────────────────────────────────

    private void RegisterHotkey()
    {
        var hwnd = WindowNative.GetWindowHandle(this);
        _hotkey = new GlobalHotkey(hwnd, modifiers: 0x0006 /* MOD_WIN | MOD_SHIFT */, vk: 0x41 /* A */);
        _hotkey.Pressed += (_, _) => DispatcherQueue.TryEnqueue(Toggle);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private AppWindow GetAppWindow()
    {
        var hwnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        return AppWindow.GetFromWindowId(windowId);
    }

    protected override void OnClosed(object sender, WindowEventArgs args)
    {
        _hotkey?.Dispose();
        base.OnClosed(sender, args);
    }
}

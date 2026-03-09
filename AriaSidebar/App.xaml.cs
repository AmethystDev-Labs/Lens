using Microsoft.UI.Xaml;

namespace AriaSidebar;

public partial class App : Application
{
    private SidebarWindow? _sidebarWindow;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _sidebarWindow = new SidebarWindow();
        _sidebarWindow.Activate();
    }
}

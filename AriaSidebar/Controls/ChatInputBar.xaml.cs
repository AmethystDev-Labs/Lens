using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace AriaSidebar.Controls;

public sealed partial class ChatInputBar : UserControl
{
    public event EventHandler<string>? MessageSubmitted;

    public ChatInputBar() => InitializeComponent();

    private void Submit()
    {
        var text = InputBox.Text.Trim();
        if (string.IsNullOrEmpty(text)) return;
        InputBox.Text = "";
        MessageSubmitted?.Invoke(this, text);
    }

    private void SendBtn_Click(object sender, RoutedEventArgs e) => Submit();

    private void InputBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        // Enter to send; Shift+Enter for newline
        if (e.Key == Windows.System.VirtualKey.Enter &&
            !Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(
                Windows.System.VirtualKey.Shift).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down))
        {
            e.Handled = true;
            Submit();
        }
    }
}

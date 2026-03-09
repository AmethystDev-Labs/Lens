using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using AriaSidebar.Models;
using AriaSidebar.Services;

namespace AriaSidebar.ViewModels;

public partial class ChatViewModel : ObservableObject
{
    private readonly GptService _gpt;

    [ObservableProperty] bool _isScreenAware = true;
    [ObservableProperty] bool _isLoading;
    [ObservableProperty] string _statusText = "Ready";

    public ObservableCollection<ChatMessage> Messages { get; } = new();

    // History sent to API (keeps full context)
    private readonly List<ChatMessage> _history = new();

    public ChatViewModel(string apiKey)
    {
        _gpt = new GptService(apiKey);
    }

    [RelayCommand]
    public async Task SendAsync(string userText, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userText)) return;

        // Add user message to UI
        var userMsg = new ChatMessage("user", userText);
        Messages.Add(userMsg);
        _history.Add(userMsg);

        IsLoading = true;
        StatusText = "Thinking…";

        // Optionally capture screen
        string? screenshot = null;
        if (IsScreenAware)
        {
            StatusText = "Capturing screen…";
            screenshot = await Task.Run(() => ScreenCaptureService.CaptureAsBase64());
        }

        // Stream response
        var assistantMsg = new ChatMessage("assistant", "");
        Messages.Add(assistantMsg);

        try
        {
            await foreach (var chunk in _gpt.StreamAsync(_history, userText, screenshot,
                onAction: async action =>
                {
                    StatusText = $"Executing: {action.Name}…";
                    var result = await ComputerUseExecutor.ExecuteAsync(action);

                    // Append action annotation to message
                    assistantMsg.AppendAction(action.Name, result);
                }, ct))
            {
                assistantMsg.AppendText(chunk);
            }

            _history.Add(assistantMsg);
            StatusText = "Ready";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Cancelled";
        }
        catch (Exception ex)
        {
            assistantMsg.AppendText($"\n\n⚠️ Error: {ex.Message}");
            StatusText = "Error";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public void ClearHistory()
    {
        Messages.Clear();
        _history.Clear();
        StatusText = "Ready";
    }
}

using CommunityToolkit.Mvvm.ComponentModel;

namespace AriaSidebar.Models;

/// <summary>A single message in the conversation, supporting streaming updates.</summary>
public partial class ChatMessage : ObservableObject
{
    public string Role { get; }

    [ObservableProperty] private string _content;
    [ObservableProperty] private List<ActionBadge> _actions = new();
    [ObservableProperty] private bool _isStreaming;

    public bool IsUser      => Role == "user";
    public bool IsAssistant => Role == "assistant";

    public ChatMessage(string role, string content)
    {
        Role     = role;
        _content = content;
        _isStreaming = role == "assistant" && string.IsNullOrEmpty(content);
    }

    public void AppendText(string chunk)
    {
        Content    += chunk;
        IsStreaming = false;
    }

    public void AppendAction(string name, string result)
    {
        var list = new List<ActionBadge>(Actions) { new(name, result) };
        Actions = list;
    }
}

/// <summary>A computer_use action that was executed, shown as a badge in the message.</summary>
public record ActionBadge(string Name, string Result);

/// <summary>A computer_use action received from GPT-5.4.</summary>
public record ComputerUseAction(string Name, string ArgumentsJson);

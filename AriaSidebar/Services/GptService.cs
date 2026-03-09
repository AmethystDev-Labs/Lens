using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AriaSidebar.Models;

namespace AriaSidebar.Services;

/// <summary>
/// Sends messages to GPT-5.4 with optional screen context and computer-use tools.
/// Streams the response back and surfaces any computer_use actions for execution.
/// </summary>
public class GptService
{
    private const string ApiBase = "https://api.openai.com/v1";
    private const string Model   = "gpt-5.4";           // update when GA model string confirmed
    private readonly HttpClient _http;

    public GptService(string apiKey)
    {
        _http = new HttpClient();
        _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
        _http.Timeout = TimeSpan.FromSeconds(120);
    }

    // ── Computer Use tools definition ─────────────────────────────────────────

    private static readonly object[] ComputerUseTools = new[]
    {
        new {
            type = "computer_use_preview",
            display_width_px = 1280,
            display_height_px = 720,
            environment = "windows"
        }
    };

    // ── Chat + Vision ─────────────────────────────────────────────────────────

    /// <summary>
    /// Sends a user message (optionally with a screenshot) and streams the reply.
    /// Yields text deltas; computer_use actions are raised via onAction callback.
    /// </summary>
    public async IAsyncEnumerable<string> StreamAsync(
        List<ChatMessage> history,
        string userText,
        string? screenshotBase64,
        Action<ComputerUseAction>? onAction = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        // Build message content
        var contentParts = new List<object>();

        if (screenshotBase64 is not null)
        {
            contentParts.Add(new {
                type = "image_url",
                image_url = new { url = $"data:image/jpeg;base64,{screenshotBase64}", detail = "high" }
            });
        }

        contentParts.Add(new { type = "text", text = userText });

        // Build full messages array
        var messages = new List<object>
        {
            new {
                role = "system",
                content = """
                    You are ARIA, an intelligent desktop assistant integrated into Windows.
                    You can see the user's screen and execute computer actions on their behalf.
                    
                    Guidelines:
                    - Be concise. The sidebar is narrow — avoid walls of text.
                    - When you can accomplish a task via computer_use, prefer doing it over explaining it.
                    - Before taking irreversible actions (delete, send, purchase), confirm with the user.
                    - Use markdown sparingly. Bold for emphasis, code blocks for code only.
                    """
            }
        };

        foreach (var msg in history)
            messages.Add(new { role = msg.Role, content = msg.Content });

        messages.Add(new { role = "user", content = contentParts });

        var payload = new
        {
            model    = Model,
            messages,
            tools    = ComputerUseTools,
            stream   = true,
            max_tokens = 2048
        };

        var request = new HttpRequestMessage(HttpMethod.Post, $"{ApiBase}/chat/completions")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new System.IO.StreamReader(stream);

        while (!reader.EndOfStream && !ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: ")) continue;
            var data = line["data: ".Length..];
            if (data == "[DONE]") break;

            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(data); } catch { continue; }

            using (doc)
            {
                var delta = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("delta");

                // Text delta
                if (delta.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                {
                    var text = content.GetString();
                    if (!string.IsNullOrEmpty(text)) yield return text;
                }

                // Computer use tool call
                if (delta.TryGetProperty("tool_calls", out var toolCalls))
                {
                    foreach (var tc in toolCalls.EnumerateArray())
                    {
                        if (tc.TryGetProperty("function", out var fn))
                        {
                            var actionName = fn.GetProperty("name").GetString() ?? "";
                            var argsJson   = fn.GetProperty("arguments").GetString() ?? "{}";
                            onAction?.Invoke(new ComputerUseAction(actionName, argsJson));
                        }
                    }
                }
            }
        }
    }
}

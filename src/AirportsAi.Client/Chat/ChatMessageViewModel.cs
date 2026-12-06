using System.Collections.ObjectModel;
using AirportsAi.Client.Markdown;
using AirportsAi.Contracts.Ask;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AirportsAi.Client.Chat;

/// <summary>
/// One message in the chat: a question, or the answer to one. While an answer is coming, its
/// status says what is happening and its tool calls fill in as they return; the text arrives last.
/// </summary>
public sealed partial class ChatMessageViewModel : ObservableObject
{
    public ChatMessageViewModel(ChatRole role, string text, ChatMessageState state)
    {
        Role = role;
        Text = text;
        Content = MarkdownContent.Plain(text);
        State = state;
    }

    public ChatRole Role { get; }

    /// <summary>
    /// The question, the answer in light Markdown, or why there is no answer.
    /// </summary>
    [ObservableProperty]
    public partial string Text { get; set; }

    /// <summary>
    /// The text read into paragraphs, lists and styled runs, for a page to draw: an answer's light
    /// Markdown, or a question or reason as plain text.
    /// </summary>
    [ObservableProperty]
    public partial MarkdownContent Content { get; set; }

    /// <summary>
    /// What is happening while the answer comes, for example "Searching airports…"; null otherwise.
    /// </summary>
    [ObservableProperty]
    public partial string? Status { get; set; }

    [ObservableProperty]
    public partial ChatMessageState State { get; set; }

    /// <summary>
    /// The tools the AI called for this answer, with their data, for showing the airports.
    /// </summary>
    public ObservableCollection<AskToolCall> ToolCalls { get; } = [];

    internal void Answer(AskResponse response)
    {
        Text = response.Answer;
        Content = MarkdownReader.Read(response.Answer);
        ToolCalls.Clear();
        foreach (var call in response.ToolCalls)
        {
            ToolCalls.Add(call);
        }

        Finish(ChatMessageState.Done);
    }

    internal void Fail(string reason)
    {
        Text = reason;
        Content = MarkdownContent.Plain(reason);
        Finish(ChatMessageState.Failed);
    }

    internal void Stop()
    {
        Text = "Stopped.";
        Content = MarkdownContent.Plain(Text);
        Finish(ChatMessageState.Stopped);
    }

    private void Finish(ChatMessageState state)
    {
        Status = null;
        State = state;
    }
}

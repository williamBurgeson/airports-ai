using AirportsAi.Client.Chat;

namespace AirportsAi.App.Maui.Views;

/// <summary>
/// Questions on the right in the primary container colour; answers on the left as cards.
/// </summary>
public sealed class ChatMessageTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Question { get; set; }

    public DataTemplate? Answer { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container) =>
        (item is ChatMessageViewModel { Role: ChatRole.User } ? Question : Answer)
        ?? throw new InvalidOperationException("Both chat message templates must be set.");
}

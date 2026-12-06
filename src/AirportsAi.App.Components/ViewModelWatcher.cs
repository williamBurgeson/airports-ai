using System.Collections.Specialized;
using System.ComponentModel;
using AirportsAi.Client.Chat;

namespace AirportsAi.App.Components;

/// <summary>
/// Tells a component to draw again whenever the chat changes: its own properties, its list of
/// messages, each message, and the ask command's running state. Blazor has no data binding to
/// view models, so this stands in for it.
/// </summary>
public sealed class ViewModelWatcher : IDisposable
{
    private readonly List<Action> _unsubscribe = [];
    private Action _changed = () => { };

    public void Watch(ChatViewModel chat, Func<Task> redraw)
    {
        _changed = () => _ = redraw();

        Observe(chat);
        Observe(chat.AskCommand);
        chat.Messages.CollectionChanged += OnMessagesChanged;
        _unsubscribe.Add(() => chat.Messages.CollectionChanged -= OnMessagesChanged);
        foreach (var message in chat.Messages)
        {
            Observe(message);
        }
    }

    public void Dispose()
    {
        foreach (var unsubscribe in _unsubscribe)
        {
            unsubscribe();
        }

        _unsubscribe.Clear();
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs change)
    {
        foreach (var message in change.NewItems?.OfType<INotifyPropertyChanged>() ?? [])
        {
            Observe(message);
        }

        _changed();
    }

    private void Observe(INotifyPropertyChanged source)
    {
        source.PropertyChanged += OnPropertyChanged;
        _unsubscribe.Add(() => source.PropertyChanged -= OnPropertyChanged);
    }

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e) => _changed();
}

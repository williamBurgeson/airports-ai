using AirportsAi.Client.Chat;

namespace AirportsAi.App.Maui.Views;

public partial class ChatPage : ContentPage
{
    public ChatPage(ChatViewModel chat)
    {
        InitializeComponent();
        BindingContext = chat;
    }
}

using CommunityToolkit.Mvvm.Messaging.Messages;

public class CustomerChangedMessage : ValueChangedMessage<string>
{
    public CustomerChangedMessage(string action) : base(action) { }
}
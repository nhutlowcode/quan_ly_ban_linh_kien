using CommunityToolkit.Mvvm.Messaging.Messages;

public class DanhMucChangedMessage : ValueChangedMessage<string>
{
    public DanhMucChangedMessage(string value) : base(value) { }
}
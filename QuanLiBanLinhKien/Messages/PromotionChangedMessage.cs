using CommunityToolkit.Mvvm.Messaging.Messages;

public class PromotionChangedMessage : ValueChangedMessage<string>
{
    public PromotionChangedMessage(string action) : base(action) { }
}
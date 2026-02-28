using CommunityToolkit.Mvvm.Messaging.Messages;

public class ProductChangedMessage : ValueChangedMessage<string>
{
    public ProductChangedMessage(string action) : base(action) { }
}

public class ServiceChangedMessage : ValueChangedMessage<string>
{
    public ServiceChangedMessage(string action) : base(action) { }
}
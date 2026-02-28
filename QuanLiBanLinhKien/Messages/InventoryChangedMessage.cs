public class InventoryChangedMessage
{
    public string Action { get; }
    public InventoryChangedMessage(string action) => Action = action;
}
using CommunityToolkit.Mvvm.Messaging.Messages;

namespace QuanLiBanLinhKien.ViewModel.Messages
{
    public class InvoiceChangedMessage : ValueChangedMessage<int>
    {
        public InvoiceChangedMessage(int invoiceId) : base(invoiceId)
        {
        }
    }
}
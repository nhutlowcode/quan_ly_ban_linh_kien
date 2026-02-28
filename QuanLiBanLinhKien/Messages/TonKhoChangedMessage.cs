using CommunityToolkit.Mvvm.Messaging.Messages;

namespace QuanLiBanLinhKien.ViewModel.Messages
{
    public class TonKhoChangedMessage : ValueChangedMessage<bool>
    {
        public TonKhoChangedMessage() : base(true) { }
    }
}
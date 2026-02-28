using CommunityToolkit.Mvvm.Messaging.Messages;

namespace QuanLiBanLinhKien.ViewModel.Messages
{
    public class LogoutMessage : ValueChangedMessage<bool>
    {
        public LogoutMessage() : base(true) { }
    }
}
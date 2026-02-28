using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.CustomModels
{
    public static class CurrentUser
    {
        private static string _userName = "";
        private static int? _userId;
        private static string _userRole = "";

        public static event EventHandler UserChanged;

        public static string UserName
        {
            get => _userName;
            set
            {
                _userName = value;
                UserChanged?.Invoke(null, EventArgs.Empty);
            }
        }

        public static int? UserId
        {
            get => _userId;
            set
            {
                _userId = value;
                UserChanged?.Invoke(null, EventArgs.Empty);
            }
        }

        public static string UserRole
        {
            get => _userRole;
            set
            {
                _userRole = value;
                UserChanged?.Invoke(null, EventArgs.Empty);
            }
        }
    }
}

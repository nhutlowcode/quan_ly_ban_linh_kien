using QuanLiBanLinhKien.Models;
using QuanLiBanLinhKien.CustomModels;
using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel cho chức năng đăng nhập hệ thống.
    /// Quản lý logic xác thực tài khoản, binding dữ liệu đăng nhập, và các command liên quan.
    /// </summary>
    public class LoginViewModel : BaseViewModel
    {
        #region ================== Thuộc tính đăng nhập & trạng thái ==================

        /// <summary>
        /// Cờ xác định đăng nhập thành công hay không.
        /// Được set khi thực hiện đăng nhập.
        /// </summary>
        public bool IsLogin { get; set; }

        // Tên đăng nhập nhập từ giao diện
        private string _username;
        public string UserName
        {
            get => _username;
            set { _username = value; OnPropertyChanged(); }
        }

        // Mật khẩu nhập từ giao diện (không lưu trữ dạng plain text lâu dài)
        private string _password;
        public string Password
        {
            get => _password;
            set { _password = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Tên người dùng hiện tại (dùng cho binding giao diện sau khi đăng nhập thành công)
        /// </summary>
        private string _currentUserName;
        public string CurrentUserName
        {
            get => _currentUserName;
            set { _currentUserName = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Vai trò người dùng hiện tại (dùng cho binding giao diện sau khi đăng nhập thành công)
        /// </summary>
        private string _currentUserRole;
        public string CurrentUserRole
        {
            get => _currentUserRole;
            set { _currentUserRole = value; OnPropertyChanged(); }
        }

        #endregion

        #region ================== Command cho UI ==================

        /// <summary>
        /// Command thực hiện đăng nhập khi nhấn nút "Đăng nhập".
        /// </summary>
        public ICommand LoginCommand { get; set; }

        /// <summary>
        /// Command đóng cửa sổ đăng nhập.
        /// </summary>
        public ICommand CloseCommand { get; set; }

        /// <summary>
        /// Command bắt sự kiện thay đổi mật khẩu (PasswordBox không hỗ trợ binding trực tiếp).
        /// </summary>
        public ICommand PasswordChangedCommand { get; set; }

        #endregion

        #region ================== Khởi tạo ViewModel ==================

        /// <summary>
        /// Khởi tạo ViewModel, thiết lập command và trạng thái mặc định.
        /// </summary>
        public LoginViewModel()
        {
            IsLogin = false;

            // Command đăng nhập: truyền vào Window để có thể đóng khi thành công
            LoginCommand = new RelayCommand<Window>(
                execute: (p) => { Login(p); },
                canExecute: (p) => true
            );

            // Command bắt sự kiện thay đổi PasswordBox (vì Password không thể binding trực tiếp)
            PasswordChangedCommand = new RelayCommand<PasswordBox>(
                execute: (p) => { Password = p?.Password; }, // Thêm null check
                canExecute: (p) => true
            );

            // Command đóng cửa sổ đăng nhập
            CloseCommand = new RelayCommand<Window>(
                execute: (p) => { p?.Close(); }, // Thêm null check
                canExecute: (p) => true
            );
        }

        #endregion

        #region ================== Logic đăng nhập ==================

        /// <summary>
        /// Thực hiện đăng nhập khi nhấn nút, đóng cửa sổ nếu thành công.
        /// </summary>
        /// <param name="p">Window đăng nhập</param>
        private void Login(Window p)
        {
            if (p == null) return;

            // Gọi hàm xác thực tài khoản
            Login(UserName, Password);

            // Nếu đăng nhập thành công thì đóng cửa sổ
            if (IsLogin)
            {
                p.Close();
            }
        }

        /// <summary>
        /// Xác thực tài khoản với username và password.
        /// Nếu thành công, cập nhật thông tin người dùng hiện tại.
        /// </summary>
        /// <param name="username">Tên đăng nhập</param>
        /// <param name="password">Mật khẩu</param>
        public void Login(string username, string password)
        {
            // Validate input trước khi xử lý
            if (string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show("Vui lòng nhập tên đăng nhập!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                IsLogin = false;
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                IsLogin = false;
                return;
            }

            try
            {
                using var db = new QuanLiLinhKienContext();

                // Tìm tài khoản theo username, chỉ lấy tài khoản chưa bị xóa
                var user = db.TaiKhoans
                    .Include(tk => tk.MaNhanVienNavigation)
                    .ThenInclude(nv => nv.MaVaiTroNavigation)
                    .FirstOrDefault(tk => tk.TenDangNhap == username && (tk.IsDeleted == null || tk.IsDeleted == false));

                bool loginSuccess = false;
                if (user != null)
                {
                    // Mã hóa mật khẩu nhập vào để so sánh với DB
                    string hashedPassword = HashPassword(password);
                    loginSuccess = (user.MatKhau == hashedPassword);
                }

                if (loginSuccess)
                {
                    IsLogin = true;

                    // Cập nhật thông tin người dùng hiện tại (dùng cho binding hoặc lưu trạng thái)
                    CurrentUser.UserId = user.MaNhanVienNavigation?.MaNhanVien ?? 0;
                    CurrentUser.UserName = user.MaNhanVienNavigation?.HoTenNhanVien ?? "Không xác định";
                    CurrentUser.UserRole = user.MaNhanVienNavigation?.MaVaiTroNavigation?.TenVaiTro ?? "Không xác định";

                    // Gán property để binding giao diện nếu cần
                    CurrentUserName = CurrentUser.UserName;
                    CurrentUserRole = CurrentUser.UserRole;
                }
                else
                {
                    IsLogin = false;
                    MessageBox.Show("Tên đăng nhập hoặc mật khẩu không đúng!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                IsLogin = false;
                MessageBox.Show($"Lỗi khi đăng nhập: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                System.Diagnostics.Debug.WriteLine($"Login error: {ex}");
            }
        }

        #endregion

        #region ================== Mã hóa mật khẩu ==================

        /// <summary>
        /// Mã hóa mật khẩu bằng SHA256 để so sánh với DB.
        /// </summary>
        /// <param name="password">Mật khẩu plain text</param>
        /// <returns>Chuỗi hash SHA256 dạng hex</returns>   
        private string HashPassword(string password)
        {
            // Validate input - trả về empty string nếu password null hoặc empty
            if (string.IsNullOrEmpty(password))
            {
                return string.Empty;
            }

            try
            {
                using (var sha256 = System.Security.Cryptography.SHA256.Create())
                {
                    byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));

                    // Chuyển byte array thành chuỗi hex
                    StringBuilder builder = new StringBuilder();
                    for (int i = 0; i < hashBytes.Length; i++)
                    {
                        builder.Append(hashBytes[i].ToString("x2"));
                    }
                    return builder.ToString();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"HashPassword error: {ex}");
                return string.Empty;
            }
        }

        #endregion
    }
}
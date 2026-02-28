using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using QuanLiBanLinhKien.Models;
using Microsoft.EntityFrameworkCore;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel quản lý tài khoản người dùng cho hệ thống.
    /// Bao gồm các chức năng: thêm, sửa, xóa, lọc, tìm kiếm tài khoản.
    /// </summary>
    public class TaiKhoanViewModel : BaseViewModel
    {
        #region Fields & Properties

        // Danh sách tất cả tài khoản (không bị xóa)
        private ObservableCollection<TaiKhoan> _accounts;
        public ObservableCollection<TaiKhoan> Accounts
        {
            get => _accounts;
            set => SetProperty(ref _accounts, value);
        }

        // Tài khoản được chọn trên giao diện
        private TaiKhoan _selectedAccount;
        public TaiKhoan SelectedAccount
        {
            get => _selectedAccount;
            set => SetProperty(ref _selectedAccount, value);
        }

        // Danh sách nhân viên chưa có tài khoản (dùng khi thêm mới)
        private ObservableCollection<NhanVien> _nhanViens;
        public ObservableCollection<NhanVien> NhanViens
        {
            get => _nhanViens;
            set => SetProperty(ref _nhanViens, value);
        }

        // Danh sách vai trò (quyền)
        private ObservableCollection<VaiTro> _roles;
        public ObservableCollection<VaiTro> Roles
        {
            get => _roles;
            set => SetProperty(ref _roles, value);
        }

        // Model tài khoản mới (dùng khi thêm)
        private TaiKhoan _newAccount = new TaiKhoan();
        public TaiKhoan NewAccount
        {
            get => _newAccount;
            set => SetProperty(ref _newAccount, value);
        }

        // Email của nhân viên được chọn khi thêm tài khoản
        private string? _newAccountEmail;
        public string? NewAccountEmail
        {
            get => _newAccountEmail;
            set => SetProperty(ref _newAccountEmail, value);
        }

        // Nhân viên được chọn khi thêm tài khoản
        private NhanVien _selectedNhanVien;
        public NhanVien SelectedNhanVien
        {
            get => _selectedNhanVien;
            set
            {
                // Khi chọn nhân viên, tự động cập nhật mã nhân viên và email cho tài khoản mới
                if (SetProperty(ref _selectedNhanVien, value) && value != null)
                {
                    NewAccount.MaNhanVien = value.MaNhanVien;
                    NewAccountEmail = value.Email;
                }
            }
        }

        // Hiển thị/ẩn popup thêm tài khoản
        private Visibility _addPopupVisibility = Visibility.Collapsed;
        public Visibility AddPopupVisibility
        {
            get => _addPopupVisibility;
            set => SetProperty(ref _addPopupVisibility, value);
        }

        // Mật khẩu mới khi sửa tài khoản
        private string? _editNewPassword;
        public string? EditNewPassword
        {
            get => _editNewPassword;
            set => SetProperty(ref _editNewPassword, value);
        }

        // Xác nhận mật khẩu mới khi sửa tài khoản
        private string? _editConfirmPassword;
        public string? EditConfirmPassword
        {
            get => _editConfirmPassword;
            set => SetProperty(ref _editConfirmPassword, value);
        }

        // Hiển thị/ẩn popup sửa tài khoản
        private Visibility _editPopupVisibility = Visibility.Collapsed;
        public Visibility EditPopupVisibility
        {
            get => _editPopupVisibility;
            set => SetProperty(ref _editPopupVisibility, value);
        }

        // Model tài khoản đang sửa
        public TaiKhoan EditAccountModel { get; set; } = new TaiKhoan();

        // Nhân viên được chọn khi sửa tài khoản
        private NhanVien _editSelectedNhanVien;
        public NhanVien EditSelectedNhanVien
        {
            get => _editSelectedNhanVien;
            set => SetProperty(ref _editSelectedNhanVien, value);
        }

        // Vai trò được chọn để lọc tài khoản (filter)
        private VaiTro? _selectedRole;
        public VaiTro? SelectedRole
        {
            get => _selectedRole;
            set
            {
                if (SetProperty(ref _selectedRole, value))
                {
                    FilterAccounts();
                }
            }
        }

        // Từ khóa tìm kiếm tài khoản
        private string? _searchAccountText;
        public string? SearchAccountText
        {
            get => _searchAccountText;
            set
            {
                if (SetProperty(ref _searchAccountText, value))
                {
                    FilterAccounts();
                }
            }
        }

        // Danh sách tài khoản sau khi lọc/tìm kiếm
        private ObservableCollection<TaiKhoan> _filteredAccounts;
        public ObservableCollection<TaiKhoan> FilteredAccounts
        {
            get => _filteredAccounts;
            set => SetProperty(ref _filteredAccounts, value);
        }

        // Thêm thuộc tính mới cho danh sách vai trò thực tế (không có "Tất cả")
        private ObservableCollection<VaiTro> _actualRoles;
        public ObservableCollection<VaiTro> ActualRoles
        {
            get => _actualRoles;
            set => SetProperty(ref _actualRoles, value);
        }

        #endregion

        #region Commands

        // Lệnh thêm tài khoản mới
        public ICommand AddAccountCommand { get; }
        // Lệnh hiển thị popup thêm tài khoản
        public ICommand ShowAddPopupCommand { get; }
        // Lệnh đóng popup thêm tài khoản
        public ICommand CloseAddPopupCommand { get; }
        // Lệnh hiển thị popup sửa tài khoản
        public ICommand ShowEditPopupCommand { get; }
        // Lệnh đóng popup sửa tài khoản
        public ICommand CloseEditPopupCommand { get; }
        // Lệnh lưu chỉnh sửa tài khoản
        public ICommand EditAccountCommand { get; }
        // Lệnh xóa tài khoản
        public ICommand DeleteAccountCommand { get; }

        #endregion

        #region Constructor

        /// <summary>
        /// Khởi tạo ViewModel, load dữ liệu và khởi tạo các command.
        /// </summary>
        public TaiKhoanViewModel()
        {
            // Load dữ liệu ban đầu
            LoadAccounts();
            LoadNhanViensForAdd();
            LoadRoles();

            // Khởi tạo các command với logic tương ứng
            AddAccountCommand = new RelayCommand<object>(AddAccount);

            ShowAddPopupCommand = new RelayCommand<object>((_) =>
            {
                LoadNhanViensForAdd(); // Luôn cập nhật danh sách nhân viên chưa có tài khoản
                AddPopupVisibility = Visibility.Visible;
            });

            CloseAddPopupCommand = new RelayCommand<object>((_) =>
            {
                AddPopupVisibility = Visibility.Collapsed;
                // Reset dữ liệu nhập khi đóng popup
                NewAccount = new TaiKhoan();
                SelectedNhanVien = null;
                NewAccountEmail = null;
            });

            ShowEditPopupCommand = new RelayCommand<object>((_) =>
            {
                if (SelectedAccount != null)
                {
                    LoadNhanViens(); // Đảm bảo danh sách nhân viên đầy đủ
                    // Tạo bản sao tài khoản để sửa, tránh sửa trực tiếp
                    EditAccountModel = new TaiKhoan
                    {
                        TenDangNhap = SelectedAccount.TenDangNhap,
                        MaNhanVien = SelectedAccount.MaNhanVien,
                        MaVaiTro = SelectedAccount.MaVaiTro,
                        MatKhau = SelectedAccount.MatKhau
                    };
                    EditSelectedNhanVien = NhanViens.FirstOrDefault(nv => nv.MaNhanVien == SelectedAccount.MaNhanVien);
                    OnPropertyChanged(nameof(EditAccountModel));
                    OnPropertyChanged(nameof(EditSelectedNhanVien));
                    EditPopupVisibility = Visibility.Visible;
                }
                else
                {
                    MessageBox.Show("Vui lòng chọn tài khoản cần sửa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            });

            CloseEditPopupCommand = new RelayCommand<object>((_) =>
            {
                EditPopupVisibility = Visibility.Collapsed;
                EditAccountModel = new TaiKhoan();
                EditSelectedNhanVien = null;
                OnPropertyChanged(nameof(EditAccountModel));
                OnPropertyChanged(nameof(EditSelectedNhanVien));
            });

            EditAccountCommand = new RelayCommand<object>(EditAccount);

            DeleteAccountCommand = new RelayCommand<object>((_) => DeleteAccount());
        }

        #endregion

        #region Data Loading Methods

        /// <summary>
        /// Load tất cả tài khoản chưa bị xóa từ database.
        /// </summary>
        private void LoadAccounts()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var list = db.TaiKhoans
                    .Include(tk => tk.MaNhanVienNavigation)
                    .Include(tk => tk.MaVaiTroNavigation)
                    .Where(tk => tk.IsDeleted == null || tk.IsDeleted == false)
                    .ToList();
                Accounts = new ObservableCollection<TaiKhoan>(list);
                FilterAccounts();
            }
        }

        /// <summary>
        /// Load danh sách nhân viên chưa có tài khoản (dùng khi thêm mới).
        /// </summary>
        private void LoadNhanViensForAdd()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var nhanViens = db.NhanViens
                    .Where(nv => nv.IsDeleted == null || nv.IsDeleted == false)
                    .Where(nv => !db.TaiKhoans.Any(tk => tk.MaNhanVien == nv.MaNhanVien && (tk.IsDeleted == null || tk.IsDeleted == false)))
                    .ToList();
                NhanViens = new ObservableCollection<NhanVien>(nhanViens);
            }
        }

        /// <summary>
        /// Load tất cả nhân viên chưa bị xóa (dùng khi sửa tài khoản).
        /// </summary>
        private void LoadNhanViens()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var nhanViens = db.NhanViens
                    .Where(nv => nv.IsDeleted == null || nv.IsDeleted == false)
                    .ToList();
                NhanViens = new ObservableCollection<NhanVien>(nhanViens);
            }
        }

        /// <summary>
        /// Load danh sách vai trò (quyền), thêm mục "Tất cả" để lọc.
        /// </summary>
        private void LoadRoles()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var roles = db.VaiTros
                    .Where(vt => vt.IsDeleted == null || vt.IsDeleted == false)
                    .ToList();
                
                // Danh sách vai trò thực tế cho popup thêm/sửa tài khoản
                ActualRoles = new ObservableCollection<VaiTro>(roles);
                
                // Danh sách cho filter (có thêm "Tất cả")
                var filterRoles = new List<VaiTro>(roles);
                filterRoles.Insert(0, new VaiTro { MaVaiTro = -1, TenVaiTro = "Tất cả" });
                Roles = new ObservableCollection<VaiTro>(filterRoles);
            }
        }

        #endregion

        #region Filtering & Searching

        /// <summary>
        /// Lọc danh sách tài khoản theo vai trò và từ khóa tìm kiếm.
        /// </summary>
        private void FilterAccounts()
        {
            IEnumerable<TaiKhoan> filtered = Accounts;

            // Lọc theo vai trò nếu được chọn (không phải "Tất cả")
            if (SelectedRole != null && SelectedRole.MaVaiTro != -1)
            {
                filtered = filtered.Where(tk => tk.MaVaiTro != null && tk.MaVaiTro.Value == SelectedRole.MaVaiTro);
            }

            // Lọc theo từ khóa tìm kiếm (tên đăng nhập, họ tên, email)
            if (!string.IsNullOrWhiteSpace(SearchAccountText))
            {
                string search = SearchAccountText.Trim().ToLower();
                filtered = filtered.Where(tk =>
                    (!string.IsNullOrEmpty(tk.TenDangNhap) && tk.TenDangNhap.ToLower().Contains(search)) ||
                    (tk.MaNhanVienNavigation != null && !string.IsNullOrEmpty(tk.MaNhanVienNavigation.HoTenNhanVien) && tk.MaNhanVienNavigation.HoTenNhanVien.ToLower().Contains(search)) ||
                    (tk.MaNhanVienNavigation != null && !string.IsNullOrEmpty(tk.MaNhanVienNavigation.Email) && tk.MaNhanVienNavigation.Email.ToLower().Contains(search))
                );
            }

            FilteredAccounts = new ObservableCollection<TaiKhoan>(filtered);
        }

        #endregion

        #region Account Management Methods

        /// <summary>
        /// Thêm tài khoản mới vào hệ thống.
        /// </summary>
        /// <param name="parameter">Panel chứa các PasswordBox nhập mật khẩu</param>
        public void AddAccount(object parameter)
        {
            var panel = parameter as StackPanel;
            if (panel == null) return;

            // Lấy PasswordBox nhập mật khẩu và xác nhận mật khẩu
            var pwBox = FindPasswordBox(panel, "pwMatKhauAdd");
            var pwConfirmBox = FindPasswordBox(panel, "pwXacNhanMatKhauAdd");

            string password = pwBox?.Password;
            string confirmPassword = pwConfirmBox?.Password;

            // Kiểm tra dữ liệu nhập
            if (SelectedNhanVien == null)
            {
                MessageBox.Show("Vui lòng chọn nhân viên.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(NewAccount.TenDangNhap))
            {
                MessageBox.Show("Vui lòng nhập tên đăng nhập.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(confirmPassword))
            {
                MessageBox.Show("Vui lòng xác nhận mật khẩu.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (NewAccount.MaVaiTro == null)
            {
                MessageBox.Show("Vui lòng chọn quyền cho tài khoản.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (password != confirmPassword)
            {
                MessageBox.Show("Mật khẩu và xác nhận mật khẩu không khớp.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Mã hóa mật khẩu trước khi lưu
            NewAccount.MatKhau = HashPassword(password);

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    // Kiểm tra trùng tên đăng nhập
                    bool isDuplicate = db.TaiKhoans.Any(tk =>
                        tk.TenDangNhap == NewAccount.TenDangNhap
                        && (tk.IsDeleted == null || tk.IsDeleted == false));
                    if (isDuplicate)
                    {
                        MessageBox.Show("Tên đăng nhập đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // Tạo mới tài khoản
                    var taiKhoan = new TaiKhoan
                    {
                        TenDangNhap = NewAccount.TenDangNhap,
                        MatKhau = NewAccount.MatKhau,
                        MaNhanVien = SelectedNhanVien.MaNhanVien,
                        MaVaiTro = NewAccount.MaVaiTro,
                        IsDeleted = false
                    };
                    db.TaiKhoans.Add(taiKhoan);
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Lỗi khi lưu tài khoản", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            // Cập nhật lại danh sách, reset form
            LoadAccounts();
            LoadNhanViensForAdd();
            NewAccount = new TaiKhoan();
            SelectedNhanVien = null;
            AddPopupVisibility = Visibility.Collapsed;
            MessageBox.Show("Thêm tài khoản thành công.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// Sửa thông tin tài khoản.
        /// </summary>
        /// <param name="parameter">Panel chứa các PasswordBox nhập mật khẩu mới</param>
        private void EditAccount(object parameter)
        {
            var panel = parameter as StackPanel;
            string password = null, confirmPassword = null;

            if (panel != null)
            {
                var pwBox = FindPasswordBox(panel, "pwMatKhauEdit");
                var pwConfirmBox = FindPasswordBox(panel, "pwXacNhanMatKhauEdit");
                password = pwBox?.Password;
                confirmPassword = pwConfirmBox?.Password;
            }

            if (EditAccountModel == null || EditSelectedNhanVien == null)
            {
                MessageBox.Show("Vui lòng chọn tài khoản.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Nếu nhập mật khẩu mới, kiểm tra xác nhận
            if (!string.IsNullOrEmpty(password) || !string.IsNullOrEmpty(confirmPassword))
            {
                if (password != confirmPassword)
                {
                    MessageBox.Show("Mật khẩu mới và xác nhận không khớp.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    // Tìm tài khoản theo tên đăng nhập cũ
                    var account = db.TaiKhoans
                        .FirstOrDefault(tk => tk.TenDangNhap == SelectedAccount.TenDangNhap && (tk.IsDeleted == null || tk.IsDeleted == false));
                    if (account != null)
                    {
                        // Nếu đổi tên đăng nhập, kiểm tra trùng
                        if (EditAccountModel.TenDangNhap != SelectedAccount.TenDangNhap)
                        {
                            var exist = db.TaiKhoans.Any(tk => tk.TenDangNhap == EditAccountModel.TenDangNhap && (tk.IsDeleted == null || tk.IsDeleted == false));
                            if (exist)
                            {
                                MessageBox.Show("Tên đăng nhập đã tồn tại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                                return;
                            }
                            account.TenDangNhap = EditAccountModel.TenDangNhap;
                        }
                        account.MaVaiTro = EditAccountModel.MaVaiTro;
                        if (!string.IsNullOrEmpty(password))
                        {
                            account.MatKhau = HashPassword(password);
                        }
                        db.SaveChanges();
                    }
                }
                LoadAccounts();
                EditPopupVisibility = Visibility.Collapsed;
                MessageBox.Show("Cập nhật tài khoản thành công.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Lỗi khi cập nhật tài khoản", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Xóa mềm tài khoản (đánh dấu IsDeleted = true).
        /// </summary>
        private void DeleteAccount()
        {
            if (SelectedAccount == null)
            {
                MessageBox.Show("Vui lòng chọn tài khoản cần xóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa tài khoản '{SelectedAccount.TenDangNhap}' không?",
                "Xác nhận xóa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var account = db.TaiKhoans.FirstOrDefault(tk => tk.TenDangNhap == SelectedAccount.TenDangNhap && (tk.IsDeleted == null || tk.IsDeleted == false));
                    if (account != null)
                    {
                        account.IsDeleted = true;
                        db.SaveChanges();
                    }
                }
                LoadAccounts();
                LoadNhanViensForAdd(); // Cập nhật lại danh sách nhân viên chưa có tài khoản
                MessageBox.Show("Đã xóa tài khoản thành công.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Lỗi khi xóa tài khoản", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Mã hóa mật khẩu bằng SHA256.
        /// </summary>
        private string HashPassword(string password)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (var b in hashBytes)
                    builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }

        /// <summary>
        /// Tìm PasswordBox theo tên trong cây điều khiển (dùng cho WPF).
        /// </summary>
        private PasswordBox FindPasswordBox(DependencyObject parent, string name)
        {
            // Tìm trực tiếp theo tên
            var element = LogicalTreeHelper.FindLogicalNode(parent, name) as PasswordBox;
            if (element != null)
                return element;

            // Đệ quy tìm trong các con
            foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
            {
                if (child is PasswordBox pwBox && ((FrameworkElement)child).Name == name)
                    return pwBox;

                var result = FindPasswordBox(child, name);
                if (result != null)
                    return result;
            }
            return null;
        }

        /// <summary>
        /// Kiểm tra đăng nhập: so sánh username và mật khẩu đã mã hóa.
        /// </summary>
        public bool KiemTraDangNhap(string username, string password)
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var taiKhoan = db.TaiKhoans.FirstOrDefault(tk =>
                    tk.TenDangNhap == username &&
                    (tk.IsDeleted == null || tk.IsDeleted == false));

                if (taiKhoan == null)
                    return false;

                string hashedPassword = HashPassword(password);
                return taiKhoan.MatKhau == hashedPassword;
            }
        }

        #endregion
    }
}
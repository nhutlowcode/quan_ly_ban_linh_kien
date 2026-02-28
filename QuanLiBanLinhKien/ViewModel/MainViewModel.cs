using LiveCharts;
using LiveCharts.Wpf;
using QuanLiBanLinhKien.Models;
using QuanLiBanLinhKien.UserControlUC;
using QuanLiBanLinhKien.CustomModels;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel chính cho MainWindow.
    /// Quản lý thông tin đăng nhập, quyền truy cập, binding các ViewModel con cho từng tab, và điều khiển luồng đăng nhập/khởi tạo giao diện.
    /// </summary>
    public class MainViewModel : BaseViewModel
    {
        #region ================== Thuộc tính thông tin người dùng & quyền truy cập ==================

        // Tên người dùng hiện tại (dùng cho binding giao diện, hiển thị trên header, v.v.)
        private string _currentUserName = string.Empty;
        public string CurrentUserName
        {
            get => _currentUserName;
            set { _currentUserName = value; OnPropertyChanged(); }
        }

        // Vai trò người dùng hiện tại (Quản lý/Nhân viên), dùng để xác định quyền truy cập các tab
        private string _currentUserRole = string.Empty;
        public string CurrentUserRole
        {
            get => _currentUserRole;
            set
            {
                if (_currentUserRole != value)
                {
                    _currentUserRole = value?.Trim();
                    OnPropertyChanged();
                    // Khi vai trò thay đổi, cập nhật lại quyền hiển thị các tab
                    UpdateUserPermissions();
                }
            }
        }

        /// <summary>
        /// Cập nhật tất cả các quyền người dùng khi vai trò thay đổi
        /// </summary>
        private void UpdateUserPermissions()
        {
            OnPropertyChanged(nameof(IsManager));
            OnPropertyChanged(nameof(IsNhanVien));
            OnPropertyChanged(nameof(ShowTongQuanTab));
            OnPropertyChanged(nameof(ShowTongQuanNhanVienTab));
            OnPropertyChanged(nameof(ShowBanHangTab));
            OnPropertyChanged(nameof(ShowHoaDonTab));
            OnPropertyChanged(nameof(ShowSanPhamTab));
            OnPropertyChanged(nameof(ShowDichVuTab));
            OnPropertyChanged(nameof(ShowNhapKhoTab));
            OnPropertyChanged(nameof(ShowKhoTab));
            OnPropertyChanged(nameof(ShowNhanVienTab));
            OnPropertyChanged(nameof(ShowKhachHangTab));
            OnPropertyChanged(nameof(ShowKhuyenMaiTab));
            OnPropertyChanged(nameof(ShowTaiKhoanTab));
            OnPropertyChanged(nameof(ShowDanhMucHeThongTab));
            OnPropertyChanged(nameof(ShowDichVuNhanVienTab));
            OnPropertyChanged(nameof(ShowKhuyenMaiNhanVienTab));
        }

        /// <summary>
        /// Xác định người dùng hiện tại có phải là quản lý không.
        /// </summary>
        public bool IsManager => string.Equals(CurrentUserRole, "Quản lý", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Xác định người dùng hiện tại có phải là nhân viên không.
        /// </summary>
        public bool IsNhanVien => string.Equals(CurrentUserRole, "Nhân viên", StringComparison.OrdinalIgnoreCase);

        // Các thuộc tính xác định quyền hiển thị từng tab trên giao diện
        public bool ShowTongQuanTab => IsManager;
        public bool ShowTongQuanNhanVienTab => IsNhanVien;
        public bool ShowBanHangTab => IsManager || IsNhanVien;
        public bool ShowHoaDonTab => IsManager; // Chỉ quản lý xem được hóa đơn
        public bool ShowSanPhamTab => IsManager || IsNhanVien; // Cả hai đều xem được
        public bool ShowDichVuTab => IsManager; // Chỉ quản lý quản lý dịch vụ
        public bool ShowNhapKhoTab => IsManager; // Chỉ quản lý nhập kho
        public bool ShowKhoTab => IsManager; // Chỉ quản lý xem kho
        public bool ShowNhanVienTab => IsManager; // Chỉ quản lý quản lý nhân viên
        public bool ShowKhachHangTab => IsManager || IsNhanVien; // Cả hai đều xem được khách hàng
        public bool ShowKhuyenMaiTab => IsManager; // Chỉ quản lý quản lý khuyến mãi
        public bool ShowTaiKhoanTab => IsManager; // Chỉ quản lý quản lý tài khoản
        public bool ShowDanhMucHeThongTab => IsManager; // Chỉ quản lý cấu hình hệ thống
        public bool ShowDichVuNhanVienTab => IsNhanVien; // Tab dịch vụ cho nhân viên
        public bool ShowKhuyenMaiNhanVienTab => IsNhanVien; // Tab khuyến mãi cho nhân viên

        #endregion

        #region ================== ViewModel cho từng tab ==================

        // ViewModel cho tab bán hàng
        private BanHangViewModel _banHangViewModel;
        public BanHangViewModel BanHangViewModel
        {
            get => _banHangViewModel;
            set { _banHangViewModel = value; OnPropertyChanged(); }
        }

        // ViewModel cho tab tổng quan quản lý
        private TongquanViewModel _tongquanViewModel;
        public TongquanViewModel TongquanViewModel
        {
            get => _tongquanViewModel;
            set { _tongquanViewModel = value; OnPropertyChanged(); }
        }

        // ViewModel cho tab tổng quan nhân viên
        private TongQuanNhanVienViewModel _tongQuanNhanVM;
        public TongQuanNhanVienViewModel TongQuanNhanVM
        {
            get => _tongQuanNhanVM;
            set { _tongQuanNhanVM = value; OnPropertyChanged(); }
        }

        // ✅ THÊM MỚI: ViewModel cho tab khuyến mãi nhân viên
        private KhuyenMaiNhanVienViewModel _khuyenMaiNhanVienVM;
        public KhuyenMaiNhanVienViewModel KhuyenMaiNhanVienVM
        {
            get => _khuyenMaiNhanVienVM;
            set { _khuyenMaiNhanVienVM = value; OnPropertyChanged(); }
        }

        #endregion

        #region ================== Thuộc tính điều khiển giao diện ==================

        // Chỉ số tab đang được chọn (dùng để chuyển tab sau đăng nhập)
        private int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set { _selectedTabIndex = value; OnPropertyChanged(); }
        }

        // Cờ báo đã load xong MainWindow (dùng để tránh load lại nhiều lần)
        public bool IsLoaded = false;

        #endregion

        #region ================== Command ==================

        /// <summary>
        /// Command thực hiện khi MainWindow được load.
        /// Hiển thị màn hình đăng nhập, xác thực, và khởi tạo các ViewModel con theo vai trò.
        /// </summary>
        public ICommand LoadedWindowCommand { get; set; }

        #endregion

        #region ================== Khởi tạo ViewModel ==================

        /// <summary>
        /// Khởi tạo MainViewModel, thiết lập command và logic đăng nhập/khởi tạo giao diện.
        /// </summary>
        public MainViewModel()
        {
            LoadedWindowCommand = new RelayCommand<Window>(
                execute: (p) =>
                {
                    IsLoaded = true;
                    if (p == null) return;

                    // Ẩn MainWindow, hiển thị LoginWindow
                    p.Hide();
                    LoginWindow loginWindow = new LoginWindow();
                    loginWindow.ShowDialog();

                    // Kiểm tra kết quả đăng nhập
                    if (loginWindow.DataContext is not LoginViewModel loginVM)
                        return;

                    if (loginVM.IsLogin)
                    {
                        // Kiểm tra null safety trước khi gán
                        if (string.IsNullOrEmpty(CurrentUser.UserName) || string.IsNullOrEmpty(CurrentUser.UserRole))
                        {
                            MessageBox.Show("Thông tin đăng nhập không hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            p.Close();
                            return;
                        }

                        // Lấy thông tin người dùng từ CurrentUser static
                        CurrentUserName = CurrentUser.UserName;
                        CurrentUserRole = CurrentUser.UserRole;

                        // Khởi tạo ViewModel cho tab bán hàng (luôn có)
                        BanHangViewModel = new BanHangViewModel();

                        // Phân quyền hiển thị tab và khởi tạo ViewModel tổng quan phù hợp
                        if (IsNhanVien)
                        {
                            InitializeEmployeeView();
                        }
                        else if (IsManager)
                        {
                            InitializeManagerView();
                        }
                        else
                        {
                            MessageBox.Show("Vai trò người dùng không xác định!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            p.Close();
                            return;
                        }

                        // Hiển thị lại MainWindow
                        p.Show();
                    }
                    else
                    {
                        // Đóng MainWindow nếu đăng nhập thất bại hoặc bị hủy
                        p.Close();
                    }
                },
                canExecute: (p) => true
            );
        }

        /// <summary>
        /// Khởi tạo giao diện cho nhân viên
        /// </summary>
        private void InitializeEmployeeView()
        {
            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var nhanVien = db.NhanViens
                        .FirstOrDefault(nv => nv.MaNhanVien == CurrentUser.UserId && nv.IsDeleted != true);

                    if (nhanVien != null)
                    {
                        // Khởi tạo ViewModel tổng quan cho nhân viên
                        TongQuanNhanVM = new TongQuanNhanVienViewModel(
                            CurrentUserName,
                            CurrentUserRole,
                            nhanVien.MaNhanVien
                        );
                        
                        // ✅ THÊM MỚI: Khởi tạo ViewModel khuyến mãi nhân viên
                        KhuyenMaiNhanVienVM = new KhuyenMaiNhanVienViewModel();
                        
                        // Đặt tab tổng quan nhân viên là tab đang chọn (tab thứ 2)
                        SelectedTabIndex = 1;
                    }
                    else
                    {
                        MessageBox.Show("Không tìm thấy thông tin nhân viên!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                        SelectedTabIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi khởi tạo giao diện nhân viên: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                SelectedTabIndex = 0; // Fallback về tab bán hàng
            }
        }

        /// <summary>
        /// Khởi tạo giao diện cho quản lý
        /// </summary>
        private void InitializeManagerView()
        {
            try
            {
                // Khởi tạo ViewModel tổng quan cho quản lý
                TongquanViewModel = new TongquanViewModel(CurrentUserName, CurrentUserRole);
                // Đặt tab tổng quan quản lý là tab đang chọn (tab thứ 1)
                SelectedTabIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi khởi tạo giao diện quản lý: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                SelectedTabIndex = 0; // Fallback về tab đầu tiên
            }
        }

        #endregion
    }
}
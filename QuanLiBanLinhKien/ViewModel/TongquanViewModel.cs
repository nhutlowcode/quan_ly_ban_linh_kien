using LiveCharts;
using LiveCharts.Wpf;
using QuanLiBanLinhKien.Models;
using QuanLiBanLinhKien.CustomModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using System.Windows;
using CommunityToolkit.Mvvm.Messaging;
using QuanLiBanLinhKien.ViewModel.Messages;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.Win32;
using ClosedXML.Excel;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel tổng quan hệ thống: thống kê, biểu đồ, sản phẩm bán chạy, dịch vụ nổi bật, thông báo hệ thống.
    /// Quản lý toàn bộ dữ liệu hiển thị trên dashboard chính của ứng dụng.
    /// </summary>
    public class TongquanViewModel : BaseViewModel, IRecipient<InvoiceChangedMessage>
    {
        #region ====== Properties: Thông tin người dùng & thời gian ======

        // ID người dùng hiện tại
        private int _userId;
        public int UserId
        {
            get => _userId;
            set { _userId = value; OnPropertyChanged(); }
        }

        // Tên người dùng hiện tại
        private string _currentUserName;
        public string CurrentUserName
        {
            get => _currentUserName;
            set { _currentUserName = value; OnPropertyChanged(); }
        }

        // Vai trò người dùng hiện tại
        private string _currentUserRole;
        public string CurrentUserRole
        {
            get => _currentUserRole;
            set { _currentUserRole = value; OnPropertyChanged(); }
        }

        // Thời gian hiện tại (hiển thị trên dashboard)
        private string _currentDateTime;
        public string CurrentDateTime
        {
            get => _currentDateTime;
            set { _currentDateTime = value; OnPropertyChanged(); }
        }

        #endregion

        #region ====== Properties: Thống kê tổng quan ======

        // Số lần nhập kho trong kỳ
        private int _soLanNhapKho;
        public int SoLanNhapKho
        {
            get => _soLanNhapKho;
            set { _soLanNhapKho = value; OnPropertyChanged(); }
        }

        // Phần trăm thay đổi số lần nhập kho so với kỳ trước
        private double _nhapKhoChangePercent;
        public double NhapKhoChangePercent
        {
            get => _nhapKhoChangePercent;
            set { _nhapKhoChangePercent = value; OnPropertyChanged(); }
        }

        // Doanh thu trong kỳ
        private decimal _doanhThuThang;
        public decimal DoanhThuThang
        {
            get => _doanhThuThang;
            set { _doanhThuThang = value; OnPropertyChanged(); }
        }

        // Phần trăm thay đổi doanh thu so với kỳ trước
        private double _doanhThuChangePercent;
        public double DoanhThuChangePercent
        {
            get => _doanhThuChangePercent;
            set { _doanhThuChangePercent = value; OnPropertyChanged(); }
        }

        // Tổng số lượng tồn kho hiện tại
        private int _tongSoLuongTonKho;
        public int TongSoLuongTonKho
        {
            get => _tongSoLuongTonKho;
            set { _tongSoLuongTonKho = value; OnPropertyChanged(); }
        }

        // Phần trăm thay đổi tồn kho (hiện tại chỉ so với chính nó, có thể mở rộng)
        private double _tonKhoChangePercent;
        public double TonKhoChangePercent
        {
            get => _tonKhoChangePercent;
            set { _tonKhoChangePercent = value; OnPropertyChanged(); }
        }

        // Tổng số khách hàng
        private int _tongKhachHang;
        public int TongKhachHang
        {
            get => _tongKhachHang;
            set { _tongKhachHang = value; OnPropertyChanged(); }
        }

        // Phần trăm khách hàng mới trong kỳ
        private double _khachHangChangePercent;
        public double KhachHangChangePercent
        {
            get => _khachHangChangePercent;
            set { _khachHangChangePercent = value; OnPropertyChanged(); }
        }

        #endregion

        #region ====== Properties: Biểu đồ tổng quan ======

        // Dữ liệu biểu đồ (LiveCharts)
        private SeriesCollection _chartSeries;
        public SeriesCollection ChartSeries
        {
            get => _chartSeries;
            set => SetProperty(ref _chartSeries, value);
        }

        // Nhãn trục X cho biểu đồ (12 tháng)
        public string[] Labels { get; set; } = new[] { "Th1", "Th2", "Th3", "Th4", "Th5", "Th6", "Th7", "Th8", "Th9", "Th10", "Th11", "Th12" };

        // Năm được chọn để hiển thị biểu đồ
        private int _selectedYear;
        public int SelectedYear
        {
            get => _selectedYear;
            set
            {
                _selectedYear = value;
                OnPropertyChanged();
                LoadChartData(_selectedYear);
            }
        }

        // Danh sách các năm có thể chọn (6 năm gần nhất)
        public List<int> AvailableYears { get; set; }

        // Trạng thái loading cho biểu đồ
        private bool _isChartLoading;
        public bool IsChartLoading
        {
            get => _isChartLoading;
            set => SetProperty(ref _isChartLoading, value);
        }

        // ✅ CẢI TIẾN: Thêm properties cho tối ưu biểu đồ
        // Kiểm tra có dữ liệu biểu đồ không (để hiển thị thông báo nếu trống)
        public bool HasNoChartData
        {
            get
            {
                if (IsChartLoading) return false;
                if (ChartSeries == null || !ChartSeries.Any()) return true;
                foreach (var series in ChartSeries)
                {
                    if (series.Values.Cast<object>().Any(v =>
                    {
                        if (v is int intValue) return intValue > 0;
                        if (v is decimal decValue) return decValue > 0;
                        if (v is double dblValue) return dblValue > 0;
                        return false;
                    }))
                        return false;
                }
                return true;
            }
        }

        // ✅ THÊM MỚI: Tooltip formatter cho biểu đồ
        public Func<ChartPoint, string> PointLabel => chartPoint =>
            $"{chartPoint.SeriesView.Title}: {chartPoint.Y:N0}";

        #endregion

        #region ====== Properties: Danh sách hiển thị trên dashboard ======

        // Top 3 sản phẩm bán chạy nhất
        public ObservableCollection<TopProductViewModel> TopProducts { get; set; }

        // Top 3 dịch vụ nổi bật nhất
        public ObservableCollection<ServiceViewModel> FeaturedServices { get; set; }

        // Danh sách thông báo hệ thống
        public ObservableCollection<NotificationModel> SystemNotifications { get; set; }

        #endregion

        #region ====== Properties: Thống kê theo kỳ & hiển thị xu hướng ======

        // Loại thống kê đang chọn (Ngày, Tuần, Tháng, Năm, Tùy chọn)
        private string _selectedStatisticPeriod = "Tháng";
        public string SelectedStatisticPeriod
        {
            get => _selectedStatisticPeriod;
            set
            {
                _selectedStatisticPeriod = value;
                OnPropertyChanged();

                // Cập nhật hiển thị controls cho tùy chọn ngày
                OnPropertyChanged(nameof(IsCustomPeriodSelected));

                // Cập nhật PeriodDisplayName và load statistics
                UpdatePeriodDisplayName();
                LoadStatistics();
            }
        }

        // ✅ THÊM MỚI: Properties cho khoảng thời gian tùy chọn
        private DateTime _customStartDate = DateTime.Today.AddDays(-30);
        public DateTime CustomStartDate
        {
            get => _customStartDate;
            set
            {
                if (SetProperty(ref _customStartDate, value))
                {
                    UpdatePeriodDisplayName();
                    if (SelectedStatisticPeriod == "Tùy chọn")
                        LoadStatistics();
                }
            }
        }

        private DateTime _customEndDate = DateTime.Today;
        public DateTime CustomEndDate
        {
            get => _customEndDate;
            set
            {
                if (SetProperty(ref _customEndDate, value))
                {
                    UpdatePeriodDisplayName();
                    if (SelectedStatisticPeriod == "Tùy chọn")
                        LoadStatistics();
                }
            }
        }

        // Kiểm tra có đang chọn "Tùy chọn" không (để hiển thị DatePicker)
        public bool IsCustomPeriodSelected => SelectedStatisticPeriod == "Tùy chọn";

        // Tên hiển thị cho kỳ thống kê (ví dụ: "Tháng này")
        private string _periodDisplayName = "Tháng này";
        public string PeriodDisplayName
        {
            get => _periodDisplayName;
            set { _periodDisplayName = value; OnPropertyChanged(); }
        }

        // ✅ THÊM MỚI: Phương thức cập nhật PeriodDisplayName
        private void UpdatePeriodDisplayName()
        {
            PeriodDisplayName = SelectedStatisticPeriod switch
            {
                "Ngày" => "Hôm nay",
                "Tuần" => "Tuần này",
                "Tháng" => "Tháng này",
                "Năm" => "Năm nay",
                "Tùy chọn" => $"Từ {CustomStartDate:dd/MM/yyyy} đến {CustomEndDate:dd/MM/yyyy}",
                _ => "Tháng này"
            };
        }

        // Các thuộc tính hiển thị icon và màu xu hướng cho dashboard
        public string NhapKhoTrendIcon => NhapKhoChangePercent > 0 ? "TrendingUp" :
                                         (NhapKhoChangePercent < 0 ? "TrendingDown" : "TrendingNeutral");
        public string NhapKhoTrendColor => NhapKhoChangePercent > 0 ? "#4CAF50" :
                                          (NhapKhoChangePercent < 0 ? "#F44336" : "#616161");
        public string DoanhThuTrendIcon => DoanhThuChangePercent > 0 ? "TrendingUp" :
                                          (DoanhThuChangePercent < 0 ? "TrendingDown" : "TrendingNeutral");
        public string DoanhThuTrendColor => DoanhThuChangePercent > 0 ? "#4CAF50" :
                                           (DoanhThuChangePercent < 0 ? "#F44336" : "#616161");
        public string TonKhoTrendIcon => TonKhoChangePercent > 0 ? "TrendingUp" :
                                        (TonKhoChangePercent < 0 ? "TrendingDown" : "TrendingNeutral");
        public string TonKhoTrendColor => TonKhoChangePercent > 0 ? "#4CAF50" :
                                         (TonKhoChangePercent < 0 ? "#F44336" : "#616161");
        public string KhachHangTrendIcon => KhachHangChangePercent > 0 ? "TrendingUp" :
                                           (KhachHangChangePercent < 0 ? "TrendingDown" : "TrendingNeutral");
        public string KhachHangTrendColor => KhachHangChangePercent > 0 ? "#4CAF50" :
                                            (KhachHangChangePercent < 0 ? "#F44336" : "#616161");

        // Trạng thái loading khi xuất báo cáo
        private bool _isExporting;
        public bool IsExporting
        {
            get => _isExporting;
            set => SetProperty(ref _isExporting, value);
        }

        // ✅ THÊM MỚI: Trạng thái loading cho statistics
        private bool _isLoadingStatistics;
        public bool IsLoadingStatistics
        {
            get => _isLoadingStatistics;
            set => SetProperty(ref _isLoadingStatistics, value);
        }

        #endregion

        #region ====== Commands ======

        // Lệnh làm mới toàn bộ dashboard
        public ICommand RefreshCommand { get; set; }
        // Lệnh xuất báo cáo tổng quan ra Excel
        public ICommand ExportReportCommand { get; set; }
        // Lệnh chuyển đến trang danh sách sản phẩm
        public ICommand ViewAllProductsCommand { get; set; }
        // Lệnh chuyển đến trang danh sách dịch vụ
        public ICommand ViewAllServicesCommand { get; set; }
        // Lệnh chuyển đến trang thông báo hệ thống
        public ICommand ViewAllNotificationsCommand { get; set; }
        // Lệnh đăng xuất khỏi hệ thống
        public ICommand LogoutCommand { get; set; }

        // ✅ THÊM MỚI: Lệnh áp dụng khoảng thời gian tùy chọn
        public ICommand ApplyCustomPeriodCommand { get; set; }

        #endregion

        #region ====== Constructor ======

        /// <summary>
        /// Constructor mặc định, gọi constructor có tham số với giá trị mặc định.
        /// </summary>
        public TongquanViewModel() : this("", "", 0) { }

        /// <summary>
        /// Constructor khởi tạo với thông tin người dùng.
        /// Khởi tạo các collection, command, timer, danh sách năm và load dữ liệu tổng quan.
        /// </summary>
        public TongquanViewModel(string userName = "", string userRole = "", int userId = 0)
        {
            CurrentUserName = userName;
            CurrentUserRole = userRole;
            UserId = userId;

            // Khởi tạo các collection
            TopProducts = new ObservableCollection<TopProductViewModel>();
            FeaturedServices = new ObservableCollection<ServiceViewModel>();
            SystemNotifications = new ObservableCollection<NotificationModel>();
            ChartSeries = new SeriesCollection();

            // Khởi tạo các command
            RefreshCommand = new RelayCommand(() => LoadAll());
            ExportReportCommand = new RelayCommand(() => ExportReport());
            ViewAllProductsCommand = new RelayCommand(() => ViewAllProducts());
            ViewAllServicesCommand = new RelayCommand(() => ViewAllServices());
            ViewAllNotificationsCommand = new RelayCommand(() => ViewAllNotifications());
            LogoutCommand = new RelayCommand(Logout);

            // ✅ THÊM MỚI: Command cho áp dụng khoảng thời gian tùy chọn
            ApplyCustomPeriodCommand = new RelayCommand(ApplyCustomPeriod);

            // Thiết lập timer cập nhật thời gian thực
            SetupTimer();

            // Khởi tạo danh sách năm cho biểu đồ
            InitializeYears();

            // Load toàn bộ dữ liệu tổng quan
            LoadAll();

            // Đăng ký nhận thông báo khi hóa đơn thay đổi (Messenger pattern)
            WeakReferenceMessenger.Default.Register<InvoiceChangedMessage>(this);
        }

        #endregion

        #region ====== Timer & Time Display ======

        /// <summary>
        /// Thiết lập timer cập nhật thời gian hiện tại mỗi giây.
        /// </summary>
        private void SetupTimer()
        {
            UpdateCurrentTime();
            DispatcherTimer timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            timer.Tick += (s, e) => UpdateCurrentTime();
            timer.Start();
        }

        /// <summary>
        /// Cập nhật thuộc tính CurrentDateTime với ngày giờ hiện tại (theo định dạng tiếng Việt).
        /// </summary>
        private void UpdateCurrentTime()
        {
            DateTime now = DateTime.Now;
            string dayOfWeek = GetVietnameseDayOfWeek(now.DayOfWeek);
            CurrentDateTime = $"{dayOfWeek}, {now:dd/MM/yyyy - HH:mm:ss}";
        }

        /// <summary>
        /// Lấy tên thứ trong tuần bằng tiếng Việt.
        /// </summary>
        private string GetVietnameseDayOfWeek(DayOfWeek dayOfWeek)
        {
            return dayOfWeek switch
            {
                DayOfWeek.Monday => "Thứ Hai",
                DayOfWeek.Tuesday => "Thứ Ba",
                DayOfWeek.Wednesday => "Thứ Tư",
                DayOfWeek.Thursday => "Thứ Năm",
                DayOfWeek.Friday => "Thứ Sáu",
                DayOfWeek.Saturday => "Thứ Bảy",
                _ => "Chủ Nhật"
            };
        }

        #endregion

        #region ====== Data Loading Methods ======

        /// <summary>
        /// Khởi tạo danh sách các năm cho biểu đồ (6 năm gần nhất, mặc định chọn năm hiện tại).
        /// </summary>
        private void InitializeYears()
        {
            int currentYear = DateTime.Now.Year;
            AvailableYears = Enumerable.Range(currentYear - 5, 6).Reverse().ToList();
            SelectedYear = currentYear;
        }

        /// <summary>
        /// Tải toàn bộ dữ liệu tổng quan: thống kê, biểu đồ, top sản phẩm, dịch vụ, thông báo.
        /// Đảm bảo các collection không null và reset các giá trị thống kê.
        /// </summary>
        private void LoadAll()
        {
            TopProducts ??= new ObservableCollection<TopProductViewModel>();
            FeaturedServices ??= new ObservableCollection<ServiceViewModel>();
            SystemNotifications ??= new ObservableCollection<NotificationModel>();
            ChartSeries ??= new SeriesCollection();

            // Reset các giá trị thống kê
            SoLanNhapKho = 0;
            NhapKhoChangePercent = 0;
            DoanhThuThang = 0;
            DoanhThuChangePercent = 0;
            TongSoLuongTonKho = 0;
            TonKhoChangePercent = 0;
            TongKhachHang = 0;
            KhachHangChangePercent = 0;

            // Tải dữ liệu
            LoadStatistics();
            LoadChartData(SelectedYear);
            LoadTopProducts();
            LoadFeaturedServices();
            LoadSystemNotifications();
        }

        /// <summary>
        /// ✅ CẬP NHẬT: Tải thống kê tổng quan theo khoảng thời gian được chọn (Ngày, Tuần, Tháng, Năm, Tùy chọn).
        /// Tính toán số lần nhập kho, doanh thu, tồn kho, khách hàng và phần trăm thay đổi so với kỳ trước.
        /// </summary>
      
        private async void LoadStatistics()
        {
            IsLoadingStatistics = true;

            try
            {
                await Task.Run(() =>
                {
                    using (var db = new QuanLiLinhKienContext())
                    {
                        DateTime startDate, endDate;
                        DateTime now = DateTime.Now;

                        // Xác định khoảng thời gian thống kê
                        switch (SelectedStatisticPeriod)
                        {
                            case "Ngày":
                                startDate = now.Date;
                                endDate = now.Date.AddDays(1).AddSeconds(-1);
                                break;
                            case "Tuần":
                                int diff = (7 + (now.DayOfWeek - DayOfWeek.Monday)) % 7;
                                startDate = now.AddDays(-diff).Date;
                                endDate = now.Date.AddDays(1).AddSeconds(-1);
                                break;
                            case "Năm":
                                startDate = new DateTime(now.Year, 1, 1);
                                endDate = new DateTime(now.Year, 12, 31, 23, 59, 59);
                                break;
                            case "Tùy chọn":
                                startDate = CustomStartDate.Date;
                                endDate = CustomEndDate.Date.AddDays(1).AddSeconds(-1);
                                break;
                            default: // Tháng
                                startDate = new DateTime(now.Year, now.Month, 1);
                                endDate = startDate.AddMonths(1).AddSeconds(-1);
                                break;
                        }

                        // Khoảng thời gian kỳ trước để so sánh
                        DateTime previousStartDate, previousEndDate;
                        switch (SelectedStatisticPeriod)
                        {
                            case "Ngày":
                                previousStartDate = startDate.AddDays(-1);
                                previousEndDate = endDate.AddDays(-1);
                                break;
                            case "Tuần":
                                previousStartDate = startDate.AddDays(-7);
                                previousEndDate = endDate.AddDays(-7);
                                break;
                            case "Năm":
                                previousStartDate = new DateTime(now.Year - 1, 1, 1);
                                previousEndDate = new DateTime(now.Year - 1, 12, 31, 23, 59, 59);
                                break;
                            case "Tùy chọn":
                                var duration = CustomEndDate - CustomStartDate;
                                previousStartDate = CustomStartDate.AddDays(-duration.TotalDays);
                                previousEndDate = CustomStartDate.AddSeconds(-1);
                                break;
                            default: // Tháng
                                previousStartDate = startDate.AddMonths(-1);
                                previousEndDate = previousStartDate.AddMonths(1).AddSeconds(-1);
                                break;
                        }

                        // Đếm số phiếu nhập kho
                        DateOnly startDateOnly = DateOnly.FromDateTime(startDate);
                        DateOnly endDateOnly = DateOnly.FromDateTime(endDate);
                        DateOnly previousStartDateOnly = DateOnly.FromDateTime(previousStartDate);
                        DateOnly previousEndDateOnly = DateOnly.FromDateTime(previousEndDate);

                        var nhapKhoCount = db.NhapKhos.Count(p => p.NgayNhap != null &&
                            p.NgayNhap >= startDateOnly && p.NgayNhap <= endDateOnly);
                        var previousNhapKhoCount = db.NhapKhos.Count(p => p.NgayNhap != null &&
                            p.NgayNhap >= previousStartDateOnly && p.NgayNhap <= previousEndDateOnly);

                        // Doanh thu
                        var doanhThu = db.HoaDons
                            .Where(h => h.NgayLapHoaDon >= startDate && h.NgayLapHoaDon <= endDate)
                            .Sum(h => h.TongTien) ?? 0;
                        var previousDoanhThu = db.HoaDons
                            .Where(h => h.NgayLapHoaDon >= previousStartDate && h.NgayLapHoaDon <= previousEndDate)
                            .Sum(h => h.TongTien) ?? 0;

                        // ✅ SỬA: Tính tồn kho theo cùng logic với chart
                        int tonKho, previousTonKho;

                        if (SelectedStatisticPeriod == "Tùy chọn" || SelectedStatisticPeriod == "Tháng")
                        {
                            // Tính tồn kho cuối kỳ = Tổng nhập - Tổng xuất đến cuối kỳ
                            var totalNhapCuoiKy = db.ChiTietNhapKhos
                                .Where(ct => ct.NhapKho != null &&
                                       ct.NhapKho.NgayNhap.HasValue &&
                                       ct.NhapKho.NgayNhap.Value <= DateOnly.FromDateTime(endDate))
                                .Sum(ct => ct.SoLuong);

                            var totalXuatCuoiKy = db.ChiTietHoaDons
                                .Where(ct => ct.MaHoaDonNavigation.NgayLapHoaDon <= endDate)
                                .Sum(ct => ct.SoLuong);

                            tonKho = Math.Max(0, totalNhapCuoiKy - totalXuatCuoiKy);

                            // Tồn kho cuối kỳ trước
                            var totalNhapCuoiKyTruoc = db.ChiTietNhapKhos
                                .Where(ct => ct.NhapKho != null &&
                                       ct.NhapKho.NgayNhap.HasValue &&
                                       ct.NhapKho.NgayNhap.Value <= DateOnly.FromDateTime(previousEndDate))
                                .Sum(ct => ct.SoLuong);

                            var totalXuatCuoiKyTruoc = db.ChiTietHoaDons
                                .Where(ct => ct.MaHoaDonNavigation.NgayLapHoaDon <= previousEndDate)
                                .Sum(ct => ct.SoLuong);

                            previousTonKho = Math.Max(0, totalNhapCuoiKyTruoc - totalXuatCuoiKyTruoc);
                        }
                        else
                        {
                            // Đối với "Ngày", "Tuần", "Năm" - dùng tồn kho hiện tại
                            tonKho = db.Khos.Sum(k => k.TonKho) ?? 0;
                            previousTonKho = tonKho; // Tạm thời giữ nguyên logic cũ
                        }

                        // Tổng khách hàng
                        var khachHang = db.KhachHangs.Count(k => !k.IsDeleted.HasValue || !k.IsDeleted.Value);
                        var khachHangMoi = db.HoaDons
                            .Where(h => h.NgayLapHoaDon >= startDate && h.NgayLapHoaDon <= endDate)
                            .Select(h => h.MaKhachHang)
                            .Distinct()
                            .Count();

                        // Cập nhật UI
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            SoLanNhapKho = nhapKhoCount;
                            NhapKhoChangePercent = previousNhapKhoCount > 0
                                ? Math.Round(((double)nhapKhoCount - previousNhapKhoCount) / previousNhapKhoCount * 100, 1)
                                : 0;

                            DoanhThuThang = doanhThu;
                            DoanhThuChangePercent = previousDoanhThu > 0
                                ? Math.Round((double)((doanhThu - previousDoanhThu) / previousDoanhThu) * 100, 1)
                                : 0;

                            TongSoLuongTonKho = tonKho;
                            TonKhoChangePercent = previousTonKho > 0
                                ? Math.Round(((double)tonKho - previousTonKho) / previousTonKho * 100, 1)
                                : 0;

                            TongKhachHang = khachHang;
                            KhachHangChangePercent = khachHangMoi > 0 ? Math.Round((double)khachHangMoi / khachHang * 100, 1) : 0;
                        });
                    }
                });
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Lỗi khi tải thống kê: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
            finally
            {
                IsLoadingStatistics = false;
            }
        }

        /// <summary>
        /// ✅ THÊM MỚI: Áp dụng khoảng thời gian tùy chọn
        /// </summary>
        private void ApplyCustomPeriod()
        {
            if (CustomStartDate > CustomEndDate)
            {
                MessageBox.Show("Ngày bắt đầu không thể lớn hơn ngày kết thúc!", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (CustomEndDate > DateTime.Today)
            {
                MessageBox.Show("Ngày kết thúc không thể lớn hơn ngày hôm nay!", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var duration = CustomEndDate - CustomStartDate;
            if (duration.TotalDays > 365)
            {
                MessageBox.Show("Khoảng thời gian không được vượt quá 365 ngày!", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SelectedStatisticPeriod = "Tùy chọn";
            UpdatePeriodDisplayName();
            LoadStatistics();
        }

        /// <summary>
        /// ✅ KHẮC PHỤC: Tải dữ liệu cho biểu đồ tổng quan với logic chính xác
        /// Chỉ hiển thị dữ liệu thực tế từ database, tránh hiển thị dữ liệu cho tháng chưa diễn ra
        /// </summary>
        private async void LoadChartData(int year)
        {
            IsChartLoading = true;
            OnPropertyChanged(nameof(HasNoChartData));

            try
            {
                await Task.Run(() =>
                {
                    var nhapHangData = new int[12];
                    var doanhThuData = new decimal[12];
                    var tonKhoData = new int[12];

                    using (var db = new QuanLiLinhKienContext())
                    {
                        var currentMonth = DateTime.Now.Month;
                        var currentYear = DateTime.Now.Year;

                        // ✅ KHẮC PHỤC: Thống kê số lần nhập hàng theo tháng - chỉ tính tháng đã qua và tháng hiện tại
                        var nhapKhos = db.NhapKhos
                            .Where(pn => pn.NgayNhap.HasValue && pn.NgayNhap.Value.Year == year)
                            .GroupBy(pn => pn.NgayNhap.Value.Month)
                            .Select(g => new { Month = g.Key, Count = g.Count() })
                            .ToList();

                        foreach (var item in nhapKhos)
                        {
                            if (item.Month >= 1 && item.Month <= 12)
                            {
                                // ✅ KHẮC PHỤC: Chỉ hiển thị dữ liệu đến tháng hiện tại nếu là năm hiện tại
                                if (year == currentYear && item.Month > currentMonth)
                                    continue;

                                nhapHangData[item.Month - 1] = item.Count;
                            }
                        }

                        // ✅ KHẮC PHỤC: Thống kê doanh thu theo tháng - chỉ tính tháng đã qua và tháng hiện tại
                        var doanhThuTheoThang = db.HoaDons
                            .Where(h => h.NgayLapHoaDon.Year == year && h.TongTien.HasValue)
                            .GroupBy(h => h.NgayLapHoaDon.Month)
                            .Select(g => new { Month = g.Key, Total = g.Sum(h => h.TongTien.Value) })
                            .ToList();

                        foreach (var item in doanhThuTheoThang)
                        {
                            if (item.Month >= 1 && item.Month <= 12)
                            {
                                // ✅ KHẮC PHỤC: Chỉ hiển thị dữ liệu đến tháng hiện tại nếu là năm hiện tại
                                if (year == currentYear && item.Month > currentMonth)
                                    continue;

                                doanhThuData[item.Month - 1] = item.Total;
                            }
                        }

                        // ✅ KHẮC PHỤC: Thống kê tồn kho - chỉ hiển thị đến tháng hiện tại
                        var maxMonth = year == currentYear ? currentMonth : 12;

                        // Tính tồn kho cuối mỗi tháng dựa trên dữ liệu thực tế
                        for (int month = 1; month <= maxMonth; month++)
                        {
                            var endOfMonth = new DateTime(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59);

                            // Tính tồn kho cuối tháng = Tổng nhập - Tổng xuất đến cuối tháng đó
                            var totalNhap = db.ChiTietNhapKhos
                                .Where(ct => ct.NhapKho != null &&
                                       ct.NhapKho.NgayNhap.HasValue &&
                                       ct.NhapKho.NgayNhap.Value <= DateOnly.FromDateTime(endOfMonth))
                                .Sum(ct => ct.SoLuong);

                            var totalXuat = db.ChiTietHoaDons
                                .Where(ct => ct.MaHoaDonNavigation.NgayLapHoaDon <= endOfMonth)
                                .Sum(ct => ct.SoLuong);

                            tonKhoData[month - 1] = Math.Max(0, totalNhap - totalXuat);
                        }
                    }

                    // ✅ CẢI TIẾN: Tạo biểu đồ với dữ liệu đã được làm sạch
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        ChartSeries = new SeriesCollection {
                            // Cột cho Nhập hàng - Y-axis bên trái
                            new ColumnSeries {
                                Title = "Nhập hàng",
                                Values = new ChartValues<int>(nhapHangData),
                                Fill = new System.Windows.Media.LinearGradientBrush {
                                    StartPoint = new System.Windows.Point(0, 0),
                                    EndPoint = new System.Windows.Point(0, 1),
                                    GradientStops = new System.Windows.Media.GradientStopCollection {
                                        new System.Windows.Media.GradientStop(System.Windows.Media.Color.FromRgb(25, 118, 210), 0),
                                        new System.Windows.Media.GradientStop(System.Windows.Media.Color.FromRgb(66, 165, 245), 1)
                                    }
                                },
                                MaxColumnWidth = 35,
                                ScalesYAt = 0,
                                LabelPoint = chartPoint => $"{chartPoint.Y} lần nhập",
                                DataLabelsTemplate = null
                            },
                            
                            // Cột cho Tồn kho - Y-axis bên trái  
                            new ColumnSeries {
                                Title = "Tồn kho",
                                Values = new ChartValues<int>(tonKhoData),
                                Fill = new System.Windows.Media.LinearGradientBrush {
                                    StartPoint = new System.Windows.Point(0, 0),
                                    EndPoint = new System.Windows.Point(0, 1),
                                    GradientStops = new System.Windows.Media.GradientStopCollection {
                                        new System.Windows.Media.GradientStop(System.Windows.Media.Color.FromRgb(255, 152, 0), 0),
                                        new System.Windows.Media.GradientStop(System.Windows.Media.Color.FromRgb(255, 183, 77), 1)
                                    }
                                },
                                MaxColumnWidth = 35,
                                ScalesYAt = 0,
                                LabelPoint = chartPoint => $"{chartPoint.Y:N0} sản phẩm",
                                DataLabelsTemplate = null
                            },

                            // Đường cho Doanh thu - Y-axis bên phải
                            new LineSeries {
                                Title = "Doanh thu (triệu VNĐ)",
                                Values = new ChartValues<decimal>(doanhThuData.Select(d => d / 1000000)),
                                Stroke = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80)),
                                StrokeThickness = 4,
                                PointGeometry = DefaultGeometries.Circle,
                                PointGeometrySize = 10,
                                PointForeground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80)),
                                Fill = new System.Windows.Media.LinearGradientBrush {
                                    StartPoint = new System.Windows.Point(0, 0),
                                    EndPoint = new System.Windows.Point(0, 1),
                                    GradientStops = new System.Windows.Media.GradientStopCollection {
                                        new System.Windows.Media.GradientStop(System.Windows.Media.Color.FromArgb(100, 76, 175, 80), 0),
                                        new System.Windows.Media.GradientStop(System.Windows.Media.Color.FromArgb(30, 76, 175, 80), 1)
                                    }
                                },
                                ScalesYAt = 1, // Sử dụng Y-axis phụ
                                LineSmoothness = 0.7, // Đường cong mượt
                                LabelPoint = chartPoint => {
                                    var originalValue = doanhThuData[(int)chartPoint.X];
                                    return $"{originalValue:N0} VNĐ\n({chartPoint.Y:F1} triệu)";
                                },
                                DataLabelsTemplate = null
                            }
                        };
                        OnPropertyChanged(nameof(HasNoChartData));
                    });
                });
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Lỗi khi tải biểu đồ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
            finally
            {
                IsChartLoading = false;
                OnPropertyChanged(nameof(HasNoChartData));
            }
        }

        /// <summary>
        /// Tải top 3 sản phẩm bán chạy nhất (dựa trên số lượng bán ra).
        /// </summary>
        private void LoadTopProducts()
        {
            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var topProducts = (from cthd in db.ChiTietHoaDons
                                       join sp in db.SanPhams on cthd.MaSanPham equals sp.MaSanPham
                                       group cthd by new { sp.MaSanPham, sp.TenSanPham } into g
                                       orderby g.Sum(c => c.SoLuong) descending
                                       select new TopProductViewModel
                                       {
                                           MaSanPham = g.Key.MaSanPham,
                                           TenSanPham = g.Key.TenSanPham,
                                           SoLuongBan = g.Sum(c => c.SoLuong)
                                       }).Take(3).ToList();

                    TopProducts.Clear();
                    foreach (var product in topProducts)
                        TopProducts.Add(product);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải sản phẩm bán chạy: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tải top 3 dịch vụ nổi bật (dựa trên số lần sử dụng).
        /// </summary>
        private void LoadFeaturedServices()
        {
            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var featuredServices = (from ctdv in db.ChiTietHoaDon_DichVus
                                            join dv in db.DichVus on ctdv.MaDichVu equals dv.MaDichVu
                                            group ctdv by new { dv.MaDichVu, dv.TenDichVu, dv.DonGia } into g
                                            orderby g.Count() descending
                                            select new ServiceViewModel
                                            {
                                                MaDichVu = g.Key.MaDichVu,
                                                TenDichVu = g.Key.TenDichVu,
                                                GiaDichVu = g.Key.DonGia ?? 0
                                            }).Take(3).ToList();

                    FeaturedServices.Clear();
                    foreach (var service in featuredServices)
                        FeaturedServices.Add(service);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dịch vụ nổi bật: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tải các thông báo hệ thống: cảnh báo tồn kho thấp, khuyến mãi, bảo trì.
        /// Nếu không có thông báo nào, hiển thị thông báo mặc định.
        /// </summary>
        private void LoadSystemNotifications()
        {
            try
            {
                SystemNotifications.Clear();
                using (var db = new QuanLiLinhKienContext())
                {
                    // 1. Cảnh báo tồn kho thấp
                    const int NGUONG_TON_KHO_THAP = 5;
                    var sanPhamTonKhoThap = db.Khos
                        .Join(db.SanPhams, k => k.MaSanPham, sp => sp.MaSanPham,
                            (k, sp) => new { Kho = k, SanPham = sp })
                        .Where(x => x.Kho.TonKho <= NGUONG_TON_KHO_THAP)
                        .Take(5)
                        .ToList();

                    if (sanPhamTonKhoThap.Any())
                    {
                        var danhSachSanPham = string.Join(", ",
                            sanPhamTonKhoThap.Select(x => $"{x.SanPham.TenSanPham} (còn {x.Kho.TonKho})"));
                        SystemNotifications.Add(new NotificationModel
                        {
                            Title = "Cảnh báo tồn kho thấp",
                            Message = $"Các sản phẩm sau có tồn kho thấp cần nhập thêm: {danhSachSanPham}",
                            CreatedAt = DateTime.Now,
                            LoaiThongBao = "CanhBao",
                            BieuTuong = "AlertCircleOutline"
                        });
                    }

                    // 2. Thông báo khuyến mãi đang diễn ra
                    var homNay = DateOnly.FromDateTime(DateTime.Now);
                    var khuyenMaiHienTai = db.KhuyenMais
                        .Where(km => km.NgayBatDau <= homNay && km.NgayKetThuc >= homNay && (km.IsDeleted == null || km.IsDeleted == false))
                        .Take(3)
                        .ToList();

                    foreach (var khuyenMai in khuyenMaiHienTai)
                    {
                        SystemNotifications.Add(new NotificationModel
                        {
                            Title = khuyenMai.TenKhuyenMai,
                            Message = $"{khuyenMai.MoTa}. Áp dụng từ {khuyenMai.NgayBatDau:dd/MM/yyyy} đến {khuyenMai.NgayKetThuc:dd/MM/yyyy}",
                            CreatedAt = DateTime.Now,
                            LoaiThongBao = "KhuyenMai",
                            BieuTuong = "Sale"
                        });
                    }

                    // Nếu không có thông báo nào, hiển thị thông báo mặc định
                    if (!SystemNotifications.Any())
                    {
                        SystemNotifications.Add(new NotificationModel
                        {
                            Title = "Không có thông báo mới",
                            Message = "Hiện không có thông báo quan trọng nào cần hiển thị.",
                            CreatedAt = DateTime.Now,
                            LoaiThongBao = "ThongTin",
                            BieuTuong = "InformationOutline"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                SystemNotifications.Add(new NotificationModel
                {
                    Title = "Lỗi hệ thống",
                    Message = "Không thể tải thông báo. Vui lòng thử lại sau.",
                    CreatedAt = DateTime.Now,
                    LoaiThongBao = "LoiHong",
                    BieuTuong = "AlertCircleOutline"
                });
                Debug.WriteLine($"Lỗi tải thông báo: {ex.Message}");
            }
        }

        #endregion

        #region ====== Export & Navigation ======

        /// <summary>
        /// Xuất báo cáo tổng quan ra file Excel (gồm thống kê, top sản phẩm, dịch vụ nổi bật).
        /// </summary>
        /// <summary>
        /// Xuất báo cáo tổng quan ra file Excel (gồm thống kê, top sản phẩm, dịch vụ nổi bật và các sheet bổ sung).
        /// </summary>
        /// <summary>
        /// Xuất báo cáo tổng quan ra file Excel (gộp tổng quan, top sản phẩm, dịch vụ nổi bật trong một sheet).
        /// </summary>
        private async void ExportReport()
        {
            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Excel Files|*.xlsx",
                    DefaultExt = "xlsx",
                    FileName = $"BaoCaoTongQuan_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    Mouse.OverrideCursor = Cursors.Wait;
                    IsExporting = true;

                    await Task.Run(() =>
                    {
                        using (var workbook = new XLWorkbook())
                        {
                            // ✅ THAY ĐỔI: Gộp tất cả vào một sheet "Báo cáo tổng quan"
                            var mainSheet = workbook.Worksheets.Add("Báo cáo tổng quan");

                            int currentRow = 1;

                            // =================PHẦN TIÊU ĐỀ CHÍNH=================
                            mainSheet.Cell(currentRow, 1).Value = "BÁO CÁO TỔNG QUAN HỆ THỐNG";
                            mainSheet.Range(currentRow, 1, currentRow, 6).Merge();
                            var titleRange = mainSheet.Range(currentRow, 1, currentRow, 6);
                            titleRange.Style.Font.Bold = true;
                            titleRange.Style.Font.FontSize = 20;
                            titleRange.Style.Font.FontColor = XLColor.DarkBlue;
                            titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                            titleRange.Style.Border.BottomBorder = XLBorderStyleValues.Thick;
                            titleRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
                            currentRow += 2;

                            // Thông tin báo cáo
                            mainSheet.Cell(currentRow, 1).Value = "Ngày tạo:";
                            mainSheet.Cell(currentRow, 1).Style.Font.Bold = true;
                            mainSheet.Cell(currentRow, 2).Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                            currentRow++;

                            mainSheet.Cell(currentRow, 1).Value = "Người tạo:";
                            mainSheet.Cell(currentRow, 1).Style.Font.Bold = true;
                            mainSheet.Cell(currentRow, 2).Value = !string.IsNullOrEmpty(CurrentUserName) ? CurrentUserName : "Không xác định";
                            currentRow += 2;

                            // =================PHẦN THỐNG KÊ CHÍNH=================
                            mainSheet.Cell(currentRow, 1).Value = "I. THỐNG KÊ CHÍNH";
                            mainSheet.Range(currentRow, 1, currentRow, 6).Merge();
                            var sectionRange = mainSheet.Range(currentRow, 1, currentRow, 6);
                            sectionRange.Style.Font.Bold = true;
                            sectionRange.Style.Font.FontSize = 16;
                            sectionRange.Style.Font.FontColor = XLColor.DarkBlue;
                            sectionRange.Style.Fill.BackgroundColor = XLColor.LightGray;
                            sectionRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                            currentRow += 2;

                            string periodText = SelectedStatisticPeriod switch
                            {
                                "Ngày" => "hôm nay",
                                "Tuần" => "tuần này",
                                "Năm" => "năm nay",
                                "Tùy chọn" => $"từ {CustomStartDate:dd/MM/yyyy} đến {CustomEndDate:dd/MM/yyyy}",
                                _ => "tháng này"
                            };

                            // Header bảng thống kê
                            var statsHeaders = new[] { "Chỉ số", "Giá trị", "Đơn vị", "Thay đổi (%)" };
                            for (int i = 0; i < statsHeaders.Length; i++)
                            {
                                mainSheet.Cell(currentRow, i + 1).Value = statsHeaders[i];
                                mainSheet.Cell(currentRow, i + 1).Style.Font.Bold = true;
                                mainSheet.Cell(currentRow, i + 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
                                mainSheet.Cell(currentRow, i + 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            }
                            currentRow++;

                            // Dữ liệu thống kê
                            var statsData = new[]
                            {
                        new { Ten = $"Số lần nhập hàng {periodText}", GiaTri = SoLanNhapKho >= 0 ? SoLanNhapKho.ToString("N0") : "0", DonVi = "lần", ThayDoi = $"{(!double.IsNaN(NhapKhoChangePercent) && !double.IsInfinity(NhapKhoChangePercent) ? NhapKhoChangePercent : 0):+0.0;-0.0;0}%" },
                        new { Ten = $"Doanh thu {periodText}", GiaTri = (DoanhThuThang >= 0 ? DoanhThuThang : 0).ToString("N0"), DonVi = "VNĐ", ThayDoi = $"{(!double.IsNaN(DoanhThuChangePercent) && !double.IsInfinity(DoanhThuChangePercent) ? DoanhThuChangePercent : 0):+0.0;-0.0;0}%" },
                        new { Ten = "Tổng tồn kho hiện tại", GiaTri = (TongSoLuongTonKho >= 0 ? TongSoLuongTonKho : 0).ToString("N0"), DonVi = "sản phẩm", ThayDoi = $"{(!double.IsNaN(TonKhoChangePercent) && !double.IsInfinity(TonKhoChangePercent) ? TonKhoChangePercent : 0):+0.0;-0.0;0}%" },
                        new { Ten = "Tổng số khách hàng", GiaTri = (TongKhachHang >= 0 ? TongKhachHang : 0).ToString("N0"), DonVi = "khách hàng", ThayDoi = $"{(!double.IsNaN(KhachHangChangePercent) && !double.IsInfinity(KhachHangChangePercent) ? KhachHangChangePercent : 0):+0.0;-0.0;0}%" }
                    };

                            foreach (var item in statsData)
                            {
                                mainSheet.Cell(currentRow, 1).Value = item.Ten;
                                mainSheet.Cell(currentRow, 2).Value = item.GiaTri;
                                mainSheet.Cell(currentRow, 3).Value = item.DonVi;
                                mainSheet.Cell(currentRow, 4).Value = item.ThayDoi;

                                // Định dạng border
                                for (int col = 1; col <= 4; col++)
                                {
                                    mainSheet.Cell(currentRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                                }

                                // Màu chữ cho cột thay đổi
                                var changeValue = item.ThayDoi.Replace("%", "").Replace("+", "");
                                if (double.TryParse(changeValue, out double changePercent))
                                {
                                    mainSheet.Cell(currentRow, 4).Style.Font.FontColor = changePercent >= 0 ? XLColor.DarkGreen : XLColor.DarkRed;
                                }

                                currentRow++;
                            }
                            currentRow += 2;

                            // =================PHẦN TOP SẢN PHẨM=================
                            mainSheet.Cell(currentRow, 1).Value = "II. TOP SẢN PHẨM BÁN CHẠY";
                            mainSheet.Range(currentRow, 1, currentRow, 6).Merge();
                            var productSectionRange = mainSheet.Range(currentRow, 1, currentRow, 6);
                            productSectionRange.Style.Font.Bold = true;
                            productSectionRange.Style.Font.FontSize = 16;
                            productSectionRange.Style.Font.FontColor = XLColor.DarkBlue;
                            productSectionRange.Style.Fill.BackgroundColor = XLColor.LightGray;
                            productSectionRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                            currentRow += 2;

                            // Header bảng sản phẩm
                            var productHeaders = new[] { "STT", "Tên sản phẩm", "Số lượng đã bán" };
                            for (int i = 0; i < productHeaders.Length; i++)
                            {
                                mainSheet.Cell(currentRow, i + 1).Value = productHeaders[i];
                                mainSheet.Cell(currentRow, i + 1).Style.Font.Bold = true;
                                mainSheet.Cell(currentRow, i + 1).Style.Fill.BackgroundColor = XLColor.LightGreen;
                                mainSheet.Cell(currentRow, i + 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            }
                            currentRow++;

                            // Dữ liệu sản phẩm
                            if (TopProducts != null && TopProducts.Any())
                            {
                                int stt = 1;
                                foreach (var product in TopProducts)
                                {
                                    mainSheet.Cell(currentRow, 1).Value = stt++;
                                    mainSheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                                    mainSheet.Cell(currentRow, 2).Value = !string.IsNullOrEmpty(product.TenSanPham) ? product.TenSanPham : "Không xác định";

                                    mainSheet.Cell(currentRow, 3).Value = product.SoLuongBan >= 0 ? product.SoLuongBan : 0;
                                    mainSheet.Cell(currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                                    // Border cho từng ô
                                    for (int col = 1; col <= 3; col++)
                                    {
                                        mainSheet.Cell(currentRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                                    }
                                    currentRow++;
                                }
                            }
                            else
                            {
                                mainSheet.Cell(currentRow, 1).Value = "Không có dữ liệu sản phẩm";
                                mainSheet.Range(currentRow, 1, currentRow, 3).Merge();
                                mainSheet.Range(currentRow, 1, currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                mainSheet.Range(currentRow, 1, currentRow, 3).Style.Fill.BackgroundColor = XLColor.LightYellow;
                                currentRow++;
                            }
                            currentRow += 2;

                            // =================PHẦN DỊCH VỤ NỔI BẬT=================
                            mainSheet.Cell(currentRow, 1).Value = "III. DỊCH VỤ NỔI BẬT";
                            mainSheet.Range(currentRow, 1, currentRow, 6).Merge();
                            var serviceSectionRange = mainSheet.Range(currentRow, 1, currentRow, 6);
                            serviceSectionRange.Style.Font.Bold = true;
                            serviceSectionRange.Style.Font.FontSize = 16;
                            serviceSectionRange.Style.Font.FontColor = XLColor.DarkBlue;
                            serviceSectionRange.Style.Fill.BackgroundColor = XLColor.LightGray;
                            serviceSectionRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                            currentRow += 2;

                            // Header bảng dịch vụ
                            var serviceHeaders = new[] { "STT", "Tên dịch vụ", "Giá dịch vụ" };
                            for (int i = 0; i < serviceHeaders.Length; i++)
                            {
                                mainSheet.Cell(currentRow, i + 1).Value = serviceHeaders[i];
                                mainSheet.Cell(currentRow, i + 1).Style.Font.Bold = true;
                                mainSheet.Cell(currentRow, i + 1).Style.Fill.BackgroundColor = XLColor.LightCoral;
                                mainSheet.Cell(currentRow, i + 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            }
                            currentRow++;

                            // Dữ liệu dịch vụ
                            if (FeaturedServices != null && FeaturedServices.Any())
                            {
                                int stt = 1;
                                foreach (var service in FeaturedServices)
                                {
                                    mainSheet.Cell(currentRow, 1).Value = stt++;
                                    mainSheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                                    mainSheet.Cell(currentRow, 2).Value = !string.IsNullOrEmpty(service.TenDichVu) ? service.TenDichVu : "Không xác định";

                                    var giaValue = service.GiaDichVu >= 0 ? service.GiaDichVu : 0;
                                    mainSheet.Cell(currentRow, 3).Value = (double)giaValue;
                                    mainSheet.Cell(currentRow, 3).Style.NumberFormat.Format = "#,##0\" VNĐ\"";
                                    mainSheet.Cell(currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                                    // Border cho từng ô
                                    for (int col = 1; col <= 3; col++)
                                    {
                                        mainSheet.Cell(currentRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                                    }
                                    currentRow++;
                                }
                            }
                            else
                            {
                                mainSheet.Cell(currentRow, 1).Value = "Không có dữ liệu dịch vụ";
                                mainSheet.Range(currentRow, 1, currentRow, 3).Merge();
                                mainSheet.Range(currentRow, 1, currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                mainSheet.Range(currentRow, 1, currentRow, 3).Style.Fill.BackgroundColor = XLColor.LightYellow;
                                currentRow++;
                            }

                            // =================ĐIỀU CHỈNH KÍCH THƯỚC CỘT=================
                            mainSheet.Column("A").Width = 35; // Cột chỉ số/STT
                            mainSheet.Column("B").Width = 40; // Cột tên sản phẩm/dịch vụ
                            mainSheet.Column("C").Width = 20; // Cột số lượng/giá
                            mainSheet.Column("D").Width = 15; // Cột thay đổi %
                            mainSheet.Column("E").Width = 10;
                            mainSheet.Column("F").Width = 10;

                            // ✅ GIỮ NGUYÊN: Các sheet chi tiết khác
                            TaoSheetSanPhamTrongKho(workbook);
                            TaoSheetHoaDon(workbook);
                            TaoSheetKhachHang(workbook);
                            TaoSheetSanPhamTonKhoThap(workbook);

                            workbook.SaveAs(saveFileDialog.FileName);
                        }
                    });

                    Mouse.OverrideCursor = null;
                    IsExporting = false;

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show("Xuất báo cáo Excel thành công!", "Thông báo",
                            MessageBoxButton.OK, MessageBoxImage.Information);

                        if (System.IO.File.Exists(saveFileDialog.FileName))
                        {
                            try
                            {
                                Process.Start(new ProcessStartInfo(saveFileDialog.FileName) { UseShellExecute = true });
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show($"Không thể mở file: {ex.Message}", "Cảnh báo",
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                            }
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                Mouse.OverrideCursor = null;
                IsExporting = false;
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Lỗi khi xuất báo cáo: {ex.Message}", "Lỗi",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        }

        /// <summary>
        /// ✅ KHẮC PHỤC: Tạo sheet sản phẩm hiện có trong kho - Sửa lỗi màu tràn
        /// </summary>
        /// <summary>
        /// ✅ CẢI TIẾN: Tạo sheet sản phẩm trong kho với màu sắc nhẹ nhàng và width hợp lý
        /// </summary>
        private void TaoSheetSanPhamTrongKho(XLWorkbook workbook)
        {
            try
            {
                var productStockSheet = workbook.Worksheets.Add("Sản phẩm trong kho");

                int currentRow = 1;

                // Header chính với màu nhẹ
                productStockSheet.Cell(currentRow, 1).Value = "BÁO CÁO SẢN PHẨM TRONG KHO";
                productStockSheet.Range(currentRow, 1, currentRow, 8).Merge();
                var titleRange = productStockSheet.Range(currentRow, 1, currentRow, 8);
                titleRange.Style.Font.Bold = true;
                titleRange.Style.Font.FontSize = 16;
                titleRange.Style.Font.FontColor = XLColor.DarkBlue;
                titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                titleRange.Style.Fill.BackgroundColor = XLColor.AliceBlue; // Màu xanh nhẹ
                titleRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                currentRow += 2;

                // Thông tin báo cáo
                productStockSheet.Cell(currentRow, 1).Value = $"Ngày tạo: {DateTime.Now:dd/MM/yyyy HH:mm}";
                productStockSheet.Cell(currentRow, 1).Style.Font.Italic = true;
                productStockSheet.Cell(currentRow, 6).Value = $"Người tạo: {(!string.IsNullOrEmpty(CurrentUserName) ? CurrentUserName : "Hệ thống")}";
                productStockSheet.Cell(currentRow, 6).Style.Font.Italic = true;
                currentRow += 2;

                using (var db = new QuanLiLinhKienContext())
                {
                    var sanPhamTrongKho = (from sp in db.SanPhams
                                           join kho in db.Khos on sp.MaSanPham equals kho.MaSanPham into khoGroup
                                           from kho in khoGroup.DefaultIfEmpty()
                                           join loaiSP in db.LoaiSanPhams on sp.MaLoaiSanPham equals loaiSP.MaLoaiSanPham into loaiGroup
                                           from loaiSP in loaiGroup.DefaultIfEmpty()
                                           join ncc in db.NhaCungCaps on sp.MaNhaCungCap equals ncc.MaNhaCungCap into nccGroup
                                           from ncc in nccGroup.DefaultIfEmpty()
                                           where (sp.IsDeleted == null || sp.IsDeleted == false) &&
                                                 (kho.IsDeleted == null || kho.IsDeleted == false)
                                           orderby sp.TenSanPham
                                           select new
                                           {
                                               sp.MaSanPham,
                                               sp.TenSanPham,
                                               LoaiSanPham = loaiSP.TenLoaiSanPham ?? "Không phân loại",
                                               NhaCungCap = ncc.TenNhaCungCap ?? "Không xác định",
                                               TonKho = kho.TonKho ?? 0,
                                               sp.GiaBan
                                           }).ToList();

                    // Thống kê tổng quan
                    var tongSoSanPham = sanPhamTrongKho.Count;
                    var tongTonKho = sanPhamTrongKho.Sum(x => x.TonKho);
                    var sanPhamHetHang = sanPhamTrongKho.Count(x => x.TonKho <= 0);
                    var sanPhamSapHet = sanPhamTrongKho.Count(x => x.TonKho > 0 && x.TonKho <= 5);
                    var tongGiaTriKho = sanPhamTrongKho.Sum(x => x.TonKho * (x.GiaBan ?? 0));

                    // Bảng thống kê tổng quan với màu nhẹ
                    productStockSheet.Cell(currentRow, 1).Value = "THỐNG KÊ TỔNG QUAN";
                    productStockSheet.Range(currentRow, 1, currentRow, 8).Merge();
                    var statsHeaderRange = productStockSheet.Range(currentRow, 1, currentRow, 8);
                    statsHeaderRange.Style.Font.Bold = true;
                    statsHeaderRange.Style.Font.FontSize = 14;
                    statsHeaderRange.Style.Font.FontColor = XLColor.DarkSlateBlue;
                    statsHeaderRange.Style.Fill.BackgroundColor = XLColor.Lavender; // Màu tím nhẹ
                    statsHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentRow += 2;

                    // Dữ liệu thống kê với màu nhẹ
                    var statsData = new[,]
                    {
                { "Tổng số sản phẩm:", tongSoSanPham.ToString("N0"), "Tổng tồn kho:", tongTonKho.ToString("N0") },
                { "Hết hàng:", sanPhamHetHang.ToString("N0"), "Sắp hết:", sanPhamSapHet.ToString("N0") },
                { "Tổng giá trị kho:", $"{tongGiaTriKho:N0} VNĐ", "Tỷ lệ hết hàng:", $"{(tongSoSanPham > 0 ? (double)sanPhamHetHang / tongSoSanPham * 100 : 0):F1}%" }
            };

                    for (int i = 0; i < 3; i++)
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            var cell = productStockSheet.Cell(currentRow + i, j + 1);
                            cell.Value = statsData[i, j];

                            if (j % 2 == 0) // Cột label
                            {
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.LightSteelBlue; // Màu xanh nhẹ
                            }
                            else // Cột value
                            {
                                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.LightCyan; // Màu xanh rất nhẹ
                            }
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        }
                    }
                    currentRow += 5;

                    // Bảng chi tiết sản phẩm
                    productStockSheet.Cell(currentRow, 1).Value = "CHI TIẾT SẢN PHẨM";
                    productStockSheet.Range(currentRow, 1, currentRow, 8).Merge();
                    var detailHeaderRange = productStockSheet.Range(currentRow, 1, currentRow, 8);
                    detailHeaderRange.Style.Font.Bold = true;
                    detailHeaderRange.Style.Font.FontSize = 14;
                    detailHeaderRange.Style.Font.FontColor = XLColor.DarkGreen;
                    detailHeaderRange.Style.Fill.BackgroundColor = XLColor.LightGreen; // Màu xanh lá nhẹ
                    detailHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentRow += 2;

                    // Headers bảng với màu nhẹ
                    var headers = new[] { "Mã SP", "Tên sản phẩm", "Loại sản phẩm", "Nhà cung cấp", "Tồn kho", "Giá bán", "Giá trị tồn", "Trạng thái" };
                    for (int i = 0; i < headers.Length; i++)
                    {
                        var headerCell = productStockSheet.Cell(currentRow, i + 1);
                        headerCell.Value = headers[i];
                        headerCell.Style.Font.Bold = true;
                        headerCell.Style.Font.FontColor = XLColor.DarkGreen;
                        headerCell.Style.Fill.BackgroundColor = XLColor.Honeydew; // Màu xanh lá rất nhẹ
                        headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        headerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    currentRow++;

                    // Dữ liệu sản phẩm với màu nhẹ
                    foreach (var item in sanPhamTrongKho)
                    {
                        productStockSheet.Cell(currentRow, 1).Value = item.MaSanPham;
                        productStockSheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        productStockSheet.Cell(currentRow, 2).Value = item.TenSanPham ?? "Không xác định";
                        productStockSheet.Cell(currentRow, 3).Value = item.LoaiSanPham;
                        productStockSheet.Cell(currentRow, 4).Value = item.NhaCungCap;

                        productStockSheet.Cell(currentRow, 5).Value = item.TonKho;
                        productStockSheet.Cell(currentRow, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        productStockSheet.Cell(currentRow, 6).Value = (double)(item.GiaBan ?? 0);
                        productStockSheet.Cell(currentRow, 6).Style.NumberFormat.Format = "#,##0\" VNĐ\"";
                        productStockSheet.Cell(currentRow, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                        var giaTriTon = item.TonKho * (item.GiaBan ?? 0);
                        productStockSheet.Cell(currentRow, 7).Value = (double)giaTriTon;
                        productStockSheet.Cell(currentRow, 7).Style.NumberFormat.Format = "#,##0\" VNĐ\"";
                        productStockSheet.Cell(currentRow, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                        string trangThai = item.TonKho <= 0 ? "Hết hàng" :
                                          item.TonKho <= 5 ? "Sắp hết" : "Còn hàng";
                        productStockSheet.Cell(currentRow, 8).Value = trangThai;
                        productStockSheet.Cell(currentRow, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        // Tô màu theo trạng thái với màu nhẹ nhàng
                        var rowRange = productStockSheet.Range(currentRow, 1, currentRow, 8);
                        if (item.TonKho <= 0)
                        {
                            rowRange.Style.Fill.BackgroundColor = XLColor.MistyRose; // Màu đỏ rất nhẹ
                        }
                        else if (item.TonKho <= 5)
                        {
                            rowRange.Style.Fill.BackgroundColor = XLColor.LemonChiffon; // Màu vàng rất nhẹ
                        }

                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        currentRow++;
                    }
                }

                // ✅ ĐIỀU CHỈNH KÍCH THƯỚC CỘT ĐỂ HIỂN THỊ ĐẦY ĐỦ NỘI DUNG
                productStockSheet.Column("A").Width = 12;  // Mã SP
                productStockSheet.Column("B").Width = 40;  // Tên sản phẩm (tăng từ 30)
                productStockSheet.Column("C").Width = 25;  // Loại sản phẩm (tăng từ 20)
                productStockSheet.Column("D").Width = 30;  // Nhà cung cấp (tăng từ 25)
                productStockSheet.Column("E").Width = 12;  // Tồn kho
                productStockSheet.Column("F").Width = 18;  // Giá bán (tăng từ 15)
                productStockSheet.Column("G").Width = 20;  // Giá trị tồn (tăng từ 18)
                productStockSheet.Column("H").Width = 15;  // Trạng thái
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi tạo sheet sản phẩm trong kho: {ex.Message}");
            }
        }

        /// <summary>
        /// ✅ CẢI TIẾN: Tạo sheet hóa đơn với màu sắc nhẹ nhàng và width hợp lý
        /// </summary>
        private void TaoSheetHoaDon(XLWorkbook workbook)
        {
            try
            {
                var invoiceSheet = workbook.Worksheets.Add("Hóa đơn");
                int currentRow = 1;

                // Header chính với màu nhẹ
                invoiceSheet.Cell(currentRow, 1).Value = "BÁO CÁO HÓA ĐƠN BÁN HÀNG";
                invoiceSheet.Range(currentRow, 1, currentRow, 8).Merge();
                var titleRange = invoiceSheet.Range(currentRow, 1, currentRow, 8);
                titleRange.Style.Font.Bold = true;
                titleRange.Style.Font.FontSize = 16;
                titleRange.Style.Font.FontColor = XLColor.DarkRed;
                titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                titleRange.Style.Fill.BackgroundColor = XLColor.LavenderBlush; // Màu đỏ rất nhẹ
                titleRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                currentRow += 2;

                using (var db = new QuanLiLinhKienContext())
                {
                    var hoaDons = db.HoaDons
                        .Include(h => h.MaKhachHangNavigation)
                        .Include(h => h.MaNhanVienNavigation)
                        .Where(h => h.IsDeleted == null || h.IsDeleted == false)
                        .OrderByDescending(h => h.NgayLapHoaDon)
                        .Take(1000)
                        .ToList();

                    // Thống kê tổng quan
                    var tongHoaDon = hoaDons.Count;
                    var tongDoanhThu = hoaDons.Sum(h => h.TongTien ?? 0);
                    var hoaDonHomNay = hoaDons.Count(h => h.NgayLapHoaDon.Date == DateTime.Today);
                    var doanhThuHomNay = hoaDons.Where(h => h.NgayLapHoaDon.Date == DateTime.Today).Sum(h => h.TongTien ?? 0);
                    var hoaDonDaThanhToan = hoaDons.Count(h => h.TrangThai == "Đã thanh toán");

                    // Thông tin thời gian
                    invoiceSheet.Cell(currentRow, 1).Value = $"Ngày tạo: {DateTime.Now:dd/MM/yyyy HH:mm}";
                    invoiceSheet.Cell(currentRow, 6).Value = $"Người tạo: {(!string.IsNullOrEmpty(CurrentUserName) ? CurrentUserName : "Hệ thống")}";
                    currentRow += 2;

                    // Bảng thống kê với màu nhẹ
                    invoiceSheet.Cell(currentRow, 1).Value = "THỐNG KÊ TỔNG QUAN";
                    invoiceSheet.Range(currentRow, 1, currentRow, 8).Merge();
                    var statsHeaderRange = invoiceSheet.Range(currentRow, 1, currentRow, 8);
                    statsHeaderRange.Style.Font.Bold = true;
                    statsHeaderRange.Style.Font.FontSize = 14;
                    statsHeaderRange.Style.Font.FontColor = XLColor.MidnightBlue;
                    statsHeaderRange.Style.Fill.BackgroundColor = XLColor.AliceBlue; // Màu xanh rất nhẹ
                    statsHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentRow += 2;

                    var statsData = new[,]
                    {
                { "Tổng hóa đơn:", tongHoaDon.ToString("N0"), "Tổng doanh thu:", $"{tongDoanhThu:N0} VNĐ" },
                { "HĐ hôm nay:", hoaDonHomNay.ToString("N0"), "DT hôm nay:", $"{doanhThuHomNay:N0} VNĐ" },
                { "Đã thanh toán:", hoaDonDaThanhToan.ToString("N0"), "Tỷ lệ TT:", $"{(tongHoaDon > 0 ? (double)hoaDonDaThanhToan / tongHoaDon * 100 : 0):F1}%" }
            };

                    for (int i = 0; i < 3; i++)
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            var cell = invoiceSheet.Cell(currentRow + i, j + 1);
                            cell.Value = statsData[i, j];

                            if (j % 2 == 0)
                            {
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.LightSteelBlue; // Màu xanh nhẹ
                            }
                            else
                            {
                                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.LightCyan; // Màu xanh rất nhẹ
                            }
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        }
                    }
                    currentRow += 5;

                    // Bảng chi tiết hóa đơn với màu nhẹ
                    invoiceSheet.Cell(currentRow, 1).Value = "CHI TIẾT HÓA ĐƠN";
                    invoiceSheet.Range(currentRow, 1, currentRow, 8).Merge();
                    var detailHeaderRange = invoiceSheet.Range(currentRow, 1, currentRow, 8);
                    detailHeaderRange.Style.Font.Bold = true;
                    detailHeaderRange.Style.Font.FontSize = 14;
                    detailHeaderRange.Style.Font.FontColor = XLColor.DarkGreen;
                    detailHeaderRange.Style.Fill.BackgroundColor = XLColor.LightGreen; // Màu xanh lá nhẹ
                    detailHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentRow += 2;

                    // Headers với màu nhẹ
                    var headers = new[] { "Mã HĐ", "Ngày lập", "Khách hàng", "SĐT", "Nhân viên", "Tổng tiền", "Trạng thái", "Ghi chú" };
                    for (int i = 0; i < headers.Length; i++)
                    {
                        var headerCell = invoiceSheet.Cell(currentRow, i + 1);
                        headerCell.Value = headers[i];
                        headerCell.Style.Font.Bold = true;
                        headerCell.Style.Font.FontColor = XLColor.DarkGreen;
                        headerCell.Style.Fill.BackgroundColor = XLColor.Honeydew; // Màu xanh lá rất nhẹ
                        headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        headerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    currentRow++;

                    // Dữ liệu hóa đơn với màu nhẹ
                    foreach (var hoaDon in hoaDons)
                    {
                        invoiceSheet.Cell(currentRow, 1).Value = hoaDon.MaHoaDon;
                        invoiceSheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        invoiceSheet.Cell(currentRow, 2).Value = hoaDon.NgayLapHoaDon.ToString("dd/MM/yyyy HH:mm");
                        invoiceSheet.Cell(currentRow, 3).Value = hoaDon.MaKhachHangNavigation?.HoTenKhachHang ?? "Khách lẻ";
                        invoiceSheet.Cell(currentRow, 4).Value = hoaDon.MaKhachHangNavigation?.SoDienThoai ?? "-";
                        invoiceSheet.Cell(currentRow, 5).Value = hoaDon.MaNhanVienNavigation?.HoTenNhanVien ?? "Không xác định";

                        var tongTien = hoaDon.TongTien ?? 0;
                        invoiceSheet.Cell(currentRow, 6).Value = (double)tongTien;
                        invoiceSheet.Cell(currentRow, 6).Style.NumberFormat.Format = "#,##0\" VNĐ\"";
                        invoiceSheet.Cell(currentRow, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                        invoiceSheet.Cell(currentRow, 7).Value = hoaDon.TrangThai ?? "Không xác định";
                        invoiceSheet.Cell(currentRow, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        invoiceSheet.Cell(currentRow, 8).Value = hoaDon.GhiChu ?? "";

                        // Tô màu theo trạng thái với màu nhẹ nhàng
                        var rowRange = invoiceSheet.Range(currentRow, 1, currentRow, 8);
                        switch (hoaDon.TrangThai)
                        {
                            case "Đã hủy":
                                rowRange.Style.Fill.BackgroundColor = XLColor.MistyRose; // Màu đỏ rất nhẹ
                                break;
                            case "Chờ thanh toán":
                                rowRange.Style.Fill.BackgroundColor = XLColor.LemonChiffon; // Màu vàng rất nhẹ
                                break;
                            case "Đã thanh toán":
                                rowRange.Style.Fill.BackgroundColor = XLColor.LightGreen; // Màu xanh lá nhẹ
                                break;
                        }

                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        currentRow++;
                    }
                }

                // ✅ ĐIỀU CHỈNH KÍCH THƯỚC CỘT ĐỂ HIỂN THỊ ĐẦY ĐỦ NỘI DUNG
                invoiceSheet.Column("A").Width = 12;  // Mã HĐ
                invoiceSheet.Column("B").Width = 20;  // Ngày lập (tăng từ 16)
                invoiceSheet.Column("C").Width = 30;  // Khách hàng (tăng từ 25)
                invoiceSheet.Column("D").Width = 15;  // SĐT
                invoiceSheet.Column("E").Width = 25;  // Nhân viên (tăng từ 20)
                invoiceSheet.Column("F").Width = 18;  // Tổng tiền (tăng từ 15)
                invoiceSheet.Column("G").Width = 18;  // Trạng thái (tăng từ 15)
                invoiceSheet.Column("H").Width = 35;  // Ghi chú (tăng từ 30)
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi tạo sheet hóa đơn: {ex.Message}");
            }
        }

        /// <summary>
        /// ✅ CẢI TIẾN: Tạo sheet khách hàng với màu sắc nhẹ nhàng và width hợp lý
        /// </summary>
        private void TaoSheetKhachHang(XLWorkbook workbook)
        {
            try
            {
                var customerSheet = workbook.Worksheets.Add("Khách hàng");
                int currentRow = 1;

                // Header chính với màu nhẹ
                customerSheet.Cell(currentRow, 1).Value = "BÁO CÁO KHÁCH HÀNG";
                customerSheet.Range(currentRow, 1, currentRow, 8).Merge();
                var titleRange = customerSheet.Range(currentRow, 1, currentRow, 8);
                titleRange.Style.Font.Bold = true;
                titleRange.Style.Font.FontSize = 16;
                titleRange.Style.Font.FontColor = XLColor.DarkOrange;
                titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                titleRange.Style.Fill.BackgroundColor = XLColor.PapayaWhip; // Màu cam rất nhẹ
                titleRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                currentRow += 2;

                using (var db = new QuanLiLinhKienContext())
                {
                    var khachHangs = db.KhachHangs
                        .Include(k => k.MaLoaiKhachHangNavigation)
                        .Where(k => k.IsDeleted == null || k.IsDeleted == false)
                        .OrderBy(k => k.HoTenKhachHang)
                        .ToList();

                    // Tính doanh số cho từng khách hàng
                    foreach (var khach in khachHangs)
                    {
                        khach.TongDoanhSo = db.HoaDons
                            .Where(h => h.MaKhachHang == khach.MaKhachHang && (h.IsDeleted == null || h.IsDeleted == false))
                            .Sum(h => h.TongTien ?? 0);
                    }

                    // Thống kê tổng quan
                    var tongKhachHang = khachHangs.Count;
                    var tongDoanhSo = khachHangs.Sum(k => k.TongDoanhSo);
                    var khachVip = khachHangs.Count(k => k.MaLoaiKhachHangNavigation?.TenLoaiKhachHang?.ToLower().Contains("vip") == true);
                    var doanhSoTrungBinh = tongKhachHang > 0 ? tongDoanhSo / tongKhachHang : 0;

                    // Thông tin thời gian
                    customerSheet.Cell(currentRow, 1).Value = $"Ngày tạo: {DateTime.Now:dd/MM/yyyy HH:mm}";
                    customerSheet.Cell(currentRow, 6).Value = $"Người tạo: {(!string.IsNullOrEmpty(CurrentUserName) ? CurrentUserName : "Hệ thống")}";
                    currentRow += 2;

                    // Thống kê tổng quan với màu nhẹ
                    customerSheet.Cell(currentRow, 1).Value = "THỐNG KÊ TỔNG QUAN";
                    customerSheet.Range(currentRow, 1, currentRow, 8).Merge();
                    var statsHeaderRange = customerSheet.Range(currentRow, 1, currentRow, 8);
                    statsHeaderRange.Style.Font.Bold = true;
                    statsHeaderRange.Style.Font.FontSize = 14;
                    statsHeaderRange.Style.Font.FontColor = XLColor.MidnightBlue;
                    statsHeaderRange.Style.Fill.BackgroundColor = XLColor.AliceBlue; // Màu xanh rất nhẹ
                    statsHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentRow += 2;

                    var statsData = new[,]
                    {
                { "Tổng khách hàng:", tongKhachHang.ToString("N0"), "Tổng doanh số:", $"{tongDoanhSo:N0} VNĐ" },
                { "Khách VIP:", khachVip.ToString("N0"), "DS trung bình:", $"{doanhSoTrungBinh:N0} VNĐ" }
            };

                    for (int i = 0; i < 2; i++)
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            var cell = customerSheet.Cell(currentRow + i, j + 1);
                            cell.Value = statsData[i, j];

                            if (j % 2 == 0)
                            {
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.LightSteelBlue; // Màu xanh nhẹ
                            }
                            else
                            {
                                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.LightCyan; // Màu xanh rất nhẹ
                            }
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        }
                    }
                    currentRow += 4;

                    // Phân tích theo loại khách hàng với màu nhẹ
                    customerSheet.Cell(currentRow, 1).Value = "PHÂN TÍCH THEO LOẠI";
                    customerSheet.Range(currentRow, 1, currentRow, 5).Merge();
                    var analysisHeaderRange = customerSheet.Range(currentRow, 1, currentRow, 5);
                    analysisHeaderRange.Style.Font.Bold = true;
                    analysisHeaderRange.Style.Font.FontSize = 14;
                    analysisHeaderRange.Style.Font.FontColor = XLColor.DarkGreen;
                    analysisHeaderRange.Style.Fill.BackgroundColor = XLColor.LightGreen; // Màu xanh lá nhẹ
                    analysisHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentRow += 2;

                    var thongKeLoai = khachHangs
                        .GroupBy(k => k.MaLoaiKhachHangNavigation?.TenLoaiKhachHang ?? "Không phân loại")
                        .Select(g => new
                        {
                            Loai = g.Key,
                            SoLuong = g.Count(),
                            TongDoanhSo = g.Sum(k => k.TongDoanhSo),
                            TyLe = (double)g.Count() / tongKhachHang * 100
                        })
                        .OrderByDescending(x => x.SoLuong)
                        .ToList();

                    // Headers phân tích với màu nhẹ
                    var analysisHeaders = new[] { "Loại khách hàng", "Số lượng", "Tổng doanh số", "Tỷ lệ %", "" };
                    for (int i = 0; i < analysisHeaders.Length - 1; i++)
                    {
                        var headerCell = customerSheet.Cell(currentRow, i + 1);
                        headerCell.Value = analysisHeaders[i];
                        headerCell.Style.Font.Bold = true;
                        headerCell.Style.Font.FontColor = XLColor.DarkGreen;
                        headerCell.Style.Fill.BackgroundColor = XLColor.Honeydew; // Màu xanh lá rất nhẹ
                        headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        headerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    currentRow++;

                    foreach (var item in thongKeLoai)
                    {
                        customerSheet.Cell(currentRow, 1).Value = item.Loai;
                        customerSheet.Cell(currentRow, 2).Value = item.SoLuong;
                        customerSheet.Cell(currentRow, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        customerSheet.Cell(currentRow, 3).Value = (double)item.TongDoanhSo;
                        customerSheet.Cell(currentRow, 3).Style.NumberFormat.Format = "#,##0\" VNĐ\"";
                        customerSheet.Cell(currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                        customerSheet.Cell(currentRow, 4).Value = $"{item.TyLe:F1}%";
                        customerSheet.Cell(currentRow, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        var rowRange = customerSheet.Range(currentRow, 1, currentRow, 4);
                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        currentRow++;
                    }

                    currentRow += 2;

                    // Danh sách khách hàng chi tiết với màu nhẹ
                    customerSheet.Cell(currentRow, 1).Value = "DANH SÁCH CHI TIẾT";
                    customerSheet.Range(currentRow, 1, currentRow, 8).Merge();
                    var detailHeaderRange = customerSheet.Range(currentRow, 1, currentRow, 8);
                    detailHeaderRange.Style.Font.Bold = true;
                    detailHeaderRange.Style.Font.FontSize = 14;
                    detailHeaderRange.Style.Font.FontColor = XLColor.Purple;
                    detailHeaderRange.Style.Fill.BackgroundColor = XLColor.Lavender; // Màu tím nhẹ
                    detailHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentRow += 2;

                    // Headers chi tiết với màu nhẹ
                    var detailHeaders = new[] { "Mã KH", "Họ tên", "Giới tính", "SĐT", "Email", "Địa chỉ", "Loại KH", "Tổng mua" };
                    for (int i = 0; i < detailHeaders.Length; i++)
                    {
                        var headerCell = customerSheet.Cell(currentRow, i + 1);
                        headerCell.Value = detailHeaders[i];
                        headerCell.Style.Font.Bold = true;
                        headerCell.Style.Font.FontColor = XLColor.Purple;
                        headerCell.Style.Fill.BackgroundColor = XLColor.Thistle; // Màu tím rất nhẹ
                        headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        headerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    currentRow++;

                    // Dữ liệu khách hàng với màu nhẹ
                    foreach (var khach in khachHangs.OrderByDescending(k => k.TongDoanhSo))
                    {
                        customerSheet.Cell(currentRow, 1).Value = khach.MaKhachHang;
                        customerSheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        customerSheet.Cell(currentRow, 2).Value = khach.HoTenKhachHang ?? "Không xác định";
                        customerSheet.Cell(currentRow, 3).Value = khach.GioiTinh ?? "";
                        customerSheet.Cell(currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        customerSheet.Cell(currentRow, 4).Value = khach.SoDienThoai ?? "";
                        customerSheet.Cell(currentRow, 5).Value = khach.Email ?? "";
                        customerSheet.Cell(currentRow, 6).Value = khach.DiaChi ?? "";
                        customerSheet.Cell(currentRow, 7).Value = khach.MaLoaiKhachHangNavigation?.TenLoaiKhachHang ?? "Không phân loại";

                        customerSheet.Cell(currentRow, 8).Value = (double)khach.TongDoanhSo;
                        customerSheet.Cell(currentRow, 8).Style.NumberFormat.Format = "#,##0\" VNĐ\"";
                        customerSheet.Cell(currentRow, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                        // Tô màu theo loại khách hàng với màu nhẹ nhàng
                        var rowRange = customerSheet.Range(currentRow, 1, currentRow, 8);
                        var loaiKH = khach.MaLoaiKhachHangNavigation?.TenLoaiKhachHang?.ToLower();
                        if (loaiKH?.Contains("vip") == true || loaiKH?.Contains("sỉ") == true)
                        {
                            rowRange.Style.Fill.BackgroundColor = XLColor.LightGreen; // Màu xanh lá nhẹ
                        }
                        else if (loaiKH?.Contains("thân thiết") == true)
                        {
                            rowRange.Style.Fill.BackgroundColor = XLColor.LightCyan; // Màu xanh nhẹ
                        }

                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        currentRow++;
                    }
                }

                // ✅ ĐIỀU CHỈNH KÍCH THƯỚC CỘT ĐỂ HIỂN THỊ ĐẦY ĐỦ NỘI DUNG
                customerSheet.Column("A").Width = 10;  // Mã KH
                customerSheet.Column("B").Width = 30;  // Họ tên (tăng từ 25)
                customerSheet.Column("C").Width = 12;  // Giới tính
                customerSheet.Column("D").Width = 15;  // SĐT
                customerSheet.Column("E").Width = 30;  // Email (tăng từ 25)
                customerSheet.Column("F").Width = 35;  // Địa chỉ (tăng từ 30)
                customerSheet.Column("G").Width = 20;  // Loại KH (tăng từ 18)
                customerSheet.Column("H").Width = 18;  // Tổng mua (tăng từ 15)
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi tạo sheet khách hàng: {ex.Message}");
            }
        }

        /// <summary>
        /// ✅ CẢI TIẾN: Tạo sheet sản phẩm tồn kho thấp với màu sắc nhẹ nhàng và width hợp lý
        /// </summary>
        private void TaoSheetSanPhamTonKhoThap(XLWorkbook workbook)
        {
            try
            {
                var lowStockSheet = workbook.Worksheets.Add("Cảnh báo tồn kho");
                int currentRow = 1;

                // Header cảnh báo với màu nhẹ
                lowStockSheet.Cell(currentRow, 1).Value = "CẢNH BÁO SẢN PHẨM TỒN KHO THẤP";
                lowStockSheet.Range(currentRow, 1, currentRow, 7).Merge();
                var titleRange = lowStockSheet.Range(currentRow, 1, currentRow, 7);
                titleRange.Style.Font.Bold = true;
                titleRange.Style.Font.FontSize = 16;
                titleRange.Style.Font.FontColor = XLColor.DarkRed;
                titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                titleRange.Style.Fill.BackgroundColor = XLColor.LavenderBlush; // Màu đỏ rất nhẹ
                titleRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                currentRow += 2;

                using (var db = new QuanLiLinhKienContext())
                {
                    const int NGUONG_TON_KHO_THAP = 5;

                    var sanPhamTonKhoThap = (from sp in db.SanPhams
                                             join kho in db.Khos on sp.MaSanPham equals kho.MaSanPham
                                             join loaiSP in db.LoaiSanPhams on sp.MaLoaiSanPham equals loaiSP.MaLoaiSanPham into loaiGroup
                                             from loaiSP in loaiGroup.DefaultIfEmpty()
                                             join ncc in db.NhaCungCaps on sp.MaNhaCungCap equals ncc.MaNhaCungCap into nccGroup
                                             from ncc in nccGroup.DefaultIfEmpty()
                                             where (sp.IsDeleted == null || sp.IsDeleted == false) &&
                                                   (kho.IsDeleted == null || kho.IsDeleted == false) &&
                                                   kho.TonKho <= NGUONG_TON_KHO_THAP
                                             orderby kho.TonKho ascending, sp.TenSanPham
                                             select new
                                             {
                                                 sp.MaSanPham,
                                                 sp.TenSanPham,
                                                 LoaiSanPham = loaiSP.TenLoaiSanPham ?? "Không phân loại",
                                                 NhaCungCap = ncc.TenNhaCungCap ?? "Không xác định",
                                                 TonKho = kho.TonKho ?? 0
                                             }).ToList();

                    // Thông tin cảnh báo
                    var sanPhamHetHang = sanPhamTonKhoThap.Count(x => x.TonKho <= 0);
                    var sanPhamSapHet = sanPhamTonKhoThap.Count(x => x.TonKho > 0 && x.TonKho <= NGUONG_TON_KHO_THAP);

                    lowStockSheet.Cell(currentRow, 1).Value = $"Ngày kiểm tra: {DateTime.Now:dd/MM/yyyy HH:mm}";
                    lowStockSheet.Cell(currentRow, 5).Value = $"Ngưỡng cảnh báo: ≤ {NGUONG_TON_KHO_THAP} sản phẩm";
                    currentRow += 2;

                    // Bảng thống kê cảnh báo với màu nhẹ
                    lowStockSheet.Cell(currentRow, 1).Value = "THỐNG KÊ CẢNH BÁO";
                    lowStockSheet.Range(currentRow, 1, currentRow, 7).Merge();
                    var alertHeaderRange = lowStockSheet.Range(currentRow, 1, currentRow, 7);
                    alertHeaderRange.Style.Font.Bold = true;
                    alertHeaderRange.Style.Font.FontSize = 14;
                    alertHeaderRange.Style.Font.FontColor = XLColor.DarkRed;
                    alertHeaderRange.Style.Fill.BackgroundColor = XLColor.MistyRose; // Màu đỏ nhẹ
                    alertHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentRow += 2;

                    var alertStats = new[,]
                    {
                { "Tổng sản phẩm cảnh báo:", sanPhamTonKhoThap.Count.ToString("N0"), "Hết hàng:", sanPhamHetHang.ToString("N0") },
                { "Sắp hết hàng:", sanPhamSapHet.ToString("N0"), "Mức độ:", sanPhamHetHang > 0 ? "KHẨN CẤP" : "CẢNH BÁO" }
            };

                    for (int i = 0; i < 2; i++)
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            var cell = lowStockSheet.Cell(currentRow + i, j + 1);
                            cell.Value = alertStats[i, j];

                            if (j % 2 == 0)
                            {
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.PeachPuff; // Màu cam nhẹ
                                cell.Style.Font.FontColor = XLColor.DarkOrange;
                            }
                            else
                            {
                                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                cell.Style.Font.Bold = true;
                                cell.Style.Fill.BackgroundColor = XLColor.LemonChiffon; // Màu vàng rất nhẹ
                                cell.Style.Font.FontColor = XLColor.DarkRed;
                            }
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                        }
                    }
                    currentRow += 4;

                    if (sanPhamTonKhoThap.Any())
                    {
                        // Danh sách sản phẩm cần xử lý với màu nhẹ
                        lowStockSheet.Cell(currentRow, 1).Value = "DANH SÁCH SẢN PHẨM CẦN XỬ LÝ";
                        lowStockSheet.Range(currentRow, 1, currentRow, 7).Merge();
                        var listHeaderRange = lowStockSheet.Range(currentRow, 1, currentRow, 7);
                        listHeaderRange.Style.Font.Bold = true;
                        listHeaderRange.Style.Font.FontSize = 14;
                        listHeaderRange.Style.Font.FontColor = XLColor.DarkOrange;
                        listHeaderRange.Style.Fill.BackgroundColor = XLColor.PeachPuff; // Màu cam nhẹ
                        listHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        currentRow += 2;

                        // Headers với màu nhẹ
                        var headers = new[] { "Mã SP", "Tên sản phẩm", "Loại SP", "Nhà cung cấp", "Tồn kho", "Mức cảnh báo", "Trạng thái" };
                        for (int i = 0; i < headers.Length; i++)
                        {
                            var headerCell = lowStockSheet.Cell(currentRow, i + 1);
                            headerCell.Value = headers[i];
                            headerCell.Style.Font.Bold = true;
                            headerCell.Style.Font.FontColor = XLColor.DarkRed;
                            headerCell.Style.Fill.BackgroundColor = XLColor.LavenderBlush; // Màu đỏ rất nhẹ
                            headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                            headerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        }
                        currentRow++;

                        // Dữ liệu sản phẩm với màu nhẹ nhàng
                        foreach (var item in sanPhamTonKhoThap)
                        {
                            lowStockSheet.Cell(currentRow, 1).Value = item.MaSanPham;
                            lowStockSheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            lowStockSheet.Cell(currentRow, 2).Value = item.TenSanPham ?? "Không xác định";
                            lowStockSheet.Cell(currentRow, 3).Value = item.LoaiSanPham;
                            lowStockSheet.Cell(currentRow, 4).Value = item.NhaCungCap;

                            lowStockSheet.Cell(currentRow, 5).Value = item.TonKho;
                            lowStockSheet.Cell(currentRow, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            lowStockSheet.Cell(currentRow, 6).Value = NGUONG_TON_KHO_THAP;
                            lowStockSheet.Cell(currentRow, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            string trangThai = item.TonKho <= 0 ? "HẾT HÀNG" : "SẮP HẾT";
                            lowStockSheet.Cell(currentRow, 7).Value = trangThai;
                            lowStockSheet.Cell(currentRow, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            // Tô màu theo mức độ nghiêm trọng với màu nhẹ nhàng
                            var rowRange = lowStockSheet.Range(currentRow, 1, currentRow, 7);
                            if (item.TonKho <= 0)
                            {
                                rowRange.Style.Fill.BackgroundColor = XLColor.MistyRose; // Màu đỏ rất nhẹ
                                rowRange.Style.Font.FontColor = XLColor.DarkRed;
                                rowRange.Style.Font.Bold = true;
                            }
                            else
                            {
                                rowRange.Style.Fill.BackgroundColor = XLColor.LemonChiffon; // Màu vàng rất nhẹ
                                rowRange.Style.Font.FontColor = XLColor.DarkOrange;
                            }

                            rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            currentRow++;
                        }

                        // Khuyến nghị xử lý
                        currentRow += 2;
                        lowStockSheet.Cell(currentRow, 1).Value = "KHUYẾN NGHỊ XỬ LÝ:";
                        lowStockSheet.Cell(currentRow, 1).Style.Font.Bold = true;
                        lowStockSheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.DarkBlue;
                        currentRow++;

                        var recommendations = new[]
                        {
                    "• Ưu tiên nhập hàng cho sản phẩm hết hàng (màu đỏ nhẹ)",
                    "• Liên hệ nhà cung cấp để đặt hàng bổ sung",
                    "• Theo dõi xu hướng bán để điều chỉnh mức tồn kho",
                    "• Cân nhắc tăng ngưỡng cảnh báo cho sản phẩm bán chạy"
                };

                        foreach (var rec in recommendations)
                        {
                            lowStockSheet.Cell(currentRow, 1).Value = rec;
                            lowStockSheet.Range(currentRow, 1, currentRow, 7).Merge();
                            currentRow++;
                        }
                    }
                    else
                    {
                        lowStockSheet.Cell(currentRow, 1).Value = "✅ KHÔNG CÓ SẢN PHẨM NÀO CẦN CẢNH BÁO";
                        lowStockSheet.Range(currentRow, 1, currentRow, 7).Merge();
                        var noAlertRange = lowStockSheet.Range(currentRow, 1, currentRow, 7);
                        noAlertRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        noAlertRange.Style.Fill.BackgroundColor = XLColor.LightGreen; // Màu xanh lá nhẹ
                        noAlertRange.Style.Font.Bold = true;
                    }
                }

                // ✅ ĐIỀU CHỈNH KÍCH THƯỚC CỘT ĐỂ HIỂN THỊ ĐẦY ĐỦ NỘI DUNG
                lowStockSheet.Column("A").Width = 12;  // Mã SP
                lowStockSheet.Column("B").Width = 35;  // Tên sản phẩm (tăng từ 30)
                lowStockSheet.Column("C").Width = 25;  // Loại SP (tăng từ 20)
                lowStockSheet.Column("D").Width = 30;  // Nhà cung cấp (tăng từ 25)
                lowStockSheet.Column("E").Width = 12;  // Tồn kho
                lowStockSheet.Column("F").Width = 18;  // Mức cảnh báo (tăng từ 15)
                lowStockSheet.Column("G").Width = 15;  // Trạng thái
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi tạo sheet sản phẩm tồn kho thấp: {ex.Message}");
            }
        }
        /// <summary>
        /// Chuyển đến trang danh sách sản phẩm (hiện tại chỉ hiển thị thông báo).
        /// </summary>
        private void ViewAllProducts()
        {
            MessageBox.Show("Chuyển đến trang danh sách sản phẩm", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// Chuyển đến trang danh sách dịch vụ (hiện tại chỉ hiển thị thông báo).
        /// </summary>
        private void ViewAllServices()
        {
            MessageBox.Show("Chuyển đến trang danh sách dịch vụ", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// Chuyển đến trang thông báo hệ thống (hiện tại chỉ hiển thị thông báo).
        /// </summary>
        private void ViewAllNotifications()
        {
            MessageBox.Show("Chuyển đến trang thông báo hệ thống", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #endregion

        #region ====== Messenger & Logout ======

        /// <summary>
        /// Nhận thông báo hóa đơn thay đổi, cập nhật thống kê và biểu đồ.
        /// </summary>
        public void Receive(InvoiceChangedMessage message)
        {
            LoadStatistics();
            LoadChartData(SelectedYear);
        }

        /// <summary>
        /// Đăng xuất khỏi hệ thống, khởi động lại ứng dụng.
        /// </summary>
        private void Logout()
        {
            try
            {
                Debug.WriteLine("Quản lý đăng xuất...");
                CurrentUser.UserName = "";
                CurrentUser.UserId = null;
                CurrentUser.UserRole = "";
                WeakReferenceMessenger.Default.Unregister<InvoiceChangedMessage>(this);

                Application.Current.Dispatcher.Invoke(() =>
                {
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = Process.GetCurrentProcess().MainModule.FileName,
                        UseShellExecute = true
                    };
                    Process.Start(startInfo);
                    Application.Current.Shutdown();
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi đăng xuất: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                Debug.WriteLine($"Lỗi đăng xuất: {ex.Message}");
            }
        }

        #endregion
    }

    #region ====== Supporting Classes ======

    /// <summary>
    /// ViewModel cho sản phẩm bán chạy (dùng cho dashboard).
    /// </summary>
    public class TopProductViewModel
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public int SoLuongBan { get; set; }
    }

    /// <summary>
    /// ViewModel cho dịch vụ nổi bật (dùng cho dashboard).
    /// </summary>
    public class ServiceViewModel
    {
        public int MaDichVu { get; set; }
        public string TenDichVu { get; set; }
        public decimal GiaDichVu { get; set; }
    }

    #endregion
}
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using QuanLiBanLinhKien.Models;
using QuanLiBanLinhKien.CustomModels;
using System.Collections.Generic;
using System.Windows;
using CommunityToolkit.Mvvm.Messaging;
using QuanLiBanLinhKien.ViewModel.Messages;
using QuanLiBanLinhKien.UserControlUC;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel tổng quan cho nhân viên, hiển thị thống kê cá nhân, top sản phẩm, thông báo hệ thống.
    /// </summary>
    public class TongQuanNhanVienViewModel : BaseViewModel,
        IRecipient<InvoiceChangedMessage>,
        IRecipient<CustomerChangedMessage>
    {
        #region ====== Properties ======

        // Thông tin nhân viên
        private int _userId;
        /// <summary>
        /// Mã nhân viên hiện tại.
        /// </summary>
        public int UserId
        {
            get => _userId;
            set { _userId = value; OnPropertyChanged(); }
        }

        private string _tenNhanVien;
        /// <summary>
        /// Tên nhân viên hiện tại.
        /// </summary>
        public string TenNhanVien
        {
            get => _tenNhanVien;
            set { _tenNhanVien = value; OnPropertyChanged(); }
        }

        private string _chucVu;
        /// <summary>
        /// Chức vụ của nhân viên.
        /// </summary>
        public string ChucVu
        {
            get => _chucVu;
            set { _chucVu = value; OnPropertyChanged(); }
        }

        // Thống kê cá nhân
        private int _hoaDonHomNay;
        /// <summary>
        /// Số hóa đơn đã lập trong ngày hôm nay.
        /// </summary>
        public int HoaDonHomNay
        {
            get => _hoaDonHomNay;
            set { _hoaDonHomNay = value; OnPropertyChanged(); }
        }

        private decimal _doanhThuCaNhan;
        /// <summary>
        /// Doanh thu cá nhân trong 30 ngày gần nhất.
        /// </summary>
        public decimal DoanhThuCaNhan
        {
            get => _doanhThuCaNhan;
            set { _doanhThuCaNhan = value; OnPropertyChanged(); }
        }

        private int _sanPhamDaBan;
        /// <summary>
        /// Tổng số sản phẩm đã bán trong 30 ngày gần nhất.
        /// </summary>
        public int SanPhamDaBan
        {
            get => _sanPhamDaBan;
            set { _sanPhamDaBan = value; OnPropertyChanged(); }
        }

        private int _khachHangMoi;
        /// <summary>
        /// Số khách hàng mới trong 30 ngày gần nhất.
        /// </summary>
        public int KhachHangMoi
        {
            get => _khachHangMoi;
            set { _khachHangMoi = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Danh sách top 3 sản phẩm bán chạy nhất của nhân viên.
        /// </summary>
        public ObservableCollection<TopProductViewModel> TopSanPhamBanChay { get; set; }

        /// <summary>
        /// Danh sách top 5 khách hàng có doanh số cao nhất.
        /// </summary>
        public ObservableCollection<CustomerRankingViewModel> XepHangKhachHang { get; set; }

        /// <summary>
        /// Danh sách dịch vụ nổi bật (được sử dụng nhiều nhất).
        /// </summary>
        public ObservableCollection<FeaturedServiceViewModel> DichVuNoiBat { get; set; }

        /// <summary>
        /// Danh sách thông báo hệ thống (cảnh báo, khuyến mãi...).
        /// </summary>
        public ObservableCollection<NotificationModel> ThongBaoHeThong { get; set; }

        // Trạng thái loading
        private bool _isLoading;
        /// <summary>
        /// Trạng thái đang tải dữ liệu.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        #endregion

        #region ====== Commands ======

        /// <summary>
        /// Lệnh làm mới dữ liệu tổng quan.
        /// </summary>
        public ICommand RefreshCommand { get; set; }

        /// <summary>
        /// Lệnh đăng xuất khỏi hệ thống.
        /// </summary>
        public ICommand LogoutCommand { get; set; }

        /// <summary>
        /// Lệnh xem chi tiết sản phẩm.
        /// </summary>
        public ICommand ViewProductDetailCommand { get; set; }

        /// <summary>
        /// Lệnh xem chi tiết khách hàng.
        /// </summary>
        public ICommand ViewCustomerDetailCommand { get; set; }

        /// <summary>
        /// Lệnh xem chi tiết dịch vụ.
        /// </summary>
        public ICommand ViewServiceDetailCommand { get; set; }

        #endregion

        #region ====== Constructors ======

        /// <summary>
        /// Constructor mặc định, dùng cho XAML hoặc khởi tạo không tham số.
        /// </summary>
        public TongQuanNhanVienViewModel() : this("", "", 0)
        {
            // Gọi constructor có tham số với giá trị mặc định
        }

        /// <summary>
        /// Constructor khởi tạo với thông tin nhân viên.
        /// </summary>
        /// <param name="userName">Tên nhân viên</param>
        /// <param name="userRole">Chức vụ</param>
        /// <param name="userId">Mã nhân viên</param>
        public TongQuanNhanVienViewModel(string userName = "", string userRole = "", int userId = 0)
        {
            // Gán thông tin nhân viên
            TenNhanVien = !string.IsNullOrEmpty(userName) ? userName : "Chưa xác định";
            ChucVu = !string.IsNullOrEmpty(userRole) ? userRole : "Nhân viên";
            UserId = userId;

            System.Diagnostics.Debug.WriteLine($"Khởi tạo TongQuanNhanVienViewModel - UserId: {UserId}");

            // Khởi tạo các collection
            TopSanPhamBanChay = new ObservableCollection<TopProductViewModel>();
            XepHangKhachHang = new ObservableCollection<CustomerRankingViewModel>();
            DichVuNoiBat = new ObservableCollection<FeaturedServiceViewModel>();
            ThongBaoHeThong = new ObservableCollection<NotificationModel>();

            // Khởi tạo các command
            RefreshCommand = new RelayCommand(() => LoadData());
            LogoutCommand = new RelayCommand(Logout);
            ViewProductDetailCommand = new RelayCommand<TopProductViewModel>(ViewProductDetail);
            ViewCustomerDetailCommand = new RelayCommand<CustomerRankingViewModel>(ViewCustomerDetail);
            ViewServiceDetailCommand = new RelayCommand<FeaturedServiceViewModel>(ViewServiceDetail);

            // Đăng ký nhận thông báo khi dữ liệu thay đổi
            WeakReferenceMessenger.Default.Register<InvoiceChangedMessage>(this);
            WeakReferenceMessenger.Default.Register<CustomerChangedMessage>(this);

            // Chỉ load dữ liệu nếu có UserId hợp lệ
            if (UserId > 0)
            {
                LoadData();
            }
        }

        #endregion

        #region ====== Data Loading Methods ======

        /// <summary>
        /// Tải toàn bộ dữ liệu tổng quan cho nhân viên.
        /// </summary>
        public void LoadData()
        {
            IsLoading = true;
            try
            {
                LoadThongKeCaNhan();
                LoadTopSanPham();
                LoadXepHangKhachHang();
                LoadDichVuNoiBat();
                LoadThongBaoHeThong();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi tải dữ liệu: {ex.Message}");
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Tải thống kê cá nhân: hóa đơn, doanh thu, sản phẩm bán, khách hàng mới.
        /// </summary>
        private void LoadThongKeCaNhan()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"Loading dữ liệu cho nhân viên ID: {UserId}");

                using (var db = new QuanLiLinhKienContext())
                {
                    DateTime homNay = DateTime.Today;
                    DateTime homMai = homNay.AddDays(1);
                    DateTime ngayBatDau = homNay.AddDays(-30);

                    // Số hóa đơn hôm nay
                    HoaDonHomNay = db.HoaDons
                        .Count(h => h.NgayLapHoaDon >= homNay && h.NgayLapHoaDon < homMai && h.MaNhanVien == UserId);

                    // Doanh thu cá nhân 30 ngày gần nhất
                    DoanhThuCaNhan = db.HoaDons
                        .Where(h => h.NgayLapHoaDon >= ngayBatDau && h.MaNhanVien == UserId)
                        .Sum(h => h.TongTien) ?? 0;

                    // Tổng số sản phẩm đã bán 30 ngày gần nhất
                    SanPhamDaBan = db.HoaDons
                        .Where(h => h.NgayLapHoaDon >= ngayBatDau && h.MaNhanVien == UserId)
                        .Join(db.ChiTietHoaDons, h => h.MaHoaDon, ct => ct.MaHoaDon, (h, ct) => ct.SoLuong)
                        .Sum();

                    // Số khách hàng mới (có hóa đơn đầu tiên trong 30 ngày qua)
                    KhachHangMoi = db.HoaDons
                        .Where(h => h.NgayLapHoaDon >= ngayBatDau && h.MaKhachHang.HasValue)
                        .GroupBy(h => h.MaKhachHang)
                        .Where(g => g.Min(h => h.NgayLapHoaDon) >= ngayBatDau)
                        .Count();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi tải thông kê cá nhân: {ex.Message}");
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tải top 3 sản phẩm bán chạy nhất của nhân viên trong 30 ngày gần nhất.
        /// </summary>
        private void LoadTopSanPham()
        {
            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    DateTime ngayBatDau = DateTime.Today.AddDays(-30);

                    var topProducts = db.HoaDons
                        .Where(h => h.NgayLapHoaDon >= ngayBatDau && h.MaNhanVien == UserId)
                        .Join(db.ChiTietHoaDons, h => h.MaHoaDon, ct => ct.MaHoaDon, (h, ct) => new { ct.MaSanPham, ct.SoLuong })
                        .Join(db.SanPhams, x => x.MaSanPham, sp => sp.MaSanPham, (x, sp) => new { sp.MaSanPham, sp.TenSanPham, x.SoLuong })
                        .GroupBy(x => new { x.MaSanPham, x.TenSanPham })
                        .Select(g => new TopProductViewModel
                        {
                            MaSanPham = g.Key.MaSanPham,
                            TenSanPham = g.Key.TenSanPham,
                            SoLuongBan = g.Sum(x => x.SoLuong)
                        })
                        .OrderByDescending(p => p.SoLuongBan)
                        .Take(3)
                        .ToList();

                    TopSanPhamBanChay.Clear();
                    foreach (var product in topProducts)
                    {
                        TopSanPhamBanChay.Add(product);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi tải top sản phẩm: {ex.Message}");
            }
        }

        /// <summary>
        /// Tải top 5 khách hàng có doanh số cao nhất trong 30 ngày gần nhất.
        /// </summary>
        private void LoadXepHangKhachHang()
        {
            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    DateTime ngayBatDau = DateTime.Today.AddDays(-30);

                    var topCustomers = db.HoaDons
                        .Where(h => h.NgayLapHoaDon >= ngayBatDau && h.MaKhachHang.HasValue)
                        .Join(db.KhachHangs, h => h.MaKhachHang, kh => kh.MaKhachHang, (h, kh) => new { h.TongTien, kh.HoTenKhachHang, kh.MaKhachHang })
                        .GroupBy(x => new { x.MaKhachHang, x.HoTenKhachHang })
                        .Select(g => new CustomerRankingViewModel
                        {
                            MaKhachHang = g.Key.MaKhachHang,
                            TenKhachHang = g.Key.HoTenKhachHang ?? "Khách hàng ẩn danh",
                            TongDoanhSo = g.Sum(x => x.TongTien) ?? 0
                        })
                        .OrderByDescending(c => c.TongDoanhSo)
                        .Take(5)
                        .ToList();

                    XepHangKhachHang.Clear();
                    foreach (var customer in topCustomers)
                    {
                        XepHangKhachHang.Add(customer);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi tải xếp hạng khách hàng: {ex.Message}");
            }
        }

        /// <summary>
        /// Tải danh sách dịch vụ nổi bật - LẤY DỮ LIỆU THẬT từ database.
        /// Tính theo số lượng dịch vụ được sử dụng nhiều nhất trong 30 ngày gần nhất.
        /// </summary>
        private void LoadDichVuNoiBat()
        {
            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    DateTime ngayBatDau = DateTime.Today.AddDays(-30);

                    // Lấy top 3 dịch vụ được sử dụng nhiều nhất
                    var topServices = db.HoaDons
                        .Where(h => h.NgayLapHoaDon >= ngayBatDau && (h.IsDeleted == null || h.IsDeleted == false))
                        .Join(db.ChiTietHoaDon_DichVus, h => h.MaHoaDon, ct => ct.MaHoaDon, (h, ct) => new { ct.MaDichVu, ct.SoLuong, ct.DonGia })
                        .Join(db.DichVus, x => x.MaDichVu, dv => dv.MaDichVu, (x, dv) => new {
                            dv.MaDichVu,
                            dv.TenDichVu,
                            dv.MoTa,
                            x.SoLuong,
                            GiaDichVu = x.DonGia ?? dv.DonGia ?? 0
                        })
                        .Where(x => x.TenDichVu != null)
                        .GroupBy(x => new { x.MaDichVu, x.TenDichVu, x.MoTa, x.GiaDichVu })
                        .Select(g => new FeaturedServiceViewModel
                        {
                            MaDichVu = g.Key.MaDichVu,
                            TenDichVu = g.Key.TenDichVu ?? "Dịch vụ không xác định",
                            GiaDichVu = g.Key.GiaDichVu,
                            MoTa = g.Key.MoTa ?? "Không có mô tả",
                            SoLuongSuDung = g.Sum(x => x.SoLuong ?? 0) // ✅ Sửa: thêm ?? 0 để xử lý nullable
                        })
                        .OrderByDescending(s => s.SoLuongSuDung)
                        .Take(3)
                        .ToList();

                    DichVuNoiBat.Clear();

                    // Nếu có dữ liệu thực tế thì dùng, không thì dùng dữ liệu mẫu
                    if (topServices.Any())
                    {
                        foreach (var service in topServices)
                        {
                            DichVuNoiBat.Add(service);
                        }
                    }
                    else
                    {
                        // Nếu không có dữ liệu thực tế, lấy 3 dịch vụ có giá cao nhất
                        var fallbackServices = db.DichVus
                            .Where(dv => (dv.IsDeleted == null || dv.IsDeleted == false) && dv.TenDichVu != null)
                            .OrderByDescending(dv => dv.DonGia)
                            .Take(3)
                            .Select(dv => new FeaturedServiceViewModel
                            {
                                MaDichVu = dv.MaDichVu,
                                TenDichVu = dv.TenDichVu ?? "Dịch vụ không xác định",
                                GiaDichVu = dv.DonGia ?? 0,
                                MoTa = dv.MoTa ?? "Không có mô tả",
                                SoLuongSuDung = 0
                            })
                            .ToList();

                        foreach (var service in fallbackServices)
                        {
                            DichVuNoiBat.Add(service);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi tải dịch vụ nổi bật: {ex.Message}");

                // Tạo dữ liệu mẫu nếu có lỗi
                DichVuNoiBat.Clear();
                DichVuNoiBat.Add(new FeaturedServiceViewModel
                {
                    MaDichVu = 0,
                    TenDichVu = "Không có dữ liệu",
                    GiaDichVu = 0,
                    MoTa = "Chưa có dịch vụ nào được sử dụng"
                });
            }
        }

        /// <summary>
        /// Tải các thông báo hệ thống: cảnh báo tồn kho thấp, khuyến mãi - LẤY DỮ LIỆU THẬT.
        /// </summary>
        private void LoadThongBaoHeThong()
        {
            try
            {
                ThongBaoHeThong.Clear();

                using (var db = new QuanLiLinhKienContext())
                {
                    // 1. Cảnh báo tồn kho thấp
                    const int NGUONG_TON_KHO_THAP = 5;
                    var sanPhamTonKhoThap = db.Khos
                        .Join(db.SanPhams, k => k.MaSanPham, sp => sp.MaSanPham, (k, sp) => new { Kho = k, SanPham = sp })
                        .Where(x => x.Kho.TonKho <= NGUONG_TON_KHO_THAP &&
                               (x.SanPham.IsDeleted == null || x.SanPham.IsDeleted == false) &&
                               (x.Kho.IsDeleted == null || x.Kho.IsDeleted == false))
                        .Take(10) // Lấy tối đa 10 sản phẩm
                        .ToList();

                    if (sanPhamTonKhoThap.Any())
                    {
                        // Chia nhỏ thành các thông báo để dễ đọc
                        var batches = sanPhamTonKhoThap
                            .Select((item, index) => new { item, index })
                            .GroupBy(x => x.index / 3) // Mỗi thông báo chứa tối đa 3 sản phẩm
                            .ToList();

                        foreach (var batch in batches)
                        {
                            var danhSachSanPham = string.Join(", ",
                                batch.Select(x => $"{x.item.SanPham.TenSanPham} (còn {x.item.Kho.TonKho})"));

                            ThongBaoHeThong.Add(new NotificationModel
                            {
                                Title = $"Cảnh báo tồn kho thấp ({batch.Count()} sản phẩm)",
                                Message = $"Các sản phẩm sau cần nhập thêm: {danhSachSanPham}",
                                CreatedAt = DateTime.Now,
                                LoaiThongBao = "CanhBao",
                                BieuTuong = "AlertCircleOutline"
                            });
                        }
                    }

                    // 2. Thông báo khuyến mãi đang diễn ra - LẤY DỮ LIỆU THẬT (CẢI TIẾN)
                    var homNay = DateOnly.FromDateTime(DateTime.Now);
                    System.Diagnostics.Debug.WriteLine($"Ngày hiện tại: {homNay}");
                    
                    // Lấy tất cả khuyến mãi để debug
                    var tatCaKhuyenMai = db.KhuyenMais
                        .Where(km => (km.IsDeleted == null || km.IsDeleted == false))
                        .ToList();
                    
                    System.Diagnostics.Debug.WriteLine($"Tổng số khuyến mãi trong DB: {tatCaKhuyenMai.Count}");
                    
                    foreach (var km in tatCaKhuyenMai)
                    {
                        System.Diagnostics.Debug.WriteLine($"Khuyến mãi: {km.TenKhuyenMai}, Từ: {km.NgayBatDau}, Đến: {km.NgayKetThuc}");
                    }

                    // Lọc khuyến mãi đang áp dụng với điều kiện lỏng hơn
                    var khuyenMaiHienTai = db.KhuyenMais
                        .Where(km => (km.IsDeleted == null || km.IsDeleted == false) &&
                                    !string.IsNullOrEmpty(km.TenKhuyenMai))
                        .ToList()
                        .Where(km => {
                            // Kiểm tra ngày trong code thay vì SQL để debug dễ hơn
                            bool trongThoiGian = (!km.NgayBatDau.HasValue || km.NgayBatDau.Value <= homNay) &&
                                               (!km.NgayKetThuc.HasValue || km.NgayKetThuc.Value >= homNay);
                            
                            System.Diagnostics.Debug.WriteLine($"Khuyến mãi {km.TenKhuyenMai}: Trong thời gian = {trongThoiGian}");
                            return trongThoiGian;
                        })
                        .OrderByDescending(km => km.PhanTraGiam)
                        .Take(5)
                        .ToList();

                    System.Diagnostics.Debug.WriteLine($"Số khuyến mãi hiện tại: {khuyenMaiHienTai.Count}");

                    // Nếu không có khuyến mãi hiện tại, lấy tất cả khuyến mãi để hiển thị
                    if (!khuyenMaiHienTai.Any())
                    {
                        khuyenMaiHienTai = db.KhuyenMais
                            .Where(km => (km.IsDeleted == null || km.IsDeleted == false) &&
                                        !string.IsNullOrEmpty(km.TenKhuyenMai))
                            .OrderByDescending(km => km.NgayBatDau)
                            .Take(3)
                            .ToList();
                        
                        System.Diagnostics.Debug.WriteLine($"Lấy khuyến mãi gần đây: {khuyenMaiHienTai.Count}");
                    }

                    foreach (var khuyenMai in khuyenMaiHienTai)
                    {
                        string phanTramGiam = khuyenMai.PhanTraGiam.HasValue ?
                            $" (giảm {khuyenMai.PhanTraGiam.Value:0.##}%)" : "";

                        // Xác định trạng thái khuyến mãi
                        string trangThai = "";
                        if (khuyenMai.NgayBatDau.HasValue && khuyenMai.NgayKetThuc.HasValue)
                        {
                            if (khuyenMai.NgayBatDau.Value > homNay)
                                trangThai = " (Sắp áp dụng)";
                            else if (khuyenMai.NgayKetThuc.Value < homNay)
                                trangThai = " (Đã hết hạn)";
                            else
                                trangThai = " (Đang áp dụng)";
                        }

                        string ngayApDung = "";
                        if (khuyenMai.NgayBatDau.HasValue && khuyenMai.NgayKetThuc.HasValue)
                        {
                            ngayApDung = $"Từ {khuyenMai.NgayBatDau:dd/MM/yyyy} đến {khuyenMai.NgayKetThuc:dd/MM/yyyy}";
                        }

                        ThongBaoHeThong.Add(new NotificationModel
                        {
                            Title = $"Khuyến mãi: {khuyenMai.TenKhuyenMai}{phanTramGiam}{trangThai}",
                            Message = $"{khuyenMai.MoTa ?? "Không có mô tả"}. {ngayApDung}",
                            CreatedAt = DateTime.Now,
                            LoaiThongBao = "KhuyenMai",
                            BieuTuong = "Sale"
                        });
                    }

                    // Nếu vẫn không có dữ liệu, tạo thông báo mặc định
                    if (!khuyenMaiHienTai.Any())
                    {
                        ThongBaoHeThong.Add(new NotificationModel
                        {
                            Title = "Chưa có khuyến mãi",
                            Message = "Hiện tại chưa có chương trình khuyến mãi nào. Hãy liên hệ quản lý để biết thêm chi tiết.",
                            CreatedAt = DateTime.Now,
                            LoaiThongBao = "KhuyenMai",
                            BieuTuong = "Information"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi tải thông báo hệ thống: {ex.Message}");

                // Thêm thông báo lỗi
                ThongBaoHeThong.Add(new NotificationModel
                {
                    Title = "Lỗi khi tải thông báo",
                    Message = "Không thể tải được thông báo hệ thống. Vui lòng thử lại sau.",
                    CreatedAt = DateTime.Now,
                    LoaiThongBao = "CanhBao",
                    BieuTuong = "AlertCircle"
                });
            }
        }

        #endregion

        #region ====== Command Handlers ======

        /// <summary>
        /// Xem chi tiết sản phẩm được chọn.
        /// </summary>
        private void ViewProductDetail(TopProductViewModel product)
        {
            if (product == null) return;

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var sanPham = db.SanPhams
                        .Include(sp => sp.MaLoaiSanPhamNavigation)
                        .FirstOrDefault(sp => sp.MaSanPham == product.MaSanPham);

                    if (sanPham != null)
                    {
                        string thongTin = $"Chi tiết sản phẩm:\n\n" +
                                        $"Mã sản phẩm: {product.MaSanPham}\n" +
                                        $"Tên sản phẩm: {product.TenSanPham}\n" +
                                        $"Loại sản phẩm: {sanPham.MaLoaiSanPhamNavigation?.TenLoaiSanPham ?? "Không xác định"}\n" +
                                        $"Giá bán: {sanPham.GiaBan:N0} đ\n" +
                                        $"Số lượng đã bán: {product.SoLuongBan}\n" +
                                        $"Mô tả: {sanPham.MoTa ?? "Không có mô tả"}\n\n" +
                                        $"Đây là sản phẩm bán chạy trong top 3 của bạn!";

                        MessageBox.Show(thongTin, "Chi tiết sản phẩm", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show($"Không tìm thấy thông tin sản phẩm: {product.TenSanPham}",
                            "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xem chi tiết sản phẩm: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Xem chi tiết khách hàng được chọn.
        /// </summary>
        private void ViewCustomerDetail(CustomerRankingViewModel customer)
        {
            if (customer == null) return;

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var khachHang = db.KhachHangs
                        .Include(kh => kh.MaLoaiKhachHangNavigation)
                        .FirstOrDefault(kh => kh.MaKhachHang == customer.MaKhachHang);

                    if (khachHang != null)
                    {
                        string thongTin = $"Chi tiết khách hàng:\n\n" +
                                        $"Mã khách hàng: {customer.MaKhachHang}\n" +
                                        $"Tên khách hàng: {customer.TenKhachHang}\n" +
                                        $"Loại khách hàng: {khachHang.MaLoaiKhachHangNavigation?.TenLoaiKhachHang ?? "Không xác định"}\n" +
                                        $"Số điện thoại: {khachHang.SoDienThoai ?? "Không có"}\n" +
                                        $"Email: {khachHang.Email ?? "Không có"}\n" +
                                        $"Địa chỉ: {khachHang.DiaChi ?? "Không có"}\n" +
                                        $"Số lần mua: {khachHang.SoLanMua ?? 0}\n" +
                                        $"Tổng doanh số: {customer.TongDoanhSo:N0} đ\n\n" +
                                        $"Đây là khách hàng VIP có doanh số cao!";

                        MessageBox.Show(thongTin, "Chi tiết khách hàng", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show($"Không tìm thấy thông tin khách hàng: {customer.TenKhachHang}",
                            "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xem chi tiết khách hàng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Xem chi tiết dịch vụ được chọn.
        /// </summary>
        private void ViewServiceDetail(FeaturedServiceViewModel service)
        {
            if (service == null) return;

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var dichVu = db.DichVus
                        .Include(dv => dv.MaLoaiDichVuNavigation)
                        .FirstOrDefault(dv => dv.MaDichVu == service.MaDichVu);

                    if (dichVu != null)
                    {
                        string thongTin = $"Chi tiết dịch vụ:\n\n" +
                                        $"Mã dịch vụ: {service.MaDichVu}\n" +
                                        $"Tên dịch vụ: {service.TenDichVu}\n" +
                                        $"Loại dịch vụ: {dichVu.MaLoaiDichVuNavigation?.TenLoaiDichVu ?? "Không xác định"}\n" +
                                        $"Giá dịch vụ: {service.GiaDichVu:N0} đ\n" +
                                        $"Mô tả: {service.MoTa}\n";

                        if (service.SoLuongSuDung > 0)
                        {
                            thongTin += $"Số lần sử dụng: {service.SoLuongSuDung}\n";
                        }

                        thongTin += "\nDịch vụ nổi bật được khách hàng ưa chuộng!";

                        MessageBox.Show(thongTin, "Chi tiết dịch vụ", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show($"Không tìm thấy thông tin dịch vụ: {service.TenDichVu}",
                            "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xem chi tiết dịch vụ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region ====== Messenger Handlers ======

        /// <summary>
        /// Xử lý khi nhận được thông báo hóa đơn thay đổi.
        /// </summary>
        public void Receive(InvoiceChangedMessage message)
        {
            System.Diagnostics.Debug.WriteLine($"TongQuanNhanVienViewModel: Nhận thông báo InvoiceChangedMessage - MaHoaDon: {message.Value}");

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var hoaDon = db.HoaDons.FirstOrDefault(h => h.MaHoaDon == message.Value);
                    if (hoaDon != null && hoaDon.MaNhanVien == UserId)
                    {
                        Application.Current.Dispatcher.InvokeAsync(() => LoadData());
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi xử lý thông báo hóa đơn: {ex.Message}");
            }
        }

        /// <summary>
        /// Xử lý khi nhận được thông báo khách hàng thay đổi.
        /// </summary>
        public void Receive(CustomerChangedMessage message)
        {
            System.Diagnostics.Debug.WriteLine($"TongQuanNhanVienViewModel: Nhận thông báo CustomerChangedMessage - Action: {message.Value}");
            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                LoadThongKeCaNhan();
                LoadXepHangKhachHang();
            });
        }

        #endregion

        #region ====== Logout & Cleanup ======

        /// <summary>
        /// Đăng xuất khỏi hệ thống, khởi động lại ứng dụng.
        /// </summary>
        private void Logout()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("Bắt đầu đăng xuất...");

                var result = MessageBox.Show("Bạn có chắc chắn muốn đăng xuất không?",
                    "Xác nhận đăng xuất", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // Xóa thông tin đăng nhập hiện tại
                    CurrentUser.UserName = "";
                    CurrentUser.UserId = null;
                    CurrentUser.UserRole = "";

                    // Hủy đăng ký nhận thông báo
                    Cleanup();

                    // Khởi động lại ứng dụng
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        var startInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName,
                            UseShellExecute = true
                        };
                        System.Diagnostics.Process.Start(startInfo);
                        Application.Current.Shutdown();
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi đăng xuất: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                System.Diagnostics.Debug.WriteLine($"Lỗi đăng xuất: {ex.Message}");
            }
        }

        /// <summary>
        /// Hủy đăng ký nhận thông báo khi ViewModel bị dispose.
        /// </summary>
        public void Cleanup()
        {
            WeakReferenceMessenger.Default.Unregister<InvoiceChangedMessage>(this);
            WeakReferenceMessenger.Default.Unregister<CustomerChangedMessage>(this);
        }

        #endregion
    }

    #region ====== Supporting ViewModels ======

    /// <summary>
    /// ViewModel cho xếp hạng khách hàng.
    /// </summary>
    public class CustomerRankingViewModel
    {
        public int MaKhachHang { get; set; }
        public string TenKhachHang { get; set; } = string.Empty;
        public decimal TongDoanhSo { get; set; }
    }

    /// <summary>
    /// ViewModel cho dịch vụ nổi bật.
    /// </summary>
    public class FeaturedServiceViewModel
    {
        public int MaDichVu { get; set; }
        public string TenDichVu { get; set; } = string.Empty;
        public decimal GiaDichVu { get; set; }
        public string MoTa { get; set; } = string.Empty;
        /// <summary>
        /// Số lần dịch vụ được sử dụng (để xếp hạng)
        /// </summary>
        public int SoLuongSuDung { get; set; }
    }

    #endregion
}
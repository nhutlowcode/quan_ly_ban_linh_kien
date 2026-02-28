using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using QuanLiBanLinhKien.Models;
using QuanLiBanLinhKien.CustomModels;
using CommunityToolkit.Mvvm.Messaging;
using QuanLiBanLinhKien.ViewModel.Messages;
using ClosedXML.Excel;
using System.IO;
using System.Diagnostics;
using Microsoft.Win32;
using System.Drawing;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel quản lý danh sách hóa đơn, chi tiết hóa đơn, tìm kiếm, lọc, phân trang, thống kê và xuất báo cáo.
    /// </summary>
    public class HoaDonViewModel : BaseViewModel, IRecipient<InvoiceChangedMessage>
    {
        #region Danh sách hóa đơn & Chi tiết hóa đơn

        // Danh sách hóa đơn hiển thị trên UI (sau khi phân trang)
        private ObservableCollection<HoaDon> _hoaDonList;
        public ObservableCollection<HoaDon> HoaDonList
        {
            get => _hoaDonList;
            set => SetProperty(ref _hoaDonList, value);
        }

        // Hóa đơn được chọn trên UI
        private HoaDon _selectedHoaDon;
        public HoaDon SelectedHoaDon
        {
            get => _selectedHoaDon;
            set
            {
                if (SetProperty(ref _selectedHoaDon, value))
                {
                    LoadChiTietHoaDon();
                    OnPropertyChanged(nameof(ChiTietList));
                    OnPropertyChanged(nameof(HasSelectedHoaDon));
                    OnPropertyChanged(nameof(SelectedCustomerName));
                }
            }
        }

        // Danh sách chi tiết hóa đơn (sản phẩm/dịch vụ) của hóa đơn được chọn
        private ObservableCollection<ChiTietHienThi> _chiTietList = new();
        public ObservableCollection<ChiTietHienThi> ChiTietList
        {
            get => _chiTietList;
            set => SetProperty(ref _chiTietList, value);
        }

        #endregion

        #region Tìm kiếm, lọc, phân trang

        // Từ khóa tìm kiếm
        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set => SetProperty(ref _searchText, value);
        }

        // Khoảng ngày lọc hóa đơn
        private DateTime? _fromDate;
        public DateTime? FromDate
        {
            get => _fromDate;
            set => SetProperty(ref _fromDate, value);
        }

        private DateTime? _toDate;
        public DateTime? ToDate
        {
            get => _toDate;
            set => SetProperty(ref _toDate, value);
        }

        // Lọc theo trạng thái hóa đơn
        private string _selectedStatus = "Tất cả";
        public string SelectedStatus
        {
            get => _selectedStatus;
            set => SetProperty(ref _selectedStatus, value);
        }

        // Danh sách trạng thái hóa đơn để chọn lọc
        public List<string> StatusOptions { get; } = new List<string>
        {
            "Tất cả",
            "Đã thanh toán",
            "Chờ thanh toán",
            "Đã hủy"
        };

        // Danh sách hóa đơn đầy đủ (trước khi phân trang)
        private ObservableCollection<HoaDon> _allHoaDon;
        // Số hóa đơn mỗi trang
        private int _pageSize = 10;
        // Trang hiện tại
        private int _currentPage = 1;
        public int CurrentPage
        {
            get => _currentPage;
            set
            {
                if (SetProperty(ref _currentPage, value))
                {
                    ApplyPaging();
                }
            }
        }
        // Tổng số trang
        private int _totalPage;
        public int TotalPage
        {
            get => _totalPage;
            set => SetProperty(ref _totalPage, value);
        }

        #endregion

        #region Thống kê

        // Tổng số hóa đơn
        private int _totalInvoices;
        public int TotalInvoices
        {
            get => _totalInvoices;
            set => SetProperty(ref _totalInvoices, value);
        }

        // Tổng doanh thu
        private decimal _totalRevenue;
        public decimal TotalRevenue
        {
            get => _totalRevenue;
            set => SetProperty(ref _totalRevenue, value);
        }

        // Số lượng khách hàng duy nhất
        private int _totalCustomers;
        public int TotalCustomers
        {
            get => _totalCustomers;
            set => SetProperty(ref _totalCustomers, value);
        }

        // Tổng số sản phẩm đã bán
        private int _totalProductsSold;
        public int TotalProductsSold
        {
            get => _totalProductsSold;
            set => SetProperty(ref _totalProductsSold, value);
        }

        #endregion

        #region Các thuộc tính hỗ trợ UI

        // Có hóa đơn được chọn không
        public bool HasSelectedHoaDon => SelectedHoaDon != null;

        // Tên khách hàng của hóa đơn được chọn (nếu không có thì trả về "Khách lẻ")
        public string SelectedCustomerName
        {
            get
            {
                if (SelectedHoaDon == null)
                    return "Khách lẻ";
                if (SelectedHoaDon.MaKhachHangNavigation == null)
                    return "Khách lẻ";
                if (string.IsNullOrWhiteSpace(SelectedHoaDon.MaKhachHangNavigation.HoTenKhachHang))
                    return "Khách lẻ";
                return SelectedHoaDon.MaKhachHangNavigation.HoTenKhachHang;
            }
        }

        #endregion

        #region Command

        // Lệnh tìm kiếm hóa đơn
        public ICommand SearchCommand { get; }
        // Lệnh in hóa đơn
        public ICommand PrintHoaDonCommand { get; }
        // Lệnh làm mới và xóa bộ lọc
        public ICommand RefreshCommand { get; }
        // Lệnh xuất Excel
        public ICommand ExportExcelCommand { get; }
        // Lệnh xóa ngày lọc
        public ICommand ClearFromDateCommand { get; }
        public ICommand ClearToDateCommand { get; }
        // Lệnh phân trang
        public ICommand NextPageCommand { get; }
        public ICommand PreviousPageCommand { get; }

        #endregion

        #region Khởi tạo

        /// <summary>
        /// Khởi tạo ViewModel, load dữ liệu, khởi tạo command, đăng ký nhận message.
        /// </summary>
        public HoaDonViewModel()
        {
            // Giá trị mặc định cho lọc ngày
            FromDate = DateTime.Now.AddDays(-30);
            ToDate = DateTime.Now;

            // Khởi tạo command
            RefreshCommand = new RelayCommand(RefreshAndResetFilters);
            SearchCommand = new RelayCommand(TimKiemHoaDon);
            PrintHoaDonCommand = new RelayCommand<HoaDon>(InHoaDon);
            ExportExcelCommand = new RelayCommand(XuatExcel);
            ClearFromDateCommand = new RelayCommand(() => FromDate = null);
            ClearToDateCommand = new RelayCommand(() => ToDate = null);
            NextPageCommand = new RelayCommand(NextPage, CanNextPage);
            PreviousPageCommand = new RelayCommand(PreviousPage, CanPreviousPage);

            // Load dữ liệu ban đầu
            LoadHoaDonList();
            LoadThongKe();

            // Đăng ký nhận message khi có hóa đơn mới/thay đổi
            WeakReferenceMessenger.Default.Register<InvoiceChangedMessage>(this);
        }

        #endregion

        #region Load dữ liệu & xử lý lọc, phân trang

        /// <summary>
        /// Load danh sách hóa đơn từ DB, áp dụng các bộ lọc, sắp xếp, phân trang.
        /// </summary>
        private void LoadHoaDonList()
        {
            try
            {
                using var db = new QuanLiLinhKienContext();

                // Lấy tất cả hóa đơn chưa bị xóa, bao gồm navigation property cần thiết
                var allInvoices = db.HoaDons
                    .Include(hd => hd.MaKhachHangNavigation)
                    .Include(hd => hd.MaNhanVienNavigation)
                    .Include(hd => hd.MaKhuyenMaiNavigation)
                    .Where(hd => hd.IsDeleted == false || hd.IsDeleted == null)
                    .ToList();

                var resultList = allInvoices;

                // Lọc theo từ khóa tìm kiếm
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    string searchTermLower = SearchText.ToLower();
                    bool searchingForKhachLe = searchTermLower.Contains("khách lẻ") || searchTermLower.Contains("khach le");

                    resultList = resultList.Where(hd =>
                        hd.MaHoaDon.ToString().Contains(searchTermLower) ||
                        (hd.MaKhachHangNavigation?.HoTenKhachHang?.ToLower().Contains(searchTermLower) ?? false) ||
                        (hd.MaNhanVienNavigation?.HoTenNhanVien?.ToLower().Contains(searchTermLower) ?? false) ||
                        (hd.MaKhachHangNavigation?.SoDienThoai?.ToLower().Contains(searchTermLower) ?? false) ||
                        (searchingForKhachLe && hd.MaKhachHangNavigation == null)
                    ).ToList();
                }

                // Lọc theo ngày
                if (FromDate.HasValue)
                {
                    var fromDateValue = FromDate.Value.Date;
                    resultList = resultList.Where(hd => hd.NgayLapHoaDon >= fromDateValue).ToList();
                }
                if (ToDate.HasValue)
                {
                    var toDateValue = ToDate.Value.Date.AddDays(1).AddSeconds(-1);
                    resultList = resultList.Where(hd => hd.NgayLapHoaDon <= toDateValue).ToList();
                }

                // Lọc theo trạng thái
                if (SelectedStatus != "Tất cả")
                {
                    resultList = resultList.Where(hd => hd.TrangThai == SelectedStatus).ToList();
                }

                // Sắp xếp theo ngày lập hóa đơn giảm dần
                _allHoaDon = new ObservableCollection<HoaDon>(
                    resultList.OrderByDescending(hd => hd.NgayLapHoaDon)
                );

                // Tính tổng số trang
                TotalPage = (_allHoaDon.Count + _pageSize - 1) / _pageSize;

                // Đảm bảo trang hiện tại hợp lệ
                if (CurrentPage > TotalPage && TotalPage > 0)
                    CurrentPage = TotalPage;
                else if (CurrentPage < 1)
                    CurrentPage = 1;

                // Áp dụng phân trang
                ApplyPaging();

                // Cập nhật thống kê
                LoadThongKe();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu hóa đơn: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Làm mới dữ liệu và xóa các bộ lọc tìm kiếm.
        /// </summary>
        private void RefreshAndResetFilters()
        {
            SearchText = "";
            FromDate = null;
            ToDate = null;
            SelectedStatus = "Tất cả";
            LoadHoaDonList();
        }

        /// <summary>
        /// Load chi tiết hóa đơn (sản phẩm, dịch vụ) cho hóa đơn được chọn.
        /// </summary>
        private void LoadChiTietHoaDon()
        {
            if (SelectedHoaDon == null)
            {
                ChiTietList = new ObservableCollection<ChiTietHienThi>();
                return;
            }

            using var db = new QuanLiLinhKienContext();

            // Lấy chi tiết sản phẩm
            var chiTietSanPham = db.ChiTietHoaDons
                .Include(ct => ct.MaSanPhamNavigation)
                .Where(ct => ct.MaHoaDon == SelectedHoaDon.MaHoaDon && (ct.IsDeleted == false || ct.IsDeleted == null))
                .Select(ct => new ChiTietHienThi
                {
                    Ten = ct.MaSanPhamNavigation.TenSanPham,
                    SoLuong = ct.SoLuong,
                    DonGia = ct.GiaBan,
                    ThanhTien = ct.ThanhTien,
                    LoaiSanPham = ct.MaSanPhamNavigation.MaLoaiSanPhamNavigation.TenLoaiSanPham,
                    IsService = false
                })
                .ToList();

            // Lấy chi tiết dịch vụ
            var chiTietDichVu = db.ChiTietHoaDon_DichVus
                .Include(ct => ct.MaDichVuNavigation)
                .Where(ct => ct.MaHoaDon == SelectedHoaDon.MaHoaDon && (ct.IsDeleted == false || ct.IsDeleted == null))
                .Select(ct => new ChiTietHienThi
                {
                    Ten = ct.MaDichVuNavigation.TenDichVu,
                    SoLuong = ct.SoLuong ?? 0,
                    DonGia = ct.DonGia ?? 0,
                    ThanhTien = (ct.DonGia ?? 0) * (ct.SoLuong ?? 0),
                    LoaiSanPham = ct.MaDichVuNavigation.MaLoaiDichVuNavigation.TenLoaiDichVu,
                    IsService = true
                })
                .ToList();

            // Gộp lại
            var allChiTiet = new List<ChiTietHienThi>();
            allChiTiet.AddRange(chiTietSanPham);
            allChiTiet.AddRange(chiTietDichVu);

            ChiTietList = new ObservableCollection<ChiTietHienThi>(allChiTiet);
        }

        /// <summary>
        /// Tính toán các chỉ số thống kê (tổng hóa đơn, doanh thu, khách hàng, sản phẩm bán ra).
        /// </summary>
        private void LoadThongKe()
        {
            using var db = new QuanLiLinhKienContext();
            var query = db.HoaDons.Where(hd => hd.IsDeleted == false || hd.IsDeleted == null).AsQueryable();

            // Áp dụng cùng bộ lọc với danh sách hóa đơn
            if (FromDate.HasValue)
            {
                var fromDateValue = FromDate.Value.Date;
                query = query.Where(hd => hd.NgayLapHoaDon >= fromDateValue);
            }
            if (ToDate.HasValue)
            {
                var toDateValue = ToDate.Value.Date.AddDays(1).AddSeconds(-1);
                query = query.Where(hd => hd.NgayLapHoaDon <= toDateValue);
            }
            if (SelectedStatus != "Tất cả")
            {
                query = query.Where(hd => hd.TrangThai == SelectedStatus);
            }

            // Tính các chỉ số
            TotalInvoices = query.Count();
            TotalRevenue = query.Sum(hd => hd.TongTien ?? 0);
            TotalCustomers = query.Where(hd => hd.MaKhachHang != null).Select(hd => hd.MaKhachHang).Distinct().Count();

            // Tổng số sản phẩm đã bán
            var hoaDonIds = query.Select(hd => hd.MaHoaDon).ToList();
            TotalProductsSold = db.ChiTietHoaDons
                .Where(ct => hoaDonIds.Contains(ct.MaHoaDon))
                .Sum(ct => ct.SoLuong);

            // Cập nhật UI
            OnPropertyChanged(nameof(TotalInvoices));
            OnPropertyChanged(nameof(TotalRevenue));
            OnPropertyChanged(nameof(TotalCustomers));
            OnPropertyChanged(nameof(TotalProductsSold));
        }

        /// <summary>
        /// Áp dụng phân trang cho danh sách hóa đơn.
        /// </summary>
        private void ApplyPaging()
        {
            if (_allHoaDon == null || _allHoaDon.Count == 0)
            {
                HoaDonList = new ObservableCollection<HoaDon>();
                return;
            }

            var pagedList = _allHoaDon
                .Skip((CurrentPage - 1) * _pageSize)
                .Take(_pageSize)
                .ToList();

            HoaDonList = new ObservableCollection<HoaDon>(pagedList);
        }

        #endregion

        #region Phân trang

        private void NextPage()
        {
            if (CurrentPage < TotalPage)
                CurrentPage++;
        }

        private bool CanNextPage()
        {
            return CurrentPage < TotalPage;
        }

        private void PreviousPage()
        {
            if (CurrentPage > 1)
                CurrentPage--;
        }

        private bool CanPreviousPage()
        {
            return CurrentPage > 1;
        }

        #endregion

        #region Tìm kiếm, in, xuất Excel

        /// <summary>
        /// Tìm kiếm hóa đơn theo các bộ lọc hiện tại.
        /// </summary>
        private void TimKiemHoaDon()
        {
            LoadHoaDonList();
        }

        private void InHoaDon(HoaDon hoaDon)
        {
            if (hoaDon == null) return;

            try
            {
                // Tính lại tổng thành tiền gốc từ chi tiết hóa đơn
                decimal tongTienGoc = 0;
                using (var db = new QuanLiLinhKienContext())
                {
                    tongTienGoc =
                        db.ChiTietHoaDons.Where(ct => ct.MaHoaDon == hoaDon.MaHoaDon && (ct.IsDeleted == false || ct.IsDeleted == null)).Sum(ct => ct.ThanhTien)
                        + db.ChiTietHoaDon_DichVus.Where(ct => ct.MaHoaDon == hoaDon.MaHoaDon && (ct.IsDeleted == false || ct.IsDeleted == null)).Sum(ct => (ct.DonGia ?? 0) * (ct.SoLuong ?? 0));
                }

                // Tính lại khuyến mãi nếu có
                decimal khuyenMai = 0;
                if (hoaDon.MaKhuyenMai.HasValue)
                {
                    using (var db = new QuanLiLinhKienContext())
                    {
                        var km = db.KhuyenMais.FirstOrDefault(x => x.MaKhuyenMai == hoaDon.MaKhuyenMai);
                        if (km != null && km.PhanTraGiam.HasValue)
                        {
                            khuyenMai = Math.Round(tongTienGoc * (decimal)km.PhanTraGiam.Value / 100m, 0);
                        }
                    }
                }

                decimal thanhToanThucTe = tongTienGoc - khuyenMai; // Tổng tiền sau giảm giá
                decimal khachDua = hoaDon.KhachDua ?? thanhToanThucTe;
                decimal tienThoiLai = khachDua - thanhToanThucTe;

                // Không cho tiền thối lại âm
                tienThoiLai = Math.Max(0, tienThoiLai);

                var chiTietHoaDonVM = new XemTruocHoaDonViewModel
                {
                    MaHoaDon = hoaDon.MaHoaDon,
                    NgayLap = hoaDon.NgayLapHoaDon,
                    TenKhachHang = hoaDon.GetDisplayCustomerName(),
                    SdtKhachHang = hoaDon.MaKhachHangNavigation?.SoDienThoai ?? "",
                    NguoiLap = hoaDon.MaNhanVienNavigation?.HoTenNhanVien ?? "",
                    TongTien = tongTienGoc,
                    KhuyenMai = khuyenMai,
                    KhachDua = khachDua,
                    TienThoiLai = tienThoiLai,
                    MaKhachHang = hoaDon.MaKhachHang,
                    MaNhanVien = hoaDon.MaNhanVien,
                    MaKhuyenMai = hoaDon.MaKhuyenMai
                };
                chiTietHoaDonVM.SetChiTietHienThi(ChiTietList.ToList());

                var dialogWindow = new XemTruocHoaDon { DataContext = chiTietHoaDonVM };
                dialogWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi in hóa đơn: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Xuất báo cáo hóa đơn ra file Excel (gồm tổng quan, danh sách hóa đơn, chi tiết sản phẩm/dịch vụ).
        /// </summary>
        private void XuatExcel()
        {
            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Excel Files|*.xlsx",
                    DefaultExt = "xlsx",
                    FileName = $"BaoCaoHoaDon_{DateTime.Now:yyyyMMdd}"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    Mouse.OverrideCursor = Cursors.Wait;

                    using (var workbook = new XLWorkbook())
                    {
                        var sheetOverview = workbook.Worksheets.Add("Tổng quan");
                        var sheetInvoices = workbook.Worksheets.Add("Danh sách hóa đơn");
                        var sheetProducts = workbook.Worksheets.Add("Chi tiết sản phẩm");

                        TaoSheetTongQuanCX(sheetOverview);
                        TaoSheetDanhSachHoaDonCX(sheetInvoices);
                        TaoSheetChiTietSanPhamCX(sheetProducts);

                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    Mouse.OverrideCursor = null;

                    MessageBox.Show("Xuất báo cáo Excel thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Mở file sau khi xuất
                    Process.Start(new ProcessStartInfo(saveFileDialog.FileName) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                Mouse.OverrideCursor = null;
                MessageBox.Show($"Lỗi khi xuất Excel: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Tạo nội dung các sheet Excel

        /// <summary>
        /// Tạo sheet tổng quan cho báo cáo Excel.
        /// </summary>
        private void TaoSheetTongQuanCX(IXLWorksheet sheet)
        {
            // Tiêu đề
            sheet.Cell(1, 1).Value = "BÁO CÁO TỔNG QUAN HÓA ĐƠN";
            sheet.Range(1, 1, 1, 5).Merge();
            sheet.Cell(1, 1).Style
                .Font.SetBold(true)
                .Font.SetFontSize(16)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            // Thông tin thời gian
            sheet.Cell(3, 1).Value = "Thời gian báo cáo:";
            sheet.Cell(3, 2).Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

            string rangeThoiGian = "Tất cả";
            if (FromDate.HasValue && ToDate.HasValue)
                rangeThoiGian = $"Từ {FromDate.Value:dd/MM/yyyy} đến {ToDate.Value:dd/MM/yyyy}";
            else if (FromDate.HasValue)
                rangeThoiGian = $"Từ {FromDate.Value:dd/MM/yyyy}";
            else if (ToDate.HasValue)
                rangeThoiGian = $"Đến {ToDate.Value:dd/MM/yyyy}";

            sheet.Cell(4, 1).Value = "Khoảng thời gian:";
            sheet.Cell(4, 2).Value = rangeThoiGian;

            // Bảng thống kê
            sheet.Cell(6, 1).Value = "CHỈ SỐ THỐNG KÊ";
            sheet.Range(6, 1, 6, 5).Merge();
            sheet.Cell(6, 1).Style
                .Font.SetBold(true)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.LightBlue);

            // Header
            sheet.Cell(7, 1).Value = "Chỉ số";
            sheet.Cell(7, 2).Value = "Giá trị";
            sheet.Range(7, 1, 7, 2).Style
                .Font.SetBold(true)
                .Fill.SetBackgroundColor(XLColor.LightGray);

            // Dữ liệu
            var stats = new[]
            {
                new { Name = "Tổng số hóa đơn", Value = TotalInvoices.ToString("N0") },
                new { Name = "Tổng doanh thu", Value = TotalRevenue.ToString("N0") + " VNĐ" },
                new { Name = "Số lượng khách hàng", Value = TotalCustomers.ToString("N0") },
                new { Name = "Số lượng sản phẩm đã bán", Value = TotalProductsSold.ToString("N0") }
            };

            for (int i = 0; i < stats.Length; i++)
            {
                sheet.Cell(8 + i, 1).Value = stats[i].Name;
                sheet.Cell(8 + i, 2).Value = stats[i].Value;
            }

            // Định dạng bảng
            var tableRange = sheet.Range(7, 1, 7 + stats.Length, 2);
            tableRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            tableRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);

            // Độ rộng cột
            sheet.Column(1).Width = 30;
            sheet.Column(2).Width = 20;
        }

        /// <summary>
        /// Tạo sheet danh sách hóa đơn cho báo cáo Excel.
        /// </summary>
        private void TaoSheetDanhSachHoaDonCX(IXLWorksheet sheet)
        {
            sheet.Cell(1, 1).Value = "DANH SÁCH HÓA ĐƠN";
            sheet.Range(1, 1, 1, 8).Merge();
            sheet.Cell(1, 1).Style.Font.FontSize = 16;
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            var headers = new[] { "Mã HĐ", "Ngày lập", "Khách hàng", "SĐT", "Nhân viên", "Trạng thái", "Khuyến mãi", "Tổng tiền" };
            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cell(3, i + 1).Value = headers[i];
                sheet.Cell(3, i + 1).Style.Font.Bold = true;
                sheet.Cell(3, i + 1).Style.Fill.BackgroundColor = XLColor.FromArgb(230, 230, 230);
            }

            int row = 4;
            
            // ✅ SỬA: Dùng _allHoaDon thay vì HoaDonList để xuất tất cả hóa đơn đã lọc
            var hoaDonToExport = _allHoaDon ?? new ObservableCollection<HoaDon>();
            
            foreach (var hoaDon in hoaDonToExport)
            {
                sheet.Cell(row, 1).Value = hoaDon.MaHoaDon;
                sheet.Cell(row, 2).Value = hoaDon.NgayLapHoaDon.ToString("dd/MM/yyyy HH:mm");
                sheet.Cell(row, 3).Value = hoaDon.GetDisplayCustomerName();
                sheet.Cell(row, 4).Value = hoaDon.MaKhachHangNavigation?.SoDienThoai ?? "-";
                sheet.Cell(row, 5).Value = hoaDon.MaNhanVienNavigation?.HoTenNhanVien;
                sheet.Cell(row, 6).Value = hoaDon.TrangThai;
                sheet.Cell(row, 7).Value = hoaDon.MaKhuyenMaiNavigation?.TenKhuyenMai ?? "Không áp dụng";
                sheet.Cell(row, 8).Value = hoaDon.TongTien;
                sheet.Cell(row, 8).Style.NumberFormat.Format = "#,##0";
                row++;
            }

            // ✅ THÊM: Thông tin tổng kết
            if (hoaDonToExport.Count > 0)
            {
                row++; // Dòng trống
                sheet.Cell(row, 1).Value = "TỔNG KẾT:";
                sheet.Cell(row, 1).Style.Font.Bold = true;
                sheet.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
                
                row++;
                sheet.Cell(row, 1).Value = $"Tổng số hóa đơn: {hoaDonToExport.Count}";
                sheet.Cell(row, 1).Style.Font.Bold = true;
                
                var tongTien = hoaDonToExport.Sum(h => h.TongTien ?? 0);
                sheet.Cell(row, 3).Value = $"Tổng doanh thu: {tongTien:N0} VNĐ";
                sheet.Cell(row, 3).Style.Font.Bold = true;
                sheet.Cell(row, 3).Style.Fill.BackgroundColor = XLColor.LightGreen;
            }

            var tableRange = sheet.Range(3, 1, row - 1, headers.Length);
            tableRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;

            for (int i = 1; i <= headers.Length; i++)
            {
                sheet.Column(i).AdjustToContents();
            }
        }

        /// <summary>
        /// Tạo sheet chi tiết sản phẩm/dịch vụ đã bán cho báo cáo Excel.
        /// </summary>
        private void TaoSheetChiTietSanPhamCX(IXLWorksheet sheet)
        {
            sheet.Cell(1, 1).Value = "CHI TIẾT SẢN PHẨM/DỊCH VỤ ĐÃ BÁN";
            sheet.Range(1, 1, 1, 7).Merge();
            sheet.Cell(1, 1).Style.Font.FontSize = 16;
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            var headers = new[] { "Mã HĐ", "Ngày lập", "Tên sản phẩm/dịch vụ", "Loại", "Đơn giá", "Số lượng", "Thành tiền" };
            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cell(3, i + 1).Value = headers[i];
                sheet.Cell(3, i + 1).Style.Font.Bold = true;
                sheet.Cell(3, i + 1).Style.Fill.BackgroundColor = XLColor.FromArgb(230, 230, 230);
            }

            using (var db = new QuanLiLinhKienContext())
            {
                var query = db.HoaDons
                    .Where(hd => hd.IsDeleted == false || hd.IsDeleted == null)
                    .AsQueryable();

                // Áp dụng bộ lọc
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    query = query.Where(hd =>
                        hd.MaHoaDon.ToString().Contains(SearchText) ||
                        (hd.MaKhachHangNavigation != null && hd.MaKhachHangNavigation.HoTenKhachHang.Contains(SearchText))
                    );
                }
                if (FromDate.HasValue)
                {
                    var fromDateValue = FromDate.Value.Date;
                    query = query.Where(hd => hd.NgayLapHoaDon >= fromDateValue);
                }
                if (ToDate.HasValue)
                {
                    var toDateValue = ToDate.Value.Date.AddDays(1).AddSeconds(-1);
                    query = query.Where(hd => hd.NgayLapHoaDon <= toDateValue);
                }

                var hoaDonIds = query.Select(hd => hd.MaHoaDon).ToList();

                // Sản phẩm
                var chiTietSanPham = db.ChiTietHoaDons
                    .Include(ct => ct.MaSanPhamNavigation)
                    .Include(ct => ct.MaHoaDonNavigation)
                    .Where(ct => hoaDonIds.Contains(ct.MaHoaDon) && (ct.IsDeleted == false || ct.IsDeleted == null))
                    .ToList();

                // Dịch vụ
                var chiTietDichVu = db.ChiTietHoaDon_DichVus
                    .Include(ct => ct.MaDichVuNavigation)
                    .Include(ct => ct.MaHoaDonNavigation)
                    .Where(ct => ct.MaHoaDon.HasValue && hoaDonIds.Contains(ct.MaHoaDon.Value) && (ct.IsDeleted == false || ct.IsDeleted == null))
                    .ToList();

                int row = 4;

                foreach (var chiTiet in chiTietSanPham)
                {
                    sheet.Cell(row, 1).Value = chiTiet.MaHoaDon;
                    sheet.Cell(row, 2).Value = chiTiet.MaHoaDonNavigation.NgayLapHoaDon.ToString("dd/MM/yyyy");
                    sheet.Cell(row, 3).Value = chiTiet.MaSanPhamNavigation.TenSanPham;
                    sheet.Cell(row, 4).Value = chiTiet.MaSanPhamNavigation.MaLoaiSanPhamNavigation?.TenLoaiSanPham ?? "Không phân loại";
                    sheet.Cell(row, 5).Value = chiTiet.GiaBan;
                    sheet.Cell(row, 6).Value = chiTiet.SoLuong;
                    sheet.Cell(row, 7).Value = chiTiet.ThanhTien;
                    sheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0";
                    sheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
                    row++;
                }

                foreach (var chiTiet in chiTietDichVu)
                {
                    sheet.Cell(row, 1).Value = chiTiet.MaHoaDon;
                    sheet.Cell(row, 2).Value = chiTiet.MaHoaDonNavigation.NgayLapHoaDon.ToString("dd/MM/yyyy");
                    sheet.Cell(row, 3).Value = chiTiet.MaDichVuNavigation.TenDichVu;
                    sheet.Cell(row, 4).Value = chiTiet.MaDichVuNavigation.MaLoaiDichVuNavigation?.TenLoaiDichVu ?? "Không phân loại";
                    sheet.Cell(row, 5).Value = chiTiet.DonGia;
                    sheet.Cell(row, 6).Value = chiTiet.SoLuong;
                    sheet.Cell(row, 7).Value = (chiTiet.DonGia ?? 0) * (chiTiet.SoLuong ?? 0);
                    sheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0";
                    sheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
                    row++;
                }

                var tableRange = sheet.Range(3, 1, row - 1, headers.Length);
                tableRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                tableRange.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                tableRange.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                tableRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;

                for (int i = 1; i <= headers.Length; i++)
                {
                    sheet.Column(i).AdjustToContents();
                }
            }
        }

        #endregion

        #region Nhận message cập nhật hóa đơn

        /// <summary>
        /// Nhận message khi có hóa đơn mới/thay đổi, tự động reload danh sách và thống kê.
        /// </summary>
        public void Receive(InvoiceChangedMessage message)
        {
            LoadHoaDonList();

            // Nếu hóa đơn mới có khách hàng, gửi message cập nhật khách hàng
            try
            {
                using var db = new QuanLiLinhKienContext();
                var hoaDon = db.HoaDons
                    .Include(h => h.MaKhachHangNavigation)
                    .FirstOrDefault(h => h.MaHoaDon == message.Value);

                if (hoaDon?.MaKhachHang != null)
                {
                    WeakReferenceMessenger.Default.Send(new CustomerChangedMessage("RevenueUpdated"));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi khi cập nhật thông tin khách hàng: {ex.Message}");
            }
        }

        #endregion

        #region Tiện ích

        /// <summary>
        /// Lấy tổng doanh thu của một khách hàng.
        /// </summary>
        public static decimal GetCustomerRevenue(int maKhachHang)
        {
            using var db = new QuanLiLinhKienContext();
            return db.HoaDons
                .Where(h => h.MaKhachHang == maKhachHang &&
                           (h.IsDeleted == null || h.IsDeleted == false))
                .Sum(h => h.TongTien ?? 0);
        }

        #endregion

       
    }

    /// <summary>
    /// Lớp hiển thị chi tiết hóa đơn (sản phẩm/dịch vụ) cho UI.
    /// </summary>
    public class ChiTietHienThi
    {
        public string Ten { get; set; } = "";
        public string LoaiSanPham { get; set; } = "";
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal ThanhTien { get; set; }
        public bool IsService { get; set; }
    }

    /// <summary>
    /// Extension cho HoaDon để lấy tên khách hàng hiển thị.
    /// </summary>
    public static class HoaDonExtensions
    {
        public static string GetDisplayCustomerName(this HoaDon hoaDon)
        {
            if (hoaDon.MaKhachHangNavigation == null ||
                string.IsNullOrWhiteSpace(hoaDon.MaKhachHangNavigation.HoTenKhachHang))
                return "Khách lẻ";
            return hoaDon.MaKhachHangNavigation.HoTenKhachHang;
        }
    }
}
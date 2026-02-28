using QuanLiBanLinhKien.Models;
using QuanLiBanLinhKien.CustomModels;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using CommunityToolkit.Mvvm.Messaging;
using QuanLiBanLinhKien.ViewModel.Messages;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System;
using ClosedXML.Excel;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;

/// <summary>
/// ViewModel quản lý nghiệp vụ kho hàng: hiển thị, lọc, cảnh báo tồn kho, nhập hàng nhanh, xem chi tiết sản phẩm.
/// </summary>
namespace QuanLiBanLinhKien.ViewModel
{
    public class KhoViewModel : BaseViewModel
    {
        #region Singleton Pattern

        // Đảm bảo chỉ có một instance duy nhất của ViewModel này trong toàn bộ ứng dụng (dùng cho binding toàn cục)
        private static KhoViewModel _instance;
        public static KhoViewModel Instance => _instance ??= new KhoViewModel();

        #endregion

        #region Fields (Biến nội bộ lưu trữ dữ liệu)

        // Danh sách tồn kho hiển thị (sau khi lọc)
        private ObservableCollection<TonKhoList> _danhSachTonKho;
        // Danh sách tồn kho mở rộng (có trạng thái, màu sắc, dùng cho cảnh báo)
        private ObservableCollection<TonKhoListExtended> _danhSachTonKhoExtended;
        // Danh sách loại sản phẩm dùng cho filter
        private ObservableCollection<LoaiSanPham> _loaiSanPhamFilterList;
        // Danh sách nhà cung cấp dùng cho filter
        private ObservableCollection<NhaCungCap> _nhaCungCapFilterList;
        // Loại sản phẩm được chọn để lọc
        private LoaiSanPham _selectedLoaiTonKho;
        // Nhà cung cấp được chọn để lọc
        private NhaCungCap _selectedNhaCungCapFilter;
        // Từ khóa tìm kiếm sản phẩm
        private string _searchText;
        // Danh sách tồn kho đầy đủ (chưa lọc)
        private ObservableCollection<TonKhoList> _allTonKhoList = new();
        // Danh sách sản phẩm (dùng cho các chức năng khác)
        private ObservableCollection<SanPham> _products;
        // Số lượng sản phẩm hết hàng
        private int _outOfStockCount;
        // Số lượng sản phẩm sắp hết hàng
        private int _lowStockCount;
        // Chỉ hiển thị sản phẩm hết hàng
        private bool _showOutOfStockOnly;
        // Chỉ hiển thị sản phẩm sắp hết hàng
        private bool _showLowStockOnly;
        // Cờ báo không có dữ liệu
        private bool _hasNoData;
        // Cờ báo đang loading dữ liệu
        private bool _isLoading;

        #endregion

        #region Properties (Thuộc tính public cho binding UI)

        /// <summary>
        /// Danh sách tồn kho hiển thị trên UI (sau khi lọc)
        /// </summary>
        public ObservableCollection<TonKhoList> DanhSachTonKho
        {
            get => _danhSachTonKho;
            set
            {
                _danhSachTonKho = value;
                OnPropertyChanged();
                // Nếu danh sách rỗng thì báo không có dữ liệu
                HasNoData = value == null || value.Count == 0;
            }
        }

        /// <summary>
        /// Danh sách tồn kho mở rộng (có trạng thái, màu sắc)
        /// </summary>
        public ObservableCollection<TonKhoListExtended> DanhSachTonKhoExtended
        {
            get => _danhSachTonKhoExtended;
            set => SetProperty(ref _danhSachTonKhoExtended, value);
        }

        /// <summary>
        /// Danh sách loại sản phẩm dùng cho filter
        /// </summary>
        public ObservableCollection<LoaiSanPham> LoaiSanPhamFilterList
        {
            get => _loaiSanPhamFilterList;
            set => SetProperty(ref _loaiSanPhamFilterList, value);
        }

        /// <summary>
        /// Danh sách nhà cung cấp dùng cho filter
        /// </summary>
        public ObservableCollection<NhaCungCap> NhaCungCapFilterList
        {
            get => _nhaCungCapFilterList;
            set => SetProperty(ref _nhaCungCapFilterList, value);
        }

        /// <summary>
        /// Loại sản phẩm được chọn để lọc
        /// </summary>
        public LoaiSanPham SelectedLoaiTonKho
        {
            get => _selectedLoaiTonKho;
            set
            {
                if (SetProperty(ref _selectedLoaiTonKho, value))
                    LocTonKho();
            }
        }

        /// <summary>
        /// Nhà cung cấp được chọn để lọc
        /// </summary>
        public NhaCungCap SelectedNhaCungCapFilter
        {
            get => _selectedNhaCungCapFilter;
            set
            {
                if (SetProperty(ref _selectedNhaCungCapFilter, value))
                    LocTonKho();
            }
        }

        /// <summary>
        /// Từ khóa tìm kiếm sản phẩm
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                    LocTonKho();
            }
        }

        /// <summary>
        /// Danh sách sản phẩm (dùng cho các chức năng khác)
        /// </summary>
        public ObservableCollection<SanPham> Products
        {
            get => _products;
            set => SetProperty(ref _products, value);
        }

        /// <summary>
        /// Số lượng sản phẩm hết hàng
        /// </summary>
        public int OutOfStockCount
        {
            get => _outOfStockCount;
            set => SetProperty(ref _outOfStockCount, value);
        }

        /// <summary>
        /// Số lượng sản phẩm sắp hết hàng
        /// </summary>
        public int LowStockCount
        {
            get => _lowStockCount;
            set => SetProperty(ref _lowStockCount, value);
        }

        /// <summary>
        /// Chỉ hiển thị sản phẩm hết hàng
        /// </summary>
        public bool ShowOutOfStockOnly
        {
            get => _showOutOfStockOnly;
            set
            {
                if (SetProperty(ref _showOutOfStockOnly, value))
                {
                    // Nếu chọn chỉ xem hết hàng thì bỏ chọn sắp hết hàng
                    if (value) ShowLowStockOnly = false;
                    LocTonKho();
                }
            }
        }

        /// <summary>
        /// Chỉ hiển thị sản phẩm sắp hết hàng
        /// </summary>
        public bool ShowLowStockOnly
        {
            get => _showLowStockOnly;
            set
            {
                if (SetProperty(ref _showLowStockOnly, value))
                {
                    // Nếu chọn chỉ xem sắp hết hàng thì bỏ chọn hết hàng
                    if (value) ShowOutOfStockOnly = false;
                    LocTonKho();
                }
            }
        }

        /// <summary>
        /// Cờ báo không có dữ liệu (dùng cho UI)
        /// </summary>
        public bool HasNoData
        {
            get => _hasNoData;
            set => SetProperty(ref _hasNoData, value);
        }

        /// <summary>
        /// Cờ báo đang loading dữ liệu (dùng cho UI)
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        // Các command cho UI
        public ICommand XemChiTietCommand { get; }
        public ICommand RefreshTonKhoCommand { get; }
        public ICommand NhapHangNhanhCommand { get; }
        public ICommand SearchCommand { get; }
        #region Xuất báo cáo
        /// <summary>
        /// Command xuất báo cáo Excel
        /// </summary>
        public ICommand ExportInventoryReportCommand { get; }

        /// <summary>
        /// Trạng thái đang xuất báo cáo
        /// </summary>
        private bool _isExportingReport;
        public bool IsExportingReport
        {
            get => _isExportingReport;
            set => SetProperty(ref _isExportingReport, value);
        }

        /// <summary>
        /// Xuất báo cáo tồn kho ra file Excel
        /// </summary>
        private void ExportInventoryReport()
        {
            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Excel Files|*.xlsx",
                    DefaultExt = "xlsx",
                    FileName = $"BaoCaoTonKho_{DateTime.Now:yyyyMMddHHmm}"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    IsExportingReport = true;
                    Mouse.OverrideCursor = Cursors.Wait;

                    using (var workbook = new XLWorkbook())
                    {
                        // Sheet 1: Tổng quan tồn kho
                        var sheetOverview = workbook.Worksheets.Add("Tổng quan");
                        TaoSheetTongQuanTonKho(sheetOverview);

                        // Sheet 2: Chi tiết tồn kho
                        var sheetDetail = workbook.Worksheets.Add("Chi tiết tồn kho");
                        TaoSheetChiTietTonKho(sheetDetail);

                        // Sheet 3: Cảnh báo tồn kho
                        var sheetAlert = workbook.Worksheets.Add("Cảnh báo tồn kho");
                        TaoSheetCanhBaoTonKho(sheetAlert);

                        // Sheet 4: Thống kê theo loại
                        var sheetStats = workbook.Worksheets.Add("Thống kê theo loại");
                        TaoSheetThongKeTheoLoai(sheetStats);

                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    Mouse.OverrideCursor = null;
                    IsExportingReport = false;

                    MessageBox.Show("Xuất báo cáo tồn kho thành công!", "Thông báo", 
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    // Mở file sau khi xuất
                    Process.Start(new ProcessStartInfo(saveFileDialog.FileName) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                Mouse.OverrideCursor = null;
                IsExportingReport = false;
                MessageBox.Show($"Lỗi khi xuất báo cáo: {ex.Message}", "Lỗi", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tạo sheet tổng quan tồn kho
        /// </summary>
        private void TaoSheetTongQuanTonKho(IXLWorksheet sheet)
        {
            try
            {
                // Tiêu đề báo cáo
                sheet.Cell(1, 1).Value = "BÁO CÁO TỔNG QUAN TỒN KHO";
                sheet.Range(1, 1, 1, 6).Merge();
                sheet.Cell(1, 1).Style
                    .Font.SetBold(true)
                    .Font.SetFontSize(18)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                    .Fill.SetBackgroundColor(XLColor.LightBlue);

                // Thông tin báo cáo
                sheet.Cell(3, 1).Value = "Thời gian tạo báo cáo:";
                sheet.Cell(3, 2).Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                sheet.Cell(4, 1).Value = "Người tạo:";
                sheet.Cell(4, 2).Value = CurrentUser.UserName ?? "Hệ thống";

                // Bộ lọc đang áp dụng
                sheet.Cell(5, 1).Value = "Bộ lọc:";
                string filterInfo = "Tất cả";
                if (SelectedLoaiTonKho != null && SelectedLoaiTonKho.MaLoaiSanPham != 0)
                    filterInfo = $"Loại: {SelectedLoaiTonKho.TenLoaiSanPham}";
                if (!string.IsNullOrWhiteSpace(SearchText))
                    filterInfo += $", Tìm kiếm: {SearchText}";
                if (ShowOutOfStockOnly)
                    filterInfo += ", Chỉ hết hàng";
                if (ShowLowStockOnly)
                    filterInfo += ", Chỉ sắp hết";
                sheet.Cell(5, 2).Value = filterInfo;

                // Thống kê tổng quan
                sheet.Cell(7, 1).Value = "THỐNG KÊ TỔNG QUAN";
                sheet.Range(7, 1, 7, 6).Merge();
                sheet.Cell(7, 1).Style
                    .Font.SetBold(true)
                    .Font.SetFontSize(14)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                    .Fill.SetBackgroundColor(XLColor.LightGreen);

                var stats = new[]
                {
                    new { Label = "Tổng số loại sản phẩm", Value = _allTonKhoList?.Count ?? 0 },
                    new { Label = "Tổng số lượng tồn kho", Value = _allTonKhoList?.Sum(x => x.TonKho) ?? 0 },
                    new { Label = "Số sản phẩm hết hàng", Value = OutOfStockCount },
                    new { Label = "Số sản phẩm sắp hết", Value = LowStockCount },
                    new { Label = "Tổng giá trị tồn kho", Value = (int)(_allTonKhoList?.Sum(x => x.TonKho * (x.GiaBan ?? 0)) ?? 0) },
                };

                // Header bảng thống kê
                sheet.Cell(8, 1).Value = "Chỉ số";
                sheet.Cell(8, 2).Value = "Giá trị";
                sheet.Range(8, 1, 8, 2).Style
                    .Font.SetBold(true)
                    .Fill.SetBackgroundColor(XLColor.LightGray)
                    .Border.SetOutsideBorder(XLBorderStyleValues.Thin);

                // Dữ liệu thống kê
                for (int i = 0; i < stats.Length; i++)
                {
                    sheet.Cell(9 + i, 1).Value = stats[i].Label;
                    if (stats[i].Label.Contains("giá trị"))
                        sheet.Cell(9 + i, 2).Value = $"{stats[i].Value:N0} VNĐ";
                    else
                        sheet.Cell(9 + i, 2).Value = stats[i].Value;
                }

                // Định dạng bảng thống kê
                var statsRange = sheet.Range(8, 1, 8 + stats.Length, 2);
                statsRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                statsRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);

                // Điều chỉnh độ rộng cột
                sheet.Column(1).Width = 25;
                sheet.Column(2).Width = 20;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tạo sheet tổng quan: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tạo sheet chi tiết tồn kho
        /// </summary>
        private void TaoSheetChiTietTonKho(IXLWorksheet sheet)
        {
            try
            {
                // Tiêu đề
                sheet.Cell(1, 1).Value = "CHI TIẾT TỒN KHO";
                sheet.Range(1, 1, 1, 8).Merge();
                sheet.Cell(1, 1).Style
                    .Font.SetBold(true)
                    .Font.SetFontSize(16)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                // Header cột
                var headers = new[] 
                { 
                    "Mã SP", "Tên sản phẩm", "Loại", "Tồn kho", 
                    "Đơn giá", "Giá bán", "Giá trị tồn", "Trạng thái" 
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = sheet.Cell(3, i + 1);
                    cell.Value = headers[i];
                    cell.Style
                        .Font.SetBold(true)
                        .Fill.SetBackgroundColor(XLColor.LightBlue)
                        .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                }

                // Dữ liệu sản phẩm
                var dataToExport = DanhSachTonKho ?? _allTonKhoList ?? new ObservableCollection<TonKhoList>();
                int row = 4;

                foreach (var item in dataToExport)
                {
                    sheet.Cell(row, 1).Value = item.MaSanPham;
                    sheet.Cell(row, 2).Value = item.TenSanPham;
                    sheet.Cell(row, 3).Value = item.Loai;
                    sheet.Cell(row, 4).Value = item.TonKho;
                    sheet.Cell(row, 5).Value = item.DonGia ?? 0;
                    sheet.Cell(row, 6).Value = item.GiaBan ?? 0;
                    sheet.Cell(row, 7).Value = item.TonKho * (item.GiaBan ?? 0);

                    // Trạng thái tồn kho
                    string trangThai = "Bình thường";
                    XLColor bgColor = XLColor.White;
                    
                    if (item.TonKho <= 0)
                    {
                        trangThai = "Hết hàng";
                        bgColor = XLColor.LightPink;
                    }
                    else if (item.TonKho <= 5)
                    {
                        trangThai = "Sắp hết";
                        bgColor = XLColor.LightYellow;
                    }
                    else
                    {
                        bgColor = XLColor.LightGreen;
                    }

                    sheet.Cell(row, 8).Value = trangThai;
                    sheet.Range(row, 1, row, 8).Style.Fill.SetBackgroundColor(bgColor);

                    // Định dạng số
                    sheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0";
                    sheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0";
                    sheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
                    sheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0";

                    row++;
                }

                // Tổng kết
                if (dataToExport.Any())
                {
                    row++; // Dòng trống
                    sheet.Cell(row, 1).Value = "TỔNG KẾT";
                    sheet.Cell(row, 1).Style.Font.SetBold(true).Fill.SetBackgroundColor(XLColor.LightBlue);
                    
                    sheet.Cell(row, 3).Value = $"Số loại SP: {dataToExport.Count()}";
                    sheet.Cell(row, 4).Value = dataToExport.Sum(x => x.TonKho);
                    sheet.Cell(row, 7).Value = dataToExport.Sum(x => x.TonKho * (x.GiaBan ?? 0));
                    sheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
                }

                // Định dạng bảng
                var tableRange = sheet.Range(3, 1, row, headers.Length);
                tableRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                tableRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);

                // Điều chỉnh độ rộng cột
                sheet.Column(1).Width = 8;   // Mã SP
                sheet.Column(2).Width = 25;  // Tên SP
                sheet.Column(3).Width = 15;  // Loại
                sheet.Column(4).Width = 10;  // Tồn kho
                sheet.Column(5).Width = 12;  // Đơn giá
                sheet.Column(6).Width = 12;  // Giá bán
                sheet.Column(7).Width = 15;  // Giá trị tồn
                sheet.Column(8).Width = 12;  // Trạng thái
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tạo sheet chi tiết: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tạo sheet cảnh báo tồn kho
        /// </summary>
        private void TaoSheetCanhBaoTonKho(IXLWorksheet sheet)
        {
            try
            {
                // Tiêu đề
                sheet.Cell(1, 1).Value = "CẢNH BÁO TỒN KHO";
                sheet.Range(1, 1, 1, 6).Merge();
                sheet.Cell(1, 1).Style
                    .Font.SetBold(true)
                    .Font.SetFontSize(16)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                    .Fill.SetBackgroundColor(XLColor.Orange);

                var allItems = _allTonKhoList ?? new ObservableCollection<TonKhoList>();
                
                // Sản phẩm hết hàng
                var outOfStockItems = allItems.Where(x => x.TonKho <= 0).ToList();
                if (outOfStockItems.Any())
                {
                    sheet.Cell(3, 1).Value = "SẢN PHẨM HẾT HÀNG";
                    sheet.Range(3, 1, 3, 6).Merge();
                    sheet.Cell(3, 1).Style
                        .Font.SetBold(true)
                        .Fill.SetBackgroundColor(XLColor.LightPink);

                    var headers1 = new[] { "Mã SP", "Tên sản phẩm", "Loại", "Tồn kho", "Giá bán", "Mức độ ưu tiên" };
                    for (int i = 0; i < headers1.Length; i++)
                    {
                        sheet.Cell(4, i + 1).Value = headers1[i];
                        sheet.Cell(4, i + 1).Style.Font.SetBold(true).Fill.SetBackgroundColor(XLColor.LightGray);
                    }

                    int row = 5;
                    foreach (var item in outOfStockItems.OrderByDescending(x => x.GiaBan))
                    {
                        sheet.Cell(row, 1).Value = item.MaSanPham;
                        sheet.Cell(row, 2).Value = item.TenSanPham;
                        sheet.Cell(row, 3).Value = item.Loai;
                        sheet.Cell(row, 4).Value = item.TonKho;
                        sheet.Cell(row, 5).Value = item.GiaBan ?? 0;
                        sheet.Cell(row, 6).Value = (item.GiaBan ?? 0) > 1000000 ? "Cao" : "Trung bình";
                        
                        sheet.Range(row, 1, row, 6).Style.Fill.SetBackgroundColor(XLColor.MistyRose);
                        row++;
                    }
                }

                // Sản phẩm sắp hết hàng  
                var lowStockItems = allItems.Where(x => x.TonKho > 0 && x.TonKho <= 5).ToList();
                if (lowStockItems.Any())
                {
                    int startRow = outOfStockItems.Any() ? 5 + outOfStockItems.Count + 2 : 3;
                    
                    sheet.Cell(startRow, 1).Value = "SẢN PHẨM SẮP HẾT HÀNG";
                    sheet.Range(startRow, 1, startRow, 6).Merge();
                    sheet.Cell(startRow, 1).Style
                        .Font.SetBold(true)
                        .Fill.SetBackgroundColor(XLColor.LightYellow);

                    var headers2 = new[] { "Mã SP", "Tên sản phẩm", "Loại", "Tồn kho", "Giá bán", "Khuyến nghị nhập" };
                    for (int i = 0; i < headers2.Length; i++)
                    {
                        sheet.Cell(startRow + 1, i + 1).Value = headers2[i];
                        sheet.Cell(startRow + 1, i + 1).Style.Font.SetBold(true).Fill.SetBackgroundColor(XLColor.LightGray);
                    }

                    int row = startRow + 2;
                    foreach (var item in lowStockItems.OrderBy(x => x.TonKho))
                    {
                        sheet.Cell(row, 1).Value = item.MaSanPham;
                        sheet.Cell(row, 2).Value = item.TenSanPham;
                        sheet.Cell(row, 3).Value = item.Loai;
                        sheet.Cell(row, 4).Value = item.TonKho;
                        sheet.Cell(row, 5).Value = item.GiaBan ?? 0;
                        
                        // Khuyến nghị số lượng nhập dựa trên giá trị
                        int recommend = item.TonKho <= 2 ? 50 : 20;
                        sheet.Cell(row, 6).Value = $"{recommend} cái";
                        
                        sheet.Range(row, 1, row, 6).Style.Fill.SetBackgroundColor(XLColor.LemonChiffon);
                        row++;
                    }
                }

                // Định dạng
                for (int i = 1; i <= 6; i++)
                {
                    sheet.Column(i).AdjustToContents();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tạo sheet cảnh báo: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tạo sheet thống kê theo loại sản phẩm
        /// </summary>
        private void TaoSheetThongKeTheoLoai(IXLWorksheet sheet)
        {
            try
            {
                // Tiêu đề
                sheet.Cell(1, 1).Value = "THỐNG KÊ THEO LOẠI SẢN PHẨM";
                sheet.Range(1, 1, 1, 6).Merge();
                sheet.Cell(1, 1).Style
                    .Font.SetBold(true)
                    .Font.SetFontSize(16)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                var allItems = _allTonKhoList ?? new ObservableCollection<TonKhoList>();
                
                // Nhóm theo loại sản phẩm
                var thongKeTheoLoai = allItems
                    .GroupBy(x => x.Loai)
                    .Select(g => new
                    {
                        Loai = g.Key,
                        SoLoaiSP = g.Count(),
                        TongTonKho = g.Sum(x => x.TonKho),
                        SoSPHetHang = g.Count(x => x.TonKho <= 0),
                        SoSPSapHet = g.Count(x => x.TonKho > 0 && x.TonKho <= 5),
                        TongGiaTri = g.Sum(x => x.TonKho * (x.GiaBan ?? 0))
                    })
                    .OrderByDescending(x => x.TongGiaTri)
                    .ToList();

                // Header
                var headers = new[] 
                { 
                    "Loại sản phẩm", "Số loại SP", "Tổng tồn kho", 
                    "SP hết hàng", "SP sắp hết", "Tổng giá trị (VNĐ)" 
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    sheet.Cell(3, i + 1).Value = headers[i];
                    sheet.Cell(3, i + 1).Style
                        .Font.SetBold(true)
                        .Fill.SetBackgroundColor(XLColor.LightBlue)
                        .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                }

                // Dữ liệu
                int row = 4;
                foreach (var item in thongKeTheoLoai)
                {
                    sheet.Cell(row, 1).Value = item.Loai;
                    sheet.Cell(row, 2).Value = item.SoLoaiSP;
                    sheet.Cell(row, 3).Value = item.TongTonKho;
                    sheet.Cell(row, 4).Value = item.SoSPHetHang;
                    sheet.Cell(row, 5).Value = item.SoSPSapHet;
                    sheet.Cell(row, 6).Value = item.TongGiaTri;

                    // Tô màu hàng có vấn đề
                    if (item.SoSPHetHang > 0 || item.SoSPSapHet > 0)
                    {
                        sheet.Range(row, 1, row, 6).Style.Fill.SetBackgroundColor(XLColor.LightYellow);
                    }

                    // Định dạng số
                    sheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
                    row++;
                }

                // Tổng kết
                if (thongKeTheoLoai.Any())
                {
                    row++;
                    sheet.Cell(row, 1).Value = "TỔNG CỘNG";
                    sheet.Cell(row, 1).Style.Font.SetBold(true);
                    sheet.Cell(row, 2).Value = thongKeTheoLoai.Sum(x => x.SoLoaiSP);
                    sheet.Cell(row, 3).Value = thongKeTheoLoai.Sum(x => x.TongTonKho);
                    sheet.Cell(row, 4).Value = thongKeTheoLoai.Sum(x => x.SoSPHetHang);
                    sheet.Cell(row, 5).Value = thongKeTheoLoai.Sum(x => x.SoSPSapHet);
                    sheet.Cell(row, 6).Value = thongKeTheoLoai.Sum(x => x.TongGiaTri);
                    sheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
                    
                    sheet.Range(row, 1, row, 6).Style
                        .Font.SetBold(true)
                        .Fill.SetBackgroundColor(XLColor.LightGreen);
                }

                // Định dạng bảng
                var tableRange = sheet.Range(3, 1, row, headers.Length);
                tableRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                tableRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);

                // Điều chỉnh độ rộng cột
                for (int i = 1; i <= headers.Length; i++)
                {
                    sheet.Column(i).AdjustToContents();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tạo sheet thống kê: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion
        #region Thống kê Dashboard
/// <summary>
/// Command hiển thị cửa sổ thống kê
/// </summary>
public ICommand ViewStatisticsCommand { get; }

/// <summary>
/// Dữ liệu thống kê tổng quan
/// </summary>
public class KhoStatisticsData
{
    public int TotalProductTypes { get; set; }
    public int TotalStock { get; set; }
    public decimal TotalValue { get; set; }
    public int OutOfStockItems { get; set; }
    public int LowStockItems { get; set; }
    public decimal AverageStockValue { get; set; }
    
    // Top 5 sản phẩm có giá trị tồn kho cao nhất
    public List<TopValueProduct> TopValueProducts { get; set; } = new();
    
    // Thống kê theo loại sản phẩm
    public List<CategoryStatistics> CategoryStats { get; set; } = new();
}

public class TopValueProduct
{
    public string ProductName { get; set; }
    public int Stock { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalValue { get; set; }
}

public class CategoryStatistics
{
    public string CategoryName { get; set; }
    public int ProductCount { get; set; }
    public int TotalStock { get; set; }
    public decimal TotalValue { get; set; }
    public int OutOfStockCount { get; set; }
    public int LowStockCount { get; set; }
}

/// <summary>
/// ViewModel cho cửa sổ thống kê (nested class)
/// </summary>
public class InventoryStatisticsViewModel
{
    public int TotalProductTypes { get; set; }
    public int TotalStock { get; set; }
    public decimal TotalValue { get; set; }
    public int OutOfStockItems { get; set; }
    public int LowStockItems { get; set; }
    public List<TopValueProduct> TopValueProducts { get; set; }

    public InventoryStatisticsViewModel(KhoStatisticsData data)
    {
        TotalProductTypes = data.TotalProductTypes;
        TotalStock = data.TotalStock;
        TotalValue = data.TotalValue;
        OutOfStockItems = data.OutOfStockItems;
        LowStockItems = data.LowStockItems;
        TopValueProducts = data.TopValueProducts;
    }
}

/// <summary>
/// Hiển thị cửa sổ thống kê dashboard
/// </summary>
private void ShowStatistics()
{
    try
    {
        var statsData = GenerateStatisticsData();
        var statsWindow = new ThongTinKhoWindow
        {
            DataContext = new InventoryStatisticsViewModel(statsData),
            Owner = Application.Current.MainWindow,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        statsWindow.ShowDialog();
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Lỗi khi hiển thị thống kê: {ex.Message}", "Lỗi", 
            MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

/// <summary>
/// Tạo dữ liệu thống kê từ danh sách tồn kho
/// </summary>
private KhoStatisticsData GenerateStatisticsData()
{
    var allItems = _allTonKhoList ?? new ObservableCollection<TonKhoList>();
    
    var statsData = new KhoStatisticsData
    {
        TotalProductTypes = allItems.Count,
        TotalStock = allItems.Sum(x => x.TonKho),
        TotalValue = allItems.Sum(x => x.TonKho * (x.GiaBan ?? 0)),
        OutOfStockItems = allItems.Count(x => x.TonKho <= 0),
        LowStockItems = allItems.Count(x => x.TonKho > 0 && x.TonKho <= 5),
        AverageStockValue = allItems.Any() ? 
            allItems.Average(x => x.TonKho * (x.GiaBan ?? 0)) : 0
    };
    
    // Top 5 sản phẩm có giá trị tồn cao nhất
    statsData.TopValueProducts = allItems
        .Where(x => x.TonKho > 0)
        .OrderByDescending(x => x.TonKho * (x.GiaBan ?? 0))
        .Take(5)
        .Select(x => new TopValueProduct
        {
            ProductName = x.TenSanPham,
            Stock = x.TonKho,
            UnitPrice = x.GiaBan ?? 0,
            TotalValue = x.TonKho * (x.GiaBan ?? 0)
        })
        .ToList();
    
    // Thống kê theo loại sản phẩm
    statsData.CategoryStats = allItems
        .GroupBy(x => x.Loai)
        .Select(g => new CategoryStatistics
        {
            CategoryName = g.Key,
            ProductCount = g.Count(),
            TotalStock = g.Sum(x => x.TonKho),
            TotalValue = g.Sum(x => x.TonKho * (x.GiaBan ?? 0)),
            OutOfStockCount = g.Count(x => x.TonKho <= 0),
            LowStockCount = g.Count(x => x.TonKho > 0 && x.TonKho <= 5)
        })
        .OrderByDescending(x => x.TotalValue)
        .ToList();
    
    return statsData;
}
#endregion
        #endregion

        #region Constructor (Khởi tạo ViewModel)

        /// <summary>
        /// Khởi tạo ViewModel, đăng ký nhận message, khởi tạo command, load dữ liệu ban đầu.
        /// </summary>
        public KhoViewModel()
        {
            HasNoData = true;

            // Đăng ký nhận message khi có thay đổi tồn kho hoặc nhập kho
            WeakReferenceMessenger.Default.Register<TonKhoChangedMessage>(this, (r, m) =>
            {
                LoadTonKhoList();
            });
            WeakReferenceMessenger.Default.Register<InventoryChangedMessage>(this, (r, m) => LoadInventory());

            // Khởi tạo các command cho UI
            XemChiTietCommand = new RelayCommand<TonKhoList>(OnXemChiTiet);
            RefreshTonKhoCommand = new RelayCommand<object>(_ => LoadTonKhoList());
            NhapHangNhanhCommand = new RelayCommand<TonKhoListExtended>(NhapHangNhanh);
            SearchCommand = new RelayCommand<object>(_ => LocTonKho());
            ExportInventoryReportCommand = new RelayCommand<object>(_ => ExportInventoryReport());
            ViewStatisticsCommand = new RelayCommand<object>(_ => ShowStatistics());

            // Load dữ liệu filter, tồn kho, sản phẩm ban đầu
            LoadFilterLists();
            LoadTonKhoList();
            LoadProducts();
        }

        #endregion

        #region Load dữ liệu (Tải dữ liệu từ DB)

        /// <summary>
        /// Tải danh sách loại sản phẩm và nhà cung cấp cho filter.
        /// </summary>
        private void LoadFilterLists()
        {
            try
            {
                using var db = new QuanLiLinhKienContext();

                // Lấy loại sản phẩm, thêm "Tất cả" vào đầu danh sách
                var loaiList = db.LoaiSanPhams
                    .Where(x => x.IsDeleted == false || x.IsDeleted == null)
                    .ToList();
                loaiList.Insert(0, new LoaiSanPham { MaLoaiSanPham = 0, TenLoaiSanPham = "Tất cả" });
                LoaiSanPhamFilterList = new ObservableCollection<LoaiSanPham>(loaiList);

                // Lấy nhà cung cấp, thêm "Tất cả" vào đầu danh sách
                var nccList = db.NhaCungCaps
                    .Where(x => x.IsDeleted == false || x.IsDeleted == null)
                    .ToList();
                nccList.Insert(0, new NhaCungCap { MaNhaCungCap = 0, TenNhaCungCap = "Tất cả" });
                NhaCungCapFilterList = new ObservableCollection<NhaCungCap>(nccList);

                // Mặc định chọn "Tất cả"
                SelectedLoaiTonKho = LoaiSanPhamFilterList.FirstOrDefault();
                SelectedNhaCungCapFilter = NhaCungCapFilterList.FirstOrDefault();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải danh sách lọc: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tải danh sách tồn kho từ DB, tính toán trạng thái tồn kho, cập nhật các cảnh báo.
        /// </summary>
        public async void LoadTonKhoList()
        {
            try
            {
                IsLoading = true;
                HasNoData = true;

                await Task.Run(() =>
                {
                    using var db = new QuanLiLinhKienContext();

                    // Lấy danh sách sản phẩm và tính tồn kho cho từng sản phẩm
                    var tonKhoList = (from sp in db.SanPhams
                                      where sp.IsDeleted == false || sp.IsDeleted == null
                                      select new TonKhoList
                                      {
                                          TenSanPham = sp.TenSanPham ?? "",
                                          MaSanPham = sp.MaSanPham,
                                          Loai = sp.MaLoaiSanPhamNavigation != null ? sp.MaLoaiSanPhamNavigation.TenLoaiSanPham : "",
                                          TonKho = db.Khos
                                              .Where(k => k.MaSanPham == sp.MaSanPham && (k.IsDeleted == false || k.IsDeleted == null))
                                              .Sum(k => k.TonKho ?? 0),
                                          DonGia = sp.GiaBan,
                                          GiaBan = sp.GiaBan,
                                          MaNhaCungCap = sp.MaNhaCungCap,
                                          TenNhaCungCap = sp.MaNhaCungCapNavigation != null ? sp.MaNhaCungCapNavigation.TenNhaCungCap : "",
                                          GiaBanHienThi = sp.GiaBan ?? 0
                                      }).ToList();

                    // Đảm bảo thông tin loại và nhà cung cấp luôn đúng (tránh lỗi navigation null)
                    foreach (var item in tonKhoList)
                    {
                        var sanPham = db.SanPhams
                            .Include(sp => sp.MaLoaiSanPhamNavigation)
                            .Include(sp => sp.MaNhaCungCapNavigation)
                            .FirstOrDefault(sp => sp.MaSanPham == item.MaSanPham);

                        if (sanPham != null)
                        {
                            item.Loai = sanPham.MaLoaiSanPhamNavigation?.TenLoaiSanPham ?? "";
                            item.TenNhaCungCap = sanPham.MaNhaCungCapNavigation?.TenNhaCungCap ?? "";
                        }
                    }

                    // Cập nhật danh sách tồn kho đầy đủ
                    if (_allTonKhoList == null)
                        _allTonKhoList = new ObservableCollection<TonKhoList>();
                    else
                        _allTonKhoList.Clear();

                    foreach (var item in tonKhoList)
                        _allTonKhoList.Add(item);

                    // Tạo danh sách mở rộng để hiển thị trạng thái tồn kho
                    var extendedList = _allTonKhoList.Select(item => new TonKhoListExtended(item)).ToList();

                    // Đếm số lượng sản phẩm hết hàng và sắp hết hàng
                    OutOfStockCount = extendedList.Count(item => item.IsOutOfStock);
                    LowStockCount = extendedList.Count(item => item.IsLowStock);

                    // Nếu có sản phẩm hết hàng thì cảnh báo
                    if (OutOfStockCount > 0)
                    {
                        ShowOutOfStockWarning();
                    }

                    // Cập nhật danh sách mở rộng và danh sách hiển thị
                    LocTonKhoExtended(extendedList);
                    LocTonKho();
                });

                HasNoData = DanhSachTonKho == null || DanhSachTonKho.Count == 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải danh sách tồn kho: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                HasNoData = true;
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Reload lại tồn kho khi có message thay đổi nhập kho.
        /// </summary>
        private void LoadInventory()
        {
            LoadTonKhoList();
        }

        /// <summary>
        /// Tải danh sách sản phẩm từ DB, tính tồn kho cho từng sản phẩm.
        /// </summary>
        private void LoadProducts()
        {
            try
            {
                using var db = new QuanLiLinhKienContext();

                var products = db.SanPhams
                    .Where(sp => sp.IsDeleted == null || sp.IsDeleted == false)
                    .ToList();

                foreach (var product in products)
                {
                    product.TonKho = db.Khos
                        .Where(k => k.MaSanPham == product.MaSanPham && (k.IsDeleted == null || k.IsDeleted == false))
                        .Sum(k => k.TonKho ?? 0);
                }

                Products = new ObservableCollection<SanPham>(products);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải danh sách sản phẩm: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Lọc dữ liệu (lọc theo loại, NCC, từ khóa, trạng thái tồn kho)

        /// <summary>
        /// Lọc danh sách tồn kho hiển thị theo các điều kiện filter.
        /// </summary>
        private void LocTonKho()
        {
            try
            {
                if (_allTonKhoList == null || !_allTonKhoList.Any())
                {
                    DanhSachTonKho = new ObservableCollection<TonKhoList>();
                    return;
                }

                var filtered = _allTonKhoList.AsEnumerable();

                // Lọc theo loại sản phẩm
                if (SelectedLoaiTonKho != null && SelectedLoaiTonKho.MaLoaiSanPham != 0)
                {
                    filtered = filtered.Where(x => x.Loai == SelectedLoaiTonKho.TenLoaiSanPham);
                }

                // Lọc theo nhà cung cấp
                if (SelectedNhaCungCapFilter != null && SelectedNhaCungCapFilter.MaNhaCungCap != 0)
                {
                    filtered = filtered.Where(x => x.MaNhaCungCap == SelectedNhaCungCapFilter.MaNhaCungCap);
                }

                // Lọc theo từ khóa tìm kiếm
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    var search = SearchText.Trim().ToLower();
                    filtered = filtered.Where(x => !string.IsNullOrEmpty(x.TenSanPham) &&
                                                   x.TenSanPham.ToLower().Contains(search));
                }

                // Lọc theo trạng thái tồn kho
                if (ShowOutOfStockOnly)
                {
                    filtered = filtered.Where(x => x.TonKho <= 0);
                }
                else if (ShowLowStockOnly)
                {
                    filtered = filtered.Where(x => x.TonKho > 0 && x.TonKho <= 5);
                }

                DanhSachTonKho = new ObservableCollection<TonKhoList>(filtered);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi lọc dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                DanhSachTonKho = new ObservableCollection<TonKhoList>();
            }
        }

        /// <summary>
        /// Lọc danh sách tồn kho mở rộng (có trạng thái, màu sắc) theo filter.
        /// </summary>
        private void LocTonKhoExtended(List<TonKhoListExtended> allItems)
        {
            try
            {
                var filtered = allItems.AsEnumerable();

                if (SelectedLoaiTonKho != null && SelectedLoaiTonKho.MaLoaiSanPham != 0)
                {
                    filtered = filtered.Where(x => x.Loai == SelectedLoaiTonKho.TenLoaiSanPham);
                }

                if (SelectedNhaCungCapFilter != null && SelectedNhaCungCapFilter.MaNhaCungCap != 0)
                {
                    filtered = filtered.Where(x => x.MaNhaCungCap == SelectedNhaCungCapFilter.MaNhaCungCap);
                }

                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    var search = SearchText.Trim().ToLower();
                    filtered = filtered.Where(x => !string.IsNullOrEmpty(x.TenSanPham) &&
                                                   x.TenSanPham.ToLower().Contains(search));
                }

                if (ShowOutOfStockOnly)
                {
                    filtered = filtered.Where(x => x.IsOutOfStock);
                }
                else if (ShowLowStockOnly)
                {
                    filtered = filtered.Where(x => x.IsLowStock);
                }

                DanhSachTonKhoExtended = new ObservableCollection<TonKhoListExtended>(filtered);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi lọc dữ liệu mở rộng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Xem chi tiết sản phẩm

        /// <summary>
        /// Hiển thị thông tin chi tiết sản phẩm khi người dùng click vào sản phẩm trong danh sách tồn kho.
        /// </summary>
        private void OnXemChiTiet(TonKhoList item)
        {
            if (item == null) return;

            MessageBox.Show($"Chi tiết sản phẩm: {item.TenSanPham}\nTồn kho: {item.TonKho}\nGiá bán: {item.GiaBan:N0} VNĐ",
                "Thông tin sản phẩm", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #endregion

        #region Nhập hàng nhanh

        /// <summary>
        /// Xử lý nhập hàng nhanh cho sản phẩm (có thể mở popup nhập kho nhanh).
        /// </summary>
        private void NhapHangNhanh(TonKhoListExtended item)
        {
            if (item == null) return;

            MessageBox.Show($"Nhập hàng nhanh cho sản phẩm: {item.TenSanPham}",
                "Nhập hàng nhanh", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #endregion

        #region Cảnh báo tồn kho

        /// <summary>
        /// Hiển thị cảnh báo khi có sản phẩm hết hàng.
        /// </summary>
        private void ShowOutOfStockWarning()
        {
            Console.WriteLine($"Cảnh báo: Có {OutOfStockCount} sản phẩm đã hết hàng!");
        }

        #endregion

        #region Lấy lô tồn theo sản phẩm

        /// <summary>
        /// Lấy danh sách các lô nhập kho còn tồn của một sản phẩm (dùng cho xuất kho FIFO).
        /// </summary>
        public ObservableCollection<ChiTietNhapKho> GetLoTonTheoSanPham(int maSanPham)
        {
            using var db = new QuanLiLinhKienContext();
            var loTon = db.ChiTietNhapKhos
                .Where(ct => ct.MaSanPham == maSanPham && (ct.IsDeleted == false || ct.IsDeleted == null) && ct.SoLuong > ct.SoLuongDaBan)
                .OrderBy(ct => ct.NgayNhap)
                .ToList();
            return new ObservableCollection<ChiTietNhapKho>(loTon);
        }

        #endregion

        #region Kiểm tra tồn kho thấp

        /// <summary>
        /// Kiểm tra và cảnh báo các sản phẩm sắp hết hàng (tồn kho <= 5).
        /// </summary>
        private void CheckLowStock()
        {
            using var db = new QuanLiLinhKienContext();
            int threshold = 5;

            var lowStockItems = db.SanPhams
                .Join(db.Khos, sp => sp.MaSanPham, k => k.MaSanPham, (sp, k) => new { sp, k })
                .Where(x => (x.k.TonKho > 0 && x.k.TonKho <= threshold) &&
                       (x.sp.IsDeleted == null || x.sp.IsDeleted == false))
                .Select(x => new
                {
                    TenSanPham = x.sp.TenSanPham,
                    MaSanPham = x.sp.MaSanPham,
                    TonKho = x.k.TonKho
                })
                .ToList();

            if (lowStockItems.Any())
            {
                var message = "Các sản phẩm sắp hết hàng:\n";
                foreach (var item in lowStockItems)
                {
                    message += $"- {item.TenSanPham}: còn {item.TonKho} sản phẩm\n";
                }

                MessageBox.Show(message, "Cảnh báo tồn kho thấp", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        #endregion
    }
}
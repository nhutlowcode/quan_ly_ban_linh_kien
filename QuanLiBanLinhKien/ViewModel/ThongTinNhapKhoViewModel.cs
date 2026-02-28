using QuanLiBanLinhKien.Models;
using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Drawing;
using QuestPDF.Previewer;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.IO;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel hiển thị và xuất thông tin phiếu nhập kho.
    /// </summary>
    public class ThongTinNhapKhoViewModel : BaseViewModel
    {
        #region ====== Properties ======

        /// <summary>
        /// Mã phiếu nhập kho.
        /// </summary>
        public int MaPhieuNhap { get; set; }

        /// <summary>
        /// Mã nhà cung cấp.
        /// </summary>
        public int MaNhaCungCap { get; set; }

        /// <summary>
        /// Tên nhà cung cấp.
        /// </summary>
        public string TenNhaCungCap { get; set; }

        /// <summary>
        /// Ngày nhập kho.
        /// </summary>
        public DateTime NgayNhap { get; set; }

        /// <summary>
        /// Tổng tiền của phiếu nhập (tính từ danh sách sản phẩm).
        /// </summary>
        public decimal TongTien { get; set; }

        /// <summary>
        /// Tổng số lượng sản phẩm nhập.
        /// </summary>
        public int TongSoLuong { get; set; }

        /// <summary>
        /// Ghi chú cho phiếu nhập.
        /// </summary>
        public string GhiChu { get; set; }

        /// <summary>
        /// Danh sách chi tiết các sản phẩm nhập kho.
        /// </summary>
        public ObservableCollection<SanPhamNhapDisplay> ChiTietList { get; set; }

        #endregion

        #region ====== Commands ======

        /// <summary>
        /// Lệnh đóng cửa sổ thông tin phiếu nhập.
        /// </summary>
        public ICommand CloseCommand { get; }

        /// <summary>
        /// Lệnh xuất phiếu nhập ra file PDF.
        /// </summary>
        public ICommand InPhieuNhapCommand { get; }

        #endregion

        #region ====== Constructors ======

        /// <summary>
        /// Constructor mặc định, khởi tạo danh sách rỗng và các command.
        /// </summary>
        public ThongTinNhapKhoViewModel()
        {
            ChiTietList = new ObservableCollection<SanPhamNhapDisplay>();
            CloseCommand = new RelayCommand<Window>(CloseWindow);
            InPhieuNhapCommand = new RelayCommand<Window>(ExportToPdf);
        }

        /// <summary>
        /// Constructor khởi tạo với đầy đủ thông tin phiếu nhập và danh sách sản phẩm.
        /// </summary>
        public ThongTinNhapKhoViewModel(
            int maPhieuNhap,
            int maNhaCungCap,
            string tenNhaCungCap,
            DateTime ngayNhap,
            decimal tongTien,
            int tongSoLuong,
            string ghiChu,
            System.Collections.Generic.List<SanPhamNhapDisplay> chiTietList)
        {
            MaPhieuNhap = maPhieuNhap;
            MaNhaCungCap = maNhaCungCap;
            TenNhaCungCap = tenNhaCungCap;
            NgayNhap = ngayNhap;
            GhiChu = ghiChu;
            ChiTietList = new ObservableCollection<SanPhamNhapDisplay>(chiTietList ?? new());

            // Tính tổng tiền và tổng số lượng từ danh sách chi tiết (đảm bảo luôn đúng)
            TongTien = ChiTietList.Sum(item => item.TongTien);
            TongSoLuong = ChiTietList.Sum(item => item.SoLuong);

            CloseCommand = new RelayCommand<Window>(CloseWindow);
            InPhieuNhapCommand = new RelayCommand<Window>(ExportToPdf);
        }

        #endregion

        #region ====== Methods ======

        /// <summary>
        /// Đóng cửa sổ hiện tại.
        /// </summary>
        /// <param name="window">Cửa sổ cần đóng</param>
        private void CloseWindow(Window window)
        {
            window?.Close();
        }

        /// <summary>
        /// Xuất phiếu nhập kho ra file PDF sử dụng QuestPDF.
        /// </summary>
        /// <param name="window">Cửa sổ hiện tại (không dùng, chỉ để tương thích ICommand)</param>
        private void ExportToPdf(Window window)
        {
            // Đảm bảo sử dụng license community cho QuestPDF
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            // Kiểm tra có dữ liệu để xuất không
            if (ChiTietList == null || ChiTietList.Count == 0)
            {
                MessageBox.Show("Không có sản phẩm nào để xuất!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Hiển thị hộp thoại lưu file
            var dialog = new SaveFileDialog
            {
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = $"PhieuNhap_{MaPhieuNhap}.pdf"
            };
            if (dialog.ShowDialog() == true)
            {
                var filePath = dialog.FileName;
                try
                {
                    // Tạo document và xuất ra file PDF
                    var document = CreatePhieuNhapDocument();
                    document.GeneratePdf(filePath);
                    MessageBox.Show("Xuất phiếu nhập thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi xuất PDF: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// Tạo đối tượng QuestPDF Document cho phiếu nhập kho.
        /// </summary>
        /// <returns>IDocument đã cấu hình đầy đủ nội dung phiếu nhập</returns>
        private IDocument CreatePhieuNhapDocument()
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    // Thiết lập trang
                    page.Margin(40);
                    page.Size(PageSizes.A4);
                    page.DefaultTextStyle(x => x.FontSize(12).FontFamily("Arial"));

                    // ===== Header: Thông tin cửa hàng và ngày nhập =====
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("GEAR STORE - Linh Kiên Số").Bold().FontSize(20);
                            col.Item().Text("Địa chỉ: Số 69, Nguyễn Văn Cừ, Cần Thơ").FontSize(12);
                            col.Item().Text("SĐT: 0378678453").FontSize(12);
                        });
                        row.ConstantItem(220).AlignRight().Text($"Ngày nhập: {NgayNhap:dd/MM/yyyy}").FontSize(13);
                    });

                    // ===== Nội dung chính =====
                    page.Content().Column(col =>
                    {
                        // Tiêu đề phiếu nhập
                        col.Item().PaddingTop(20).AlignCenter().Text("PHIẾU NHẬP KHO").Bold().FontSize(18);

                        // Thông tin chung phiếu nhập
                        col.Item().PaddingTop(20).PaddingBottom(10).Column(infoCol =>
                        {
                            infoCol.Item().Text(t =>
                            {
                                t.Span("Mã phiếu nhập: ").SemiBold();
                                t.Span($"{MaPhieuNhap}");
                            });
                            infoCol.Item().Text(t =>
                            {
                                t.Span("Nhà cung cấp: ").SemiBold();
                                t.Span(TenNhaCungCap ?? "");
                            });
                            infoCol.Item().Text(t =>
                            {
                                t.Span("Mã nhà cung cấp: ").SemiBold();
                                t.Span($"{MaNhaCungCap}");
                            });
                            infoCol.Item().Text(t =>
                            {
                                t.Span("Tổng tiền: ").SemiBold();
                                t.Span($"{TongTien:N0} VNĐ");
                            });
                            infoCol.Item().Text(t =>
                            {
                                t.Span("Tổng số lượng: ").SemiBold();
                                t.Span($"{TongSoLuong}");
                            });
                            infoCol.Item().Text(t =>
                            {
                                t.Span("Ghi chú: ").SemiBold();
                                t.Span(GhiChu ?? "");
                            });
                        });

                        // Tiêu đề bảng sản phẩm
                        col.Item().PaddingTop(20).Text("Danh sách sản phẩm nhập").Bold().FontSize(14);

                        // Bảng danh sách sản phẩm nhập
                        col.Item().PaddingTop(5).Table(table =>
                        {
                            // Định nghĩa cột
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);     // Tên sản phẩm
                                columns.RelativeColumn(1.2f);  // Loại sản phẩm
                                columns.RelativeColumn(1);     // Đơn vị tính
                                columns.RelativeColumn(0.8f);  // Số lượng
                                columns.RelativeColumn(1.2f);  // Đơn giá
                                columns.RelativeColumn(1.2f);  // Giá bán
                                columns.RelativeColumn(1.5f);  // Tổng tiền
                            });

                            // Header bảng
                            table.Header(header =>
                            {
                                header.Cell().Background("#F0F0F0").Padding(5).Text("Tên sản phẩm").Bold().FontSize(12).AlignCenter();
                                header.Cell().Background("#F0F0F0").Padding(5).Text("Loại sản phẩm").Bold().FontSize(12).AlignCenter();
                                header.Cell().Background("#F0F0F0").Padding(5).Text("Đơn vị tính").Bold().FontSize(12).AlignCenter();
                                header.Cell().Background("#F0F0F0").Padding(5).Text("Số lượng").Bold().FontSize(12).AlignCenter();
                                header.Cell().Background("#F0F0F0").Padding(5).Text("Đơn giá").Bold().FontSize(12).AlignCenter();
                                header.Cell().Background("#F0F0F0").Padding(5).Text("Giá bán").Bold().FontSize(12).AlignCenter();
                                header.Cell().Background("#F0F0F0").Padding(5).Text("Tổng tiền").Bold().FontSize(12).AlignCenter();
                            });

                            // Dữ liệu từng dòng sản phẩm
                            foreach (var sp in ChiTietList)
                            {
                                table.Cell().PaddingVertical(4).PaddingHorizontal(3).Text(sp.TenSanPham ?? "").FontSize(12);
                                table.Cell().PaddingVertical(4).PaddingHorizontal(3).Text(sp.TenLoaiSanPham ?? "").FontSize(12).AlignCenter();
                                table.Cell().PaddingVertical(4).PaddingHorizontal(3).Text(sp.TenDonVi ?? "").FontSize(12).AlignCenter();
                                table.Cell().PaddingVertical(4).PaddingHorizontal(3).Text(sp.SoLuong.ToString()).FontSize(12).AlignCenter();
                                table.Cell().PaddingVertical(4).PaddingHorizontal(3).Text($"{sp.DonGia:N0} VNĐ").FontSize(12).AlignRight();
                                table.Cell().PaddingVertical(4).PaddingHorizontal(3).Text($"{sp.GiaBan:N0} VNĐ").FontSize(12).AlignRight();
                                table.Cell().PaddingVertical(4).PaddingHorizontal(3).Text($"{sp.TongTien:N0} VNĐ").FontSize(12).AlignRight();
                            }
                        });
                    });

                    // ===== Footer: Người lập phiếu =====
                    page.Footer().AlignRight().PaddingTop(20).Text("Người lập phiếu: ____________________").FontSize(12);
                });
            });
        }

        #endregion
    }
}
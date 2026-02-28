using QuanLiBanLinhKien.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using CommunityToolkit.Mvvm.Messaging;
using QuanLiBanLinhKien.CustomModels;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel dùng để xem trước và xuất hóa đơn ra PDF.
    /// </summary>
    public class XemTruocHoaDonViewModel : BaseViewModel
    {
        #region ====== Properties ======

        /// <summary>
        /// Danh sách chi tiết hóa đơn (sản phẩm/dịch vụ) để hiển thị và xuất PDF.
        /// </summary>
        public List<ChiTietHoaDonVM> ChiTietHoaDon { get; set; }

        /// <summary>
        /// Tên khách hàng.
        /// </summary>
        public string TenKhachHang { get; set; }

        /// <summary>
        /// Số điện thoại khách hàng.
        /// </summary>
        public string SdtKhachHang { get; set; }

        /// <summary>
        /// Ngày lập hóa đơn.
        /// </summary>
        public DateTime NgayLap { get; set; }

        /// <summary>
        /// Tên nhân viên lập hóa đơn.
        /// </summary>
        public string NguoiLap { get; set; }

        /// <summary>
        /// Tổng tiền hóa đơn (chưa trừ khuyến mãi).
        /// </summary>
        public decimal TongTien { get; set; }

        /// <summary>
        /// Số tiền khuyến mãi được giảm.
        /// </summary>
        public decimal KhuyenMai { get; set; }

        /// <summary>
        /// Số tiền khách đưa.
        /// </summary>
        public decimal KhachDua { get; set; }

        /// <summary>
        /// Số tiền trả lại cho khách.
        /// </summary>
        public decimal TienThoiLai { get; set; }

        /// <summary>
        /// Mã khách hàng (nếu có).
        /// </summary>
        public int? MaKhachHang { get; set; }

        /// <summary>
        /// Mã nhân viên lập hóa đơn (nếu có).
        /// </summary>
        public int? MaNhanVien { get; set; }

        /// <summary>
        /// Mã khuyến mãi áp dụng (nếu có).
        /// </summary>
        public int? MaKhuyenMai { get; set; }

        /// <summary>
        /// Mã hóa đơn (nếu đã lưu vào DB).
        /// </summary>
        public int? MaHoaDon { get; set; }

        /// <summary>
        /// Callback để reset giỏ hàng sau khi xuất hóa đơn.
        /// </summary>
        public Action OnInvoiceExported { get; set; }

        /// <summary>
        /// Danh sách chi tiết hiển thị (có thể dùng cho UI).
        /// </summary>
        public List<ChiTietHienThi> ChiTietHienThi { get; set; }

        /// <summary>
        /// Thành tiền sau khuyến mãi.
        /// </summary>
        public decimal ThanhTienSauKhuyenMai => TongTien - KhuyenMai;

        #endregion

        #region ====== Commands ======

        /// <summary>
        /// Lệnh xuất hóa đơn ra PDF.
        /// </summary>
        public ICommand ExportPdfCommand { get; }

        /// <summary>
        /// Lệnh đóng cửa sổ xem trước hóa đơn.
        /// </summary>
        public ICommand CloseCommand { get; }

        #endregion

        #region ====== Constructor ======

        /// <summary>
        /// Khởi tạo ViewModel, khởi tạo danh sách và các command.
        /// </summary>
        public XemTruocHoaDonViewModel()
        {
            ChiTietHoaDon = new List<ChiTietHoaDonVM>();
            ExportPdfCommand = new RelayCommand(ExportPdf);
            CloseCommand = new RelayCommand(CloseWindow);
        }

        #endregion

        #region ====== PDF Export & UI Methods ======

        /// <summary>
        /// Xuất hóa đơn ra file PDF sử dụng QuestPDF.
        /// </summary>
        private void ExportPdf()
        {
            // Kiểm tra có dữ liệu để xuất không
            if (ChiTietHoaDon == null || ChiTietHoaDon.Count == 0)
            {
                MessageBox.Show("Không có sản phẩm hoặc dịch vụ để xuất hóa đơn!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            QuestPDF.Settings.License = LicenseType.Community;

            try
            {
                // Hộp thoại lưu file PDF
                var saveDialog = new SaveFileDialog
                {
                    Filter = "PDF files (*.pdf)|*.pdf",
                    FileName = $"HoaDon_{MaHoaDon?.ToString() ?? DateTime.Now.ToString("yyyyMMddHHmmss")}.pdf"
                };
                if (saveDialog.ShowDialog() != true)
                    return;

                var filePath = saveDialog.FileName;
                decimal tienKhuyenMai = KhuyenMai;

                // Tạo và xuất PDF
                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A5);
                        page.Margin(20);

                        // ===== Header: Thông tin cửa hàng =====
                        page.Header().Column(header =>
                        {
                            header.Item().AlignCenter().Text("GEARSTORE - Linh Kiện Số")
                                .FontSize(16).Bold().FontColor(Colors.Blue.Medium);
                            header.Item().AlignCenter().Text("Địa chỉ: Số 69, Nguyễn Văn Cừ, Cần Thơ")
                                .FontSize(10);
                            header.Item().AlignCenter().Text("Hotline: 0378678453")
                                .FontSize(10);
                            header.Item().PaddingTop(10).AlignCenter().Text("HÓA ĐƠN BÁN HÀNG")
                                .FontSize(14).Bold().FontColor(Colors.Black);
                        });

                        // ===== Nội dung hóa đơn =====
                        page.Content().Column(col =>
                        {
                            col.Spacing(8);

                            // Thông tin hóa đơn
                            col.Item().Row(row =>
                            {
                                string invoiceCode = MaHoaDon.HasValue ? MaHoaDon.Value.ToString() : DateTime.Now.ToString("yyyyMMddHHmmss");
                                row.RelativeItem().Text($"Mã hóa đơn: {invoiceCode}").FontSize(10);
                                row.RelativeItem().AlignRight().Text($"Ngày: {NgayLap:dd/MM/yyyy HH:mm}").FontSize(10);
                            });
                            col.Item().Row(row =>
                            {
                                row.RelativeItem().Text($"Khách hàng: {TenKhachHang}").FontSize(10);
                                row.RelativeItem().AlignRight().Text($"SĐT: {SdtKhachHang}").FontSize(10);
                            });
                            col.Item().Row(row =>
                            {
                                row.RelativeItem().Text($"Nhân viên: {NguoiLap}").FontSize(10);
                            });

                            // ===== Bảng sản phẩm/dịch vụ =====
                            col.Item().PaddingTop(5).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3); // Tên sản phẩm/dịch vụ
                                    columns.RelativeColumn(1); // Số lượng
                                    columns.RelativeColumn(2); // Đơn giá
                                    columns.RelativeColumn(2); // Thành tiền
                                });

                                // Header bảng
                                table.Header(header =>
                                {
                                    header.Cell().Element(CellStyle).Text("Sản phẩm").FontSize(10).Bold();
                                    header.Cell().Element(CellStyle).AlignCenter().Text("SL").FontSize(10).Bold();
                                    header.Cell().Element(CellStyle).AlignRight().Text("Đơn giá").FontSize(10).Bold();
                                    header.Cell().Element(CellStyle).AlignRight().Text("Thành tiền").FontSize(10).Bold();
                                });

                                // Dữ liệu từng dòng
                                foreach (var item in ChiTietHoaDon)
                                {
                                    table.Cell().Element(CellStyle).Text(item.Ten).FontSize(10);
                                    table.Cell().Element(CellStyle).AlignCenter().Text(item.SoLuong.ToString()).FontSize(10);
                                    table.Cell().Element(CellStyle).AlignRight().Text((item.DonGia ?? 0).ToString("N0")).FontSize(10);
                                    table.Cell().Element(CellStyle).AlignRight().Text((item.ThanhTien ?? 0).ToString("N0")).FontSize(10);
                                }

                                // Style cho từng ô
                                static IContainer CellStyle(IContainer container)
                                {
                                    return container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(2);
                                }
                            });

                            // ===== Tổng kết hóa đơn =====
                            col.Item().PaddingTop(8).AlignRight().Column(summary =>
                            {
                                summary.Item().Row(row =>
                                {
                                    row.RelativeItem().Text("Tạm tính:").FontSize(10);
                                    row.ConstantItem(90).AlignRight().Text($"{TongTien:N0} VNĐ").FontSize(10);
                                });
                                
                                // ✅ SỬA: Chỉ hiển thị khuyến mãi khi có giá trị > 0
                                if (KhuyenMai > 0)
                                {
                                    summary.Item().Row(row =>
                                    {
                                        row.RelativeItem().Text("Khuyến mãi:").FontSize(10);
                                        row.ConstantItem(90).AlignRight()
                                            .Text($"-{KhuyenMai:N0} VNĐ")
                                            .FontSize(10)
                                            .FontColor(Colors.Red.Medium);
                                    });
                                }
                                
                                // ✅ SỬA: Hiển thị tổng cộng (sau khuyến mãi)
                                summary.Item().PaddingTop(4).Row(row =>
                                {
                                    row.RelativeItem().Text("TỔNG CỘNG:").FontSize(12).Bold();
                                    row.ConstantItem(90).AlignRight()
                                        .Text($"{ThanhTienSauKhuyenMai:N0} VNĐ")  // ✅ SỬA: Dùng ThanhTienSauKhuyenMai
                                        .FontSize(12).Bold().FontColor(Colors.Blue.Medium);
                                });
                                
                                summary.Item().Row(row =>
                                {
                                    row.RelativeItem().Text("Khách đưa:").FontSize(10);
                                    row.ConstantItem(90).AlignRight().Text($"{KhachDua:N0} VNĐ").FontSize(10);
                                });
                                
                                summary.Item().Row(row =>
                                {
                                    row.RelativeItem().Text("Tiền thối lại:").FontSize(10);
                                    row.ConstantItem(90).AlignRight()
                                        .Text($"{TienThoiLai:N0} VNĐ")
                                        .FontSize(10)
                                        .FontColor(Colors.Green.Darken2);
                                });
                                
                                // ✅ SỬA: TIỀN PHẢI TRẢ hiển thị số tiền thực tế sau khuyến mãi
                                summary.Item().PaddingTop(4).Row(row =>
                                {
                                    row.RelativeItem().Text("TIỀN PHẢI TRẢ:").FontSize(12).Bold();
                                    row.ConstantItem(90).AlignRight()
                                        .Text($"{ThanhTienSauKhuyenMai:N0} VNĐ")  // ✅ SỬA: Dùng ThanhTienSauKhuyenMai
                                        .FontSize(12).Bold().FontColor(Colors.Red.Medium);
                                });
                            });

                            // ===== Lời cảm ơn =====
                            col.Item().PaddingTop(16).AlignCenter().Text("Cảm ơn quý khách và hẹn gặp lại!")
                                .FontSize(10).Italic().FontColor(Colors.Grey.Darken1);
                        });
                    });
                }).GeneratePdf(filePath);

                MessageBox.Show("Xuất PDF thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);

                // Gọi callback sau khi xuất PDF thành công (nếu có)
                OnInvoiceExported?.Invoke();

                // Đóng cửa sổ sau khi xuất PDF
                CloseWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xuất PDF: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Đóng cửa sổ hiện tại (cửa sổ đang active).
        /// </summary>
        private void CloseWindow()
        {
            Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive)?.Close();
        }

        #endregion

        #region ====== Khách hàng & Tiện ích ======

        /// <summary>
        /// Lấy tên loại khách lẻ từ database (dùng khi khách không có tên).
        /// </summary>
        private string GetTenLoaiKhachLe()
        {
            using var db = new QuanLiLinhKienContext();
            var khachLe = db.LoaiKhachHangs.FirstOrDefault(lkh => lkh.TenLoaiKhachHang.Contains("lẻ"));
            return khachLe?.TenLoaiKhachHang ?? "Khách lẻ";
        }

        /// <summary>
        /// Cập nhật tên khách hàng nếu chưa có (mặc định là "Khách lẻ").
        /// </summary>
        public void UpdateTenKhachHang()
        {
            TenKhachHang = string.IsNullOrEmpty(TenKhachHang) ? GetTenLoaiKhachLe() : TenKhachHang;
        }

        /// <summary>
        /// Cập nhật loại khách hàng dựa trên số lần mua và số lượng sản phẩm.
        /// </summary>
        private void CapNhatLoaiKhachHang(KhachHang khach, QuanLiLinhKienContext db, List<ChiTietHoaDonVM> chiTietHoaDon)
        {
            // Điều kiện khách sỉ: mua >= 5 sản phẩm và mỗi sản phẩm >= 5 cái
            if (chiTietHoaDon.Count(x => !x.IsService) >= 5 && chiTietHoaDon.Where(x => !x.IsService).All(x => x.SoLuong >= 5))
            {
                var loaiSi = db.LoaiKhachHangs.FirstOrDefault(l => l.TenLoaiKhachHang.Contains("sỉ"));
                if (loaiSi != null)
                    khach.MaLoaiKhachHang = loaiSi.MaLoaiKhachHang;
                return;
            }

            // Điều kiện khách thân thiết: số lần mua > 5
            if ((khach.SoLanMua ?? 0) > 5)
            {
                var loaiThanThiet = db.LoaiKhachHangs.FirstOrDefault(l => l.TenLoaiKhachHang.Contains("thân thiết"));
                if (loaiThanThiet != null)
                    khach.MaLoaiKhachHang = loaiThanThiet.MaLoaiKhachHang;
                return;
            }

            // Ngược lại là khách hàng mới
            var loaiMoi = db.LoaiKhachHangs.FirstOrDefault(l => l.TenLoaiKhachHang.Contains("mới"));
            if (loaiMoi != null)
                khach.MaLoaiKhachHang = loaiMoi.MaLoaiKhachHang;
        }

        /// <summary>
        /// Chuyển đổi danh sách chi tiết hiển thị sang danh sách chi tiết hóa đơn cho xuất PDF.
        /// </summary>
        public void SetChiTietHienThi(List<ChiTietHienThi> chiTietList)
        {
            ChiTietHoaDon = chiTietList.Select(item => new ChiTietHoaDonVM
            {
                Ten = item.Ten,
                SoLuong = item.SoLuong,
                DonGia = item.DonGia,
                ThanhTien = item.ThanhTien,
                IsService = item.IsService
            }).ToList();
        }

        #endregion
    }
}
using System;

namespace QuanLiBanLinhKien.CustomModels
{
    /// <summary>
    /// Model cho thống kê sản phẩm nhập kho
    /// </summary>
    public class ThongKeSanPhamItem
    {
        public int STT { get; set; }
        public string TenSanPham { get; set; } = "";
        public int SoLuongNhap { get; set; }
        public decimal GiaTri { get; set; }
    }

    /// <summary>
    /// Model cho thống kê nhà cung cấp
    /// </summary>
    public class ThongKeNhaCungCapItem
    {
        public int STT { get; set; }
        public string TenNhaCungCap { get; set; } = "";
        public int SoPhieuNhap { get; set; }
        public decimal TongGiaTri { get; set; }
    }

    /// <summary>
    /// Model cho top nhà cung cấp
    /// </summary>
    public class TopNhaCungCapItem
    {
        public int STT { get; set; }
        public string TenNhaCungCap { get; set; } = "";
        public int SoPhieuNhap { get; set; }
        public decimal TongGiaTri { get; set; }
    }

    /// <summary>
    /// Model cho dữ liệu biểu đồ giá trị nhập theo thời gian
    /// </summary>
    public class ChartGiaTriNhapItem
    {
        public DateTime NgayNhap { get; set; }
        public decimal GiaTri { get; set; }
    }
}
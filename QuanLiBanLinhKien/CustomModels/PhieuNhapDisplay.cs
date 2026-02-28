using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.CustomModels
{
    public class PhieuNhapDisplay
    {
        public int MaPhieuNhap { get; set; }
        public int MaNhaCungCap { get; set; }
        public string TenNhaCungCap { get; set; }
        public DateTime NgayNhap { get; set; }
        public decimal TongTien { get; set; }
        public int TongSoLuong { get; set; } // Tổng số lượng sản phẩm
        public string GhiChu { get; set; }   // Ghi chú phiếu nhập
    }
}

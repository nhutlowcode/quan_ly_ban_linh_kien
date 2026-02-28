using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.Models
{
    public class SanPhamNhapDisplay
    {
        public int? MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string TenLoaiSanPham { get; set; }
        public string TenDonVi { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal GiaBan { get; set; }
        public decimal TongTien { get; set; } // Thêm setter
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.CustomModels
{
    public class LichSuNhapHangItem
    {
        public int? MaNhaCungCap { get; set; } // Thêm dòng này
        public DateTime? NgayNhap { get; set; }
        public string TenSanPham { get; set; }
        public int? SoLuong { get; set; }
        public decimal? DonGia { get; set; }
        public decimal? GiaBan { get; set; }
        public string GhiChu { get; set; }
    }
}

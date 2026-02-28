using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.Models
{

    public class NhapKhoList
    {
        public int MaNhapKho { get; set; } // Thêm dòng này
        public string TenSanPham { get; set; }
        public string Loai { get; set; }
        public string NhaCungCap { get; set; }
        public int SoLuongNhap { get; set; }
        public decimal? GiaNhap { get; set; }
        public decimal? GiaBan { get; set; }
        public DateTime? NgayNhap { get; set; }
        public int TonKho { get; set; }
    }
}


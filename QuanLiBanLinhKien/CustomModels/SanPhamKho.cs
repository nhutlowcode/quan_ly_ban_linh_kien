using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.Models
{
    public class SanPhamKho
    {
        public string MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string Loai { get; set; }
        public int SoLuong { get; set; }
        public decimal GiaBan { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.Models
{
    public class TonKhoList
    {
        public string TenSanPham { get; set; }
        public int MaSanPham { get; set; }
        public string Loai { get; set; }
        public int TonKho { get; set; }
        public decimal? DonGia { get; set; }
        public decimal? GiaBan { get; set; }
        public int? MaNhaCungCap { get; set; }
        public string TenNhaCungCap { get; set; }
        public decimal GiaBanHienThi { get; set; }
    }
}

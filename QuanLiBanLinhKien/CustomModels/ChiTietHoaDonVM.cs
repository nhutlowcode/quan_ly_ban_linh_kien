using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.CustomModels
{
    public class ChiTietHoaDonVM
    {
        public int? MaSanPham { get; set; }
        public int? MaDichVu { get; set; }
        public string Ten { get; set; }
        public int? SoLuong { get; set; }
        public decimal? DonGia { get; set; }
        public decimal? ThanhTien { get; set; }

        public bool IsService { get; set; }
    }
}

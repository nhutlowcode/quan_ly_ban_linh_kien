using QuanLiBanLinhKien.ViewModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.Models
{
    public class SanPhamNhapMoi : BaseViewModel
    {
        public string TenSanPham { get; set; }
        public LoaiSanPham SelectedLoaiSanPham { get; set; }
        public DonViTinh SelectedDonViTinh { get; set; }
        public NhaCungCap SelectedNhaCungCap { get; set; }
        public int SoLuong { get; set; } // Thêm dòng này
        public decimal DonGia { get; set; }
        public decimal GiaBan { get; set; }
    }
}

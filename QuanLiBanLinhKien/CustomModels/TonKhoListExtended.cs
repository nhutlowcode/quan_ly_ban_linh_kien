using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using QuanLiBanLinhKien.Models;
using System.Windows.Media;

namespace QuanLiBanLinhKien.CustomModels
{
    public class TonKhoListExtended : TonKhoList
    {
        // Ngưỡng tồn kho thấp
        private const int LOW_STOCK_THRESHOLD = 5;
        
        // Thuộc tính mở rộng cho hiển thị
        public bool IsOutOfStock => TonKho <= 0;
        public bool IsLowStock => TonKho > 0 && TonKho <= LOW_STOCK_THRESHOLD;
        
        public string TrangThaiTonKho => IsOutOfStock ? "Hết hàng" : 
                                       IsLowStock ? $"Sắp hết ({TonKho})" : 
                                       $"Còn hàng ({TonKho})";
        
        public Brush TrangThaiMauSac => IsOutOfStock ? new SolidColorBrush(Color.FromRgb(229, 57, 53)) :  // Red
                                      IsLowStock ? new SolidColorBrush(Color.FromRgb(255, 152, 0)) :   // Orange
                                      new SolidColorBrush(Color.FromRgb(67, 160, 71));               // Green

        public double RowOpacity => IsOutOfStock ? 0.7 : 1.0;
        
        // Constructor nhận TonKhoList để chuyển đổi
        public TonKhoListExtended(TonKhoList original)
        {
            // Copy các thuộc tính từ TonKhoList gốc
            TenSanPham = original.TenSanPham;
            MaSanPham = original.MaSanPham;
            Loai = original.Loai;
            TonKho = original.TonKho;
            DonGia = original.DonGia;
            GiaBan = original.GiaBan;
            MaNhaCungCap = original.MaNhaCungCap;
            TenNhaCungCap = original.TenNhaCungCap;
            GiaBanHienThi = original.GiaBanHienThi;
        }
    }
}

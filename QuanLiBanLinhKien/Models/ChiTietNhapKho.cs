using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLiBanLinhKien.Models;

[Table("ChiTietNhapKho")]
public partial class ChiTietNhapKho
{
    [Key]
    public int MaChiTietNhapKho { get; set; }

    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }
    public int SoLuongDaBan { get; set; } // Cập nhật khi bán

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DonGia { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaBan { get; set; }

    public DateTime NgayNhap { get; set; }
    public bool? IsDeleted { get; set; }

    public int MaNhapKho { get; set; }

    [ForeignKey("MaNhapKho")]
    [InverseProperty("ChiTietNhapKhos")]
    public virtual NhapKho? NhapKho { get; set; }

    [ForeignKey("MaSanPham")]
    [InverseProperty("ChiTietNhapKhos")]
    public virtual SanPham? SanPham { get; set; }
}

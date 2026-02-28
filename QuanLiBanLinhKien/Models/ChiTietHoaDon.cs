using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("ChiTietHoaDon")]
public partial class ChiTietHoaDon
{
    [Key]
    public int MaChiTietHoaDon { get; set; }

    public int MaHoaDon { get; set; }
    public int MaSanPham { get; set; }
    public int MaChiTietNhapKho { get; set; } // Lô xuất kho

    public int SoLuong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaBan { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? GiamGia { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ThanhTien { get; set; } // Lưu tổng tiền dòng này

    public bool? IsDeleted { get; set; }

    [ForeignKey("MaHoaDon")]
    [InverseProperty("ChiTietHoaDons")]
    public virtual HoaDon? MaHoaDonNavigation { get; set; }

    [ForeignKey("MaSanPham")]
    [InverseProperty("ChiTietHoaDons")]
    public virtual SanPham? MaSanPhamNavigation { get; set; }
}

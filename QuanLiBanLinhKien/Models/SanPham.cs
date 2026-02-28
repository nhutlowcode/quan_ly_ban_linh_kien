using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("SanPham")]
public partial class SanPham
{
    [Key]
    public int MaSanPham { get; set; }

    [StringLength(100)]
    public string? TenSanPham { get; set; }

    public int? MaLoaiSanPham { get; set; }

    [StringLength(255)]
    public string? HinhAnh { get; set; }

    [StringLength(100)]
    public string? MoTa { get; set; }

    public int? MaDonVi { get; set; }

    public int? MaNhaCungCap { get; set; }

    [StringLength(50)]
    public string? MaVach { get; set; }

    [StringLength(100)]
    public string? MaQR { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? GiaBan { get; set; } // Thêm dòng này

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; } = new List<ChiTietHoaDon>();

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<Kho> Khos { get; set; } = new List<Kho>();

    [ForeignKey("MaDonVi")]
    [InverseProperty("SanPhams")]
    public virtual DonViTinh? MaDonViNavigation { get; set; }

    [ForeignKey("MaLoaiSanPham")]
    [InverseProperty("SanPhams")]
    public virtual LoaiSanPham? MaLoaiSanPhamNavigation { get; set; }

    [ForeignKey("MaNhaCungCap")]
    [InverseProperty("SanPhams")]
    public virtual NhaCungCap? MaNhaCungCapNavigation { get; set; }

    //[InverseProperty("MaSanPhamNavigation")]
    //public virtual ICollection<NhapKho> NhapKhos { get; set; } = new List<NhapKho>();

    [InverseProperty("SanPham")]
    public virtual ICollection<ChiTietNhapKho> ChiTietNhapKhos { get; set; } = new List<ChiTietNhapKho>();

    [NotMapped]
    public int TonKho { get; set; }
}

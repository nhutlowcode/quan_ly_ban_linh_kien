using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("HoaDon")]
public partial class HoaDon
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int MaHoaDon { get; set; }

    public int? MaKhachHang { get; set; }

    public int? MaNhanVien { get; set; }

    public int? MaKhuyenMai { get; set; }

    public DateTime NgayLapHoaDon { get; set; } 

    [StringLength(50)]
    public string? TrangThai { get; set; }

    [StringLength(255)]
    public string? GhiChu { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? TongTien { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? KhachDua { get; set; }

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaHoaDonNavigation")]
    public virtual ICollection<ChiTietHoaDon_DichVu> ChiTietHoaDon_DichVus { get; set; } = new List<ChiTietHoaDon_DichVu>();

    [InverseProperty("MaHoaDonNavigation")]
    public virtual ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; } = new List<ChiTietHoaDon>();

    [ForeignKey("MaKhachHang")]
    [InverseProperty("HoaDons")]
    public virtual KhachHang? MaKhachHangNavigation { get; set; }

    [ForeignKey("MaKhuyenMai")]
    [InverseProperty("HoaDons")]
    public virtual KhuyenMai? MaKhuyenMaiNavigation { get; set; }

    [ForeignKey("MaNhanVien")]
    [InverseProperty("HoaDons")]
    public virtual NhanVien? MaNhanVienNavigation { get; set; }
}




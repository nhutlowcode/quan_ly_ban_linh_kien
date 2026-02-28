using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("KhuyenMai")]
public partial class KhuyenMai
{
    [Key]
    public int MaKhuyenMai { get; set; }

    [StringLength(100)]
    public string? TenKhuyenMai { get; set; }

    public DateOnly? NgayBatDau { get; set; }

    public DateOnly? NgayKetThuc { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? PhanTraGiam { get; set; }

    [StringLength(255)]
    public string? MoTa { get; set; }

    public bool? IsDeleted { get; set; }

    // Thêm trường MaLoaiKhachHang để áp dụng khuyến mãi theo loại khách hàng
    public int? MaLoaiKhachHang { get; set; }

    // Navigation property (nếu có bảng LoaiKhachHang)
    [ForeignKey("MaLoaiKhachHang")]
    [InverseProperty("KhuyenMais")]
    public virtual LoaiKhachHang? MaLoaiKhachHangNavigation { get; set; }

    [InverseProperty("MaKhuyenMaiNavigation")]
    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    [NotMapped]
    public string? TrangThai { get; set; }

    [NotMapped]
    public string? LoaiKhachHang { get; set; }

    [NotMapped]
    public decimal? MucGiam
    {
        get => PhanTraGiam;
        set => PhanTraGiam = value;
    }
}

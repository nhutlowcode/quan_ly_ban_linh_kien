using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("KhachHang")]
[Index("SoDienThoai", Name = "UQ__KhachHan__0389B7BD7A15159B", IsUnique = true)]
[Index("Email", Name = "UQ__KhachHan__A9D1053404726D51", IsUnique = true)]
public partial class KhachHang 
{
    [Key]
    public int MaKhachHang { get; set; }

    [StringLength(100)]
    public string? HoTenKhachHang { get; set; }

    [StringLength(10)]
    public string? GioiTinh { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string? SoDienThoai { get; set; }

    [StringLength(255)]
    public string? DiaChi { get; set; }

    public int? MaLoaiKhachHang { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? Email { get; set; }

    public int? SoLanMua { get; set; }

    public bool? LaKhachHangThanThiet { get; set; }

    public bool? IsDeleted { get; set; }

    [NotMapped]
    public decimal TongDoanhSo { get; set; }

    [InverseProperty("MaKhachHangNavigation")]
    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    [ForeignKey("MaLoaiKhachHang")]
    [InverseProperty("KhachHangs")]
    public virtual LoaiKhachHang? MaLoaiKhachHangNavigation { get; set; }

   
}

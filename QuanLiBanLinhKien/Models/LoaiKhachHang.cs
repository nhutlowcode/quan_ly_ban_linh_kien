using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("LoaiKhachHang")]
public partial class LoaiKhachHang
{
    [Key]
    public int MaLoaiKhachHang { get; set; }

    [StringLength(100)]
    public string? TenLoaiKhachHang { get; set; }

    [StringLength(255)]
    public string? MoTa { get; set; }

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaLoaiKhachHangNavigation")]
    public virtual ICollection<KhachHang> KhachHangs { get; set; } = new List<KhachHang>();

    [InverseProperty("MaLoaiKhachHangNavigation")]
    public virtual ICollection<KhuyenMai> KhuyenMais { get; set; } = new List<KhuyenMai>();
}

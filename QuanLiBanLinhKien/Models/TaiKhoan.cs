using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("TaiKhoan")]
public partial class TaiKhoan
{
    [Key]
    [StringLength(50)]
    public string TenDangNhap { get; set; } = null!;

    [StringLength(255)]
    public string? MatKhau { get; set; }

    public int? MaVaiTro { get; set; }

    public int? MaNhanVien { get; set; } // Thêm trường mã nhân viên

    public bool? IsDeleted { get; set; }

    [ForeignKey("MaVaiTro")]
    [InverseProperty("TaiKhoans")]
    public virtual VaiTro? MaVaiTroNavigation { get; set; }

    [ForeignKey("MaNhanVien")]
    [InverseProperty("TaiKhoans")]
    public virtual NhanVien? MaNhanVienNavigation { get; set; } // Thêm thuộc tính điều hướng
}
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("ChiTietHoaDon_DichVu")]
public partial class ChiTietHoaDon_DichVu
{
    [Key]
    public int MaChiTietHoaDonDV { get; set; }

    public int? MaHoaDon { get; set; }

    public int? MaDichVu { get; set; }

    public int? SoLuong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? DonGia { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? GiamGia { get; set; }

    public bool? IsDeleted { get; set; }

    [ForeignKey("MaDichVu")]
    [InverseProperty("ChiTietHoaDon_DichVus")]
    public virtual DichVu? MaDichVuNavigation { get; set; }

    [ForeignKey("MaHoaDon")]
    [InverseProperty("ChiTietHoaDon_DichVus")]
    public virtual HoaDon? MaHoaDonNavigation { get; set; }

    
}

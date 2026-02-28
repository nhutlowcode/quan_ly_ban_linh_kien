using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("DichVu")]
public partial class DichVu
{
    [Key]
    public int MaDichVu { get; set; }

    [StringLength(100)]
    public string? TenDichVu { get; set; }

    public int? MaLoaiDichVu { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? DonGia { get; set; }

    [StringLength(255)]
    public string? MoTa { get; set; }

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaDichVuNavigation")]
    public virtual ICollection<ChiTietHoaDon_DichVu> ChiTietHoaDon_DichVus { get; set; } = new List<ChiTietHoaDon_DichVu>();

    [ForeignKey("MaLoaiDichVu")]
    [InverseProperty("DichVus")]
    public virtual LoaiDichVu? MaLoaiDichVuNavigation { get; set; }
}

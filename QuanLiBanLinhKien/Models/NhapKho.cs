using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("NhapKho")]
public partial class NhapKho
{
    [Key]
    public int MaNhapKho { get; set; }

    public int? MaNhaCungCap { get; set; }

    public DateOnly? NgayNhap { get; set; }

    [StringLength(255)]
    public string? GhiChu { get; set; }

    public bool? IsDeleted { get; set; }

    [ForeignKey("MaNhaCungCap")]
    [InverseProperty("NhapKhos")]
    public virtual NhaCungCap? MaNhaCungCapNavigation { get; set; }

    [InverseProperty("NhapKho")]
    public virtual ICollection<ChiTietNhapKho> ChiTietNhapKhos { get; set; } = new List<ChiTietNhapKho>();
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("LoaiDichVu")]
public partial class LoaiDichVu
{
    [Key]
    public int MaLoaiDichVu { get; set; }

    [StringLength(100)]
    public string? TenLoaiDichVu { get; set; }

    [StringLength(255)]
    public string? MoTa { get; set; }

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaLoaiDichVuNavigation")]
    public virtual ICollection<DichVu> DichVus { get; set; } = new List<DichVu>();
}

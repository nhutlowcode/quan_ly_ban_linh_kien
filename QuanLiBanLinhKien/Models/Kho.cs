using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("Kho")]
public partial class Kho
{
    [Key]
    public int MaKho { get; set; }

    public int? MaSanPham { get; set; }

    public int? TonKho { get; set; }

    public DateOnly? NgayCapNhat { get; set; }

    public bool? IsDeleted { get; set; }

    [ForeignKey("MaSanPham")]
    [InverseProperty("Khos")]
    public virtual SanPham? MaSanPhamNavigation { get; set; }
}

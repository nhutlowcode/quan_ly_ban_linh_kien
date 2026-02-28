using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using QuanLiBanLinhKien.ViewModel;

namespace QuanLiBanLinhKien.Models;

[Table("DonViTinh")]
public partial class DonViTinh : BaseViewModel
{
    [Key]
    public int MaDonVi { get; set; }

    [StringLength(50)]

    private string? _tenDonVi;

    public string? TenDonVi { get => _tenDonVi; set { _tenDonVi = value; OnPropertyChanged(); } }

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaDonViNavigation")]
    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}

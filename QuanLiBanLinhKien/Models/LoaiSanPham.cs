using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("LoaiSanPham")]
public partial class LoaiSanPham : INotifyPropertyChanged
{
    [Key]
    public int MaLoaiSanPham { get; set; }

    private string? _tenLoaiSanPham;
    [StringLength(100)]
    public string? TenLoaiSanPham
    {
        get => _tenLoaiSanPham;
        set { _tenLoaiSanPham = value; OnPropertyChanged(); }
    }

    private string? _moTa;
    [StringLength(255)]
    public string? MoTa
    {
        get => _moTa;
        set { _moTa = value; OnPropertyChanged(); }
    }

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaLoaiSanPhamNavigation")]
    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("NhaCungCap")]
[Index("SoDienThoai", Name = "UQ__NhaCungC__0389B7BDCA297E0D", IsUnique = true)]
[Index("Email", Name = "UQ__NhaCungC__A9D1053406DD469D", IsUnique = true)]
public partial class NhaCungCap : INotifyPropertyChanged
{
    [Key]
    public int MaNhaCungCap { get; set; }

    private string? _tenNhaCungCap;
    [StringLength(100)]
    public string? TenNhaCungCap
    {
        get => _tenNhaCungCap;
        set { _tenNhaCungCap = value; OnPropertyChanged(); }
    }

    private string? _nguoiLienHe;
    [StringLength(100)]
    public string? NguoiLienHe
    {
        get => _nguoiLienHe;
        set { _nguoiLienHe = value; OnPropertyChanged(); }
    }

    private string? _soDienThoai;
    [StringLength(15)]
    [Unicode(false)]
    public string? SoDienThoai
    {
        get => _soDienThoai;
        set { _soDienThoai = value; OnPropertyChanged(); }
    }

    private string? _email;
    [StringLength(100)]
    [Unicode(false)]
    public string? Email
    {
        get => _email;
        set { _email = value; OnPropertyChanged(); }
    }

    private string? _diaChi;
    [StringLength(255)]
    public string? DiaChi
    {
        get => _diaChi;
        set { _diaChi = value; OnPropertyChanged(); }
    }

    private string? _thongTinThem;
    [StringLength(255)]
    public string? ThongTinThem
    {
        get => _thongTinThem;
        set { _thongTinThem = value; OnPropertyChanged(); }
    }

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaNhaCungCapNavigation")]
    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();

    [InverseProperty("MaNhaCungCapNavigation")]
    public virtual ICollection<NhapKho> NhapKhos { get; set; } = new List<NhapKho>();

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

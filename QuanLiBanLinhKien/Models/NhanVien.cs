using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLiBanLinhKien.Models;

[Table("NhanVien")] 
[Index("SoDienThoai", Name = "UQ__NhanVien__0389B7BD9C0B0546", IsUnique = true)]
[Index("Email", Name = "UQ__NhanVien__A9D10534ED3DABA9", IsUnique = true)]
public partial class NhanVien : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    [Key]
    public int MaNhanVien { get; set; }

    private string? _hoTenNhanVien;
    [StringLength(100)]
    public string? HoTenNhanVien
    {
        get => _hoTenNhanVien;
        set
        {
            if (_hoTenNhanVien != value)
            {
                _hoTenNhanVien = value;
                OnPropertyChanged(nameof(HoTenNhanVien));
            }
        }
    }

    private int? _maVaiTro;
    public int? MaVaiTro
    {
        get => _maVaiTro;
        set
        {
            if (_maVaiTro != value)
            {
                _maVaiTro = value;
                OnPropertyChanged(nameof(MaVaiTro));
            }
        }
    }

    private string? _soDienThoai;
    [StringLength(15)]
    [Unicode(false)]
    public string? SoDienThoai
    {
        get => _soDienThoai;
        set
        {
            if (_soDienThoai != value)
            {
                _soDienThoai = value;
                OnPropertyChanged(nameof(SoDienThoai));
            }
        }
    }

    private string? _email;
    [StringLength(100)]
    [Unicode(false)]
    public string? Email
    {
        get => _email;
        set
        {
            if (_email != value)
            {
                _email = value;
                OnPropertyChanged(nameof(Email));
            }
        }
    }

    private string? _diaChi;
    [StringLength(255)]
    public string? DiaChi
    {
        get => _diaChi;
        set
        {
            if (_diaChi != value)
            {
                _diaChi = value;
                OnPropertyChanged(nameof(DiaChi));
            }
        }
    }

    private DateOnly? _ngaySinh;
    public DateOnly? NgaySinh
    {
        get => _ngaySinh;
        set
        {
            if (_ngaySinh != value)
            {
                _ngaySinh = value;
                OnPropertyChanged(nameof(NgaySinh));
            }
        }
    }

    [NotMapped]
    public DateTime? NgaySinhDateTime { get; set; }

    private string? _gioiTinh;
    [StringLength(10)]
    public string? GioiTinh
    {
        get => _gioiTinh;
        set
        {
            if (_gioiTinh != value)
            {
                _gioiTinh = value;
                OnPropertyChanged(nameof(GioiTinh));
            }
        }
    }

    private string? _anh;
    public string? Anh
    {
        get => _anh;
        set
        {
            if (_anh != value)
            {
                _anh = value;
                OnPropertyChanged(nameof(Anh));
            }
        }
    }

    public bool? IsDeleted { get; set; }

    [InverseProperty("MaNhanVienNavigation")]
    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    [InverseProperty("MaNhanVienNavigation")]
    public virtual ICollection<TaiKhoan> TaiKhoans { get; set; } = new List<TaiKhoan>();

    [ForeignKey("MaVaiTro")]
    [InverseProperty("NhanViens")]
    public virtual VaiTro? MaVaiTroNavigation { get; set; }
}

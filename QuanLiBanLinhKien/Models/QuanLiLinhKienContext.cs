using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;


namespace QuanLiBanLinhKien.Models;

public partial class QuanLiLinhKienContext : DbContext
{
    public QuanLiLinhKienContext()
    {
    }

    public QuanLiLinhKienContext(DbContextOptions<QuanLiLinhKienContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ChiTietHoaDon> ChiTietHoaDons { get; set; }

    public virtual DbSet<ChiTietHoaDon_DichVu> ChiTietHoaDon_DichVus { get; set; }

    public virtual DbSet<ChiTietNhapKho> ChiTietNhapKhos { get; set; }

    public virtual DbSet<DichVu> DichVus { get; set; }

    public virtual DbSet<DonViTinh> DonViTinhs { get; set; }

    public virtual DbSet<HoaDon> HoaDons { get; set; }

    public virtual DbSet<KhachHang> KhachHangs { get; set; }

    public virtual DbSet<Kho> Khos { get; set; }

    public virtual DbSet<KhuyenMai> KhuyenMais { get; set; }

    public virtual DbSet<LoaiDichVu> LoaiDichVus { get; set; }

    public virtual DbSet<LoaiKhachHang> LoaiKhachHangs { get; set; }

    public virtual DbSet<LoaiSanPham> LoaiSanPhams { get; set; }

    public virtual DbSet<NhaCungCap> NhaCungCaps { get; set; }

    public virtual DbSet<NhanVien> NhanViens { get; set; }

    public virtual DbSet<NhapKho> NhapKhos { get; set; }

    public virtual DbSet<SanPham> SanPhams { get; set; }

    public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }

    public virtual DbSet<VaiTro> VaiTros { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer("Server=.;Database=QuanLiBanLinhKienDB;Trusted_Connection=True;TrustServerCertificate=True");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChiTietHoaDon>(entity =>
        {
            entity.HasKey(e => e.MaChiTietHoaDon).HasName("PK__ChiTietH__CFF2C4269EB36EB0");

            entity.Property(e => e.MaChiTietHoaDon).ValueGeneratedOnAdd();
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MaHoaDonNavigation).WithMany(p => p.ChiTietHoaDons).HasConstraintName("FK__ChiTietHo__MaHoa__76969D2E");

            //entity.HasOne(d => d.MaNhapKhoNavigation)
            //    .WithMany(p => p.ChiTietHoaDons)
            //    .HasForeignKey(d => d.MaNhapKho)
            //    .HasConstraintName("FK_ChiTietHoaDon_NhapKho");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.ChiTietHoaDons).HasConstraintName("FK__ChiTietHo__MaSan__778AC167");
        });

        modelBuilder.Entity<ChiTietHoaDon_DichVu>(entity =>
        {
            entity.HasKey(e => e.MaChiTietHoaDonDV).HasName("PK__ChiTietH__10421613E8776C93");

            entity.Property(e => e.MaChiTietHoaDonDV).ValueGeneratedOnAdd();

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MaDichVuNavigation).WithMany(p => p.ChiTietHoaDon_DichVus).HasConstraintName("FK__ChiTietHo__MaDic__7E37BEF6");

            entity.HasOne(d => d.MaHoaDonNavigation).WithMany(p => p.ChiTietHoaDon_DichVus).HasConstraintName("FK__ChiTietHo__MaHoa__7D439ABD");
        });

        modelBuilder.Entity<DichVu>(entity =>
        {
            entity.HasKey(e => e.MaDichVu).HasName("PK__DichVu__C0E6DE8F7A8DEA25");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MaLoaiDichVuNavigation).WithMany(p => p.DichVus).HasConstraintName("FK__DichVu__MaLoaiDi__5070F446");
        });

        modelBuilder.Entity<DonViTinh>(entity =>
        {
            entity.HasKey(e => e.MaDonVi).HasName("PK__DonViTin__DDA5A6CF2F8A00F1");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        modelBuilder.Entity<HoaDon>(entity =>
        {
            entity.HasKey(e => e.MaHoaDon).HasName("PK__HoaDon__835ED13B5C56D711");

            entity.Property(e => e.MaHoaDon).ValueGeneratedOnAdd(); // hoặc có thể bỏ dòng này, EF sẽ tự nhận diện từ attribute

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MaKhachHangNavigation).WithMany(p => p.HoaDons).HasConstraintName("FK__HoaDon__MaKhachH__70DDC3D8");

            entity.HasOne(d => d.MaKhuyenMaiNavigation).WithMany(p => p.HoaDons).HasConstraintName("FK__HoaDon__MaKhuyen__72C60C4A");

            entity.HasOne(d => d.MaNhanVienNavigation).WithMany(p => p.HoaDons).HasConstraintName("FK__HoaDon__MaNhanVi__71D1E811");
        });

        modelBuilder.Entity<KhachHang>(entity =>
        {
            entity.HasKey(e => e.MaKhachHang).HasName("PK__KhachHan__88D2F0E59017E204");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.LaKhachHangThanThiet).HasDefaultValue(false);
            entity.Property(e => e.SoLanMua).HasDefaultValue(0);

            entity.HasOne(d => d.MaLoaiKhachHangNavigation).WithMany(p => p.KhachHangs).HasConstraintName("FK__KhachHang__MaLoa__5629CD9C");
        });

        modelBuilder.Entity<Kho>(entity =>
        {
            entity.HasKey(e => e.MaKho).HasName("PK__Kho__3BDA9350C8A9F829");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.Khos).HasConstraintName("FK__Kho__MaSanPham__693CA210");
        });

        modelBuilder.Entity<KhuyenMai>(entity =>
        {
            entity.HasKey(e => e.MaKhuyenMai).HasName("PK__KhuyenMa__6F56B3BDC082C924");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        modelBuilder.Entity<LoaiDichVu>(entity =>
        {
            entity.HasKey(e => e.MaLoaiDichVu).HasName("PK__LoaiDich__E1C248AEE97B0D4F");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        modelBuilder.Entity<LoaiKhachHang>(entity =>
        {
            entity.HasKey(e => e.MaLoaiKhachHang).HasName("PK__LoaiKhac__6975E7AE675A2FD6");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        modelBuilder.Entity<LoaiSanPham>(entity =>
        {
            entity.HasKey(e => e.MaLoaiSanPham).HasName("PK__LoaiSanP__ECCF699FD7DBBB24");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        modelBuilder.Entity<NhaCungCap>(entity =>
        {
            entity.HasKey(e => e.MaNhaCungCap).HasName("PK__NhaCungC__53DA9205BAB14659");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        modelBuilder.Entity<NhanVien>(entity =>
        {
            entity.HasKey(e => e.MaNhanVien).HasName("PK__NhanVien__77B2CA476E49A77F");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MaVaiTroNavigation).WithMany(p => p.NhanViens).HasConstraintName("FK__NhanVien__MaVaiT__5DCAEF64");
        });

        modelBuilder.Entity<NhapKho>(entity =>
        {
            entity.HasKey(e => e.MaNhapKho).HasName("PK__NhapKho__B0602950CA210C8B");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            //entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.NhapKhos).HasConstraintName("FK__NhapKho__MaSanPh__656C112C");
        });

        modelBuilder.Entity<SanPham>(entity =>
        {
            entity.HasKey(e => e.MaSanPham).HasName("PK__SanPham__FAC7442D4050B614");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MaDonViNavigation).WithMany(p => p.SanPhams).HasConstraintName("FK__SanPham__MaDonVi__4BAC3F29");

            entity.HasOne(d => d.MaLoaiSanPhamNavigation).WithMany(p => p.SanPhams).HasConstraintName("FK__SanPham__MaLoaiS__4AB81AF0");

            entity.HasOne(d => d.MaNhaCungCapNavigation).WithMany(p => p.SanPhams).HasConstraintName("FK__SanPham__MaNhaCu__4CA06362");
        });

        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.HasKey(e => e.TenDangNhap).HasName("PK__TaiKhoan__55F68FC13C88A225");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MaVaiTroNavigation).WithMany(p => p.TaiKhoans).HasConstraintName("FK__TaiKhoan__MaVaiT__619B8048");
        });

        modelBuilder.Entity<VaiTro>(entity =>
        {
            entity.HasKey(e => e.MaVaiTro).HasName("PK__VaiTro__C24C41CF5B4153E5");

            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

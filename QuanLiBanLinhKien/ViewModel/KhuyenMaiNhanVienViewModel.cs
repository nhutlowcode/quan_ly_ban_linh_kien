using System;
using System.Collections.ObjectModel;
using System.Linq;
using QuanLiBanLinhKien.Models;
using Microsoft.EntityFrameworkCore;
using System.Windows.Input;
using System.Windows;
using CommunityToolkit.Mvvm.Messaging;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel khuyến mãi dành cho nhân viên - chỉ xem, không thêm/sửa/xóa
    /// </summary>
    public class KhuyenMaiNhanVienViewModel : BaseViewModel
    {
        #region ================== Properties ==================

        // Danh sách khuyến mãi hiển thị (chỉ đọc cho nhân viên)
        private ObservableCollection<KhuyenMai> _khuyenMaiList;
        public ObservableCollection<KhuyenMai> KhuyenMaiList
        {
            get => _khuyenMaiList;
            set => SetProperty(ref _khuyenMaiList, value);
        }

        // Khuyến mãi được chọn để xem chi tiết
        private KhuyenMai? _selectedKhuyenMai;
        public KhuyenMai? SelectedKhuyenMai
        {
            get => _selectedKhuyenMai;
            set => SetProperty(ref _selectedKhuyenMai, value);
        }

        // Từ khóa tìm kiếm
        private string _searchKeyword;
        public string SearchKeyword
        {
            get => _searchKeyword;
            set
            {
                if (SetProperty(ref _searchKeyword, value))
                    FilterPromotions();
            }
        }

        // Lọc theo trạng thái
        private string _filterStatus = "Tất cả";
        public string FilterStatus
        {
            get => _filterStatus;
            set
            {
                if (SetProperty(ref _filterStatus, value))
                    FilterPromotions();
            }
        }

        // Danh sách khuyến mãi đầy đủ (chưa lọc)
        private ObservableCollection<KhuyenMai> _allKhuyenMaiList = new();

        #endregion

        #region ================== Commands ==================

        public ICommand RefreshCommand { get; }
        public ICommand ViewDetailsCommand { get; }

        #endregion

        #region ================== Constructor ==================

        public KhuyenMaiNhanVienViewModel()
        {
            LoadKhuyenMaiList();

            // Khởi tạo commands (chỉ xem, không chỉnh sửa)
            RefreshCommand = new RelayCommand(LoadKhuyenMaiList);
            ViewDetailsCommand = new RelayCommand<KhuyenMai>(ViewPromotionDetails);

            // Đăng ký nhận message khi khuyến mãi thay đổi
            WeakReferenceMessenger.Default.Register<PromotionChangedMessage>(this, (r, m) =>
            {
                LoadKhuyenMaiList();
            });
        }

        #endregion

        #region ================== Methods ==================

        /// <summary>
        /// Load danh sách khuyến mãi hiện tại
        /// </summary>
        private void LoadKhuyenMaiList()
        {
            try
            {
                using var db = new QuanLiLinhKienContext();
                
                var list = db.KhuyenMais
                    .Include(km => km.MaLoaiKhachHangNavigation)
                    .Where(km => km.IsDeleted == null || km.IsDeleted == false)
                    .ToList();

                // ✅ SỬA: Cập nhật trạng thái TRƯỚC khi thêm vào collection
                foreach (var km in list)
                {
                    // 🔧 QUAN TRỌNG: Tính trạng thái dựa vào ngày hiện tại
                    km.TrangThai = GetTrangThai(km.NgayBatDau, km.NgayKetThuc);
                    
                    // Xác định loại khách hàng - bao gồm "Tất cả khách hàng"
                    km.LoaiKhachHang = km.MaLoaiKhachHang == null
                        ? "Tất cả khách hàng"  // ← Khuyến mãi áp dụng cho tất cả
                        : km.MaLoaiKhachHangNavigation?.TenLoaiKhachHang ?? "Không xác định";
                    
                    km.MucGiam = km.PhanTraGiam;
                    km.MoTa = km.MoTa ?? string.Empty;
                }

                _allKhuyenMaiList = new ObservableCollection<KhuyenMai>(list);
                FilterPromotions();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải danh sách khuyến mãi: {ex.Message}", "Lỗi", 
                               MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Lọc khuyến mãi theo từ khóa và trạng thái với sắp xếp đúng
        /// </summary>
        private void FilterPromotions()
        {
            if (_allKhuyenMaiList == null) return;

            // ✅ SỬA: Cập nhật trạng thái real-time cho tất cả khuyến mãi
            foreach (var km in _allKhuyenMaiList)
            {
                km.TrangThai = GetTrangThai(km.NgayBatDau, km.NgayKetThuc);
            }

            var filtered = _allKhuyenMaiList.Where(km =>
                // Tìm kiếm theo tên
                (string.IsNullOrWhiteSpace(SearchKeyword) ||
                 (km.TenKhuyenMai?.IndexOf(SearchKeyword, StringComparison.OrdinalIgnoreCase) >= 0)) &&
                
                // Lọc theo trạng thái
                (FilterStatus == "Tất cả" || km.TrangThai == FilterStatus)
            );

            // ✅ SỬA: Sắp xếp theo thứ tự ưu tiên: Đang diễn ra -> Sắp diễn ra -> Đã kết thúc
            var sortedList = filtered
                .OrderBy(km => GetStatusPriority(km.TrangThai))  // Sắp xếp theo độ ưu tiên trạng thái
                .ThenBy(km => km.NgayBatDau)                     // Rồi theo ngày bắt đầu
                .ToList();

            KhuyenMaiList = new ObservableCollection<KhuyenMai>(sortedList);
        }

        /// <summary>
        /// Xác định độ ưu tiên sắp xếp theo trạng thái
        /// </summary>
        private int GetStatusPriority(string? trangThai)
        {
            return trangThai switch
            {
                "Đang diễn ra" => 1,    // Ưu tiên cao nhất
                "Sắp diễn ra" => 2,     // Ưu tiên thứ 2
                "Đã kết thúc" => 3,     // Ưu tiên thấp nhất
                _ => 4                  // Các trạng thái khác
            };
        }

        /// <summary>
        /// Xem chi tiết khuyến mãi (popup chỉ đọc)
        /// </summary>
        private void ViewPromotionDetails(KhuyenMai? km)
        {
            if (km == null) return;

            var message = $"Tên: {km.TenKhuyenMai}\n" +
                         $"Mức giảm: {km.PhanTraGiam}%\n" +
                         $"Từ ngày: {km.NgayBatDau:dd/MM/yyyy}\n" +
                         $"Đến ngày: {km.NgayKetThuc:dd/MM/yyyy}\n" +
                         $"Áp dụng: {km.LoaiKhachHang}\n" +
                         $"Trạng thái: {km.TrangThai}\n" +
                         $"Mô tả: {km.MoTa}";

            MessageBox.Show(message, $"Chi tiết khuyến mãi #{km.MaKhuyenMai}", 
                           MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// Xác định trạng thái khuyến mãi - SỬA LẠI LOGIC
        /// </summary>
        private string GetTrangThai(DateOnly? ngayBatDau, DateOnly? ngayKetThuc)
        {
            if (ngayBatDau == null || ngayKetThuc == null)
                return "Không xác định";

            var today = DateOnly.FromDateTime(DateTime.Now);
            
            // 🔧 DEBUG: In ra để kiểm tra
            System.Diagnostics.Debug.WriteLine($"Today: {today}, Start: {ngayBatDau}, End: {ngayKetThuc}");
            
            if (today < ngayBatDau) 
            {
                return "Sắp diễn ra";
            }
            else if (today > ngayKetThuc) 
            {
                return "Đã kết thúc";
            }
            else 
            {
                return "Đang diễn ra";
            }
        }

        #endregion
    }
}
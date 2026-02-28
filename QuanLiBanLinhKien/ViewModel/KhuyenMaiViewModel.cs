using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.ComponentModel;
using QuanLiBanLinhKien.Models;
using Microsoft.EntityFrameworkCore;
using System.Windows.Input;
using System.Windows;
using CommunityToolkit.Mvvm.Messaging;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel quản lý nghiệp vụ khuyến mãi: thêm, sửa, xóa, lọc, tìm kiếm, binding popup, trạng thái, loại khách hàng.
    /// </summary>
    public class KhuyenMaiViewModel : BaseViewModel
    {
        #region ================== Danh sách khuyến mãi & loại khách hàng ==================

        // Danh sách khuyến mãi hiển thị trên UI (sau khi lọc)
        private ObservableCollection<KhuyenMai> _khuyenMaiList;
        public ObservableCollection<KhuyenMai> KhuyenMaiList
        {
            get => _khuyenMaiList;
            set => SetProperty(ref _khuyenMaiList, value);
        }

        // Danh sách loại khách hàng dùng cho filter và thêm/sửa khuyến mãi
        public ObservableCollection<string> LoaiKhachHangList { get; set; } = new();

        // Danh sách khuyến mãi đầy đủ (chưa lọc)
        private ObservableCollection<KhuyenMai> _allKhuyenMaiList = new();

        // ✅ THÊM: Danh sách loại khách hàng cho Add/Edit (không có "Tất cả")
        public ObservableCollection<string> LoaiKhachHangForAddEdit { get; set; } = new();

        #endregion

        #region ================== Thêm khuyến mãi (popup) ==================

        // Model khuyến mãi mới (dùng cho binding popup thêm)
        private KhuyenMai _newKhuyenMai = new KhuyenMai();
        public KhuyenMai NewKhuyenMai
        {
            get => _newKhuyenMai;
            set => SetProperty(ref _newKhuyenMai, value);
        }

        // Ngày bắt đầu (DatePicker) cho popup thêm (dùng DateTime? để binding với DatePicker)
        private DateTime? _newNgayBatDauDateTime;
        public DateTime? NewNgayBatDauDateTime
        {
            get => _newNgayBatDauDateTime;
            set
            {
                if (SetProperty(ref _newNgayBatDauDateTime, value))
                    NewKhuyenMai.NgayBatDau = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
            }
        }

        // Ngày kết thúc (DatePicker) cho popup thêm
        private DateTime? _newNgayKetThucDateTime;
        public DateTime? NewNgayKetThucDateTime
        {
            get => _newNgayKetThucDateTime;
            set
            {
                if (SetProperty(ref _newNgayKetThucDateTime, value))
                    NewKhuyenMai.NgayKetThuc = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
            }
        }

        // Loại khách hàng được chọn khi thêm khuyến mãi
        private string _selectedLoaiKhachHangForAdd = "Tất cả";
        public string SelectedLoaiKhachHangForAdd
        {
            get => _selectedLoaiKhachHangForAdd;
            set => SetProperty(ref _selectedLoaiKhachHangForAdd, value);
        }

        // Hiển thị popup thêm khuyến mãi
        private Visibility _addPopupVisibility = Visibility.Collapsed;
        public Visibility AddPopupVisibility
        {
            get => _addPopupVisibility;
            set => SetProperty(ref _addPopupVisibility, value);
        }

        #endregion

        #region ================== Sửa khuyến mãi (popup) ==================

        // Hiển thị popup sửa khuyến mãi
        private Visibility _editPopupVisibility = Visibility.Collapsed;
        public Visibility EditPopupVisibility
        {
            get => _editPopupVisibility;
            set => SetProperty(ref _editPopupVisibility, value);
        }

        // Khuyến mãi được chọn để sửa/xóa
        private KhuyenMai? _selectedKhuyenMai;
        public KhuyenMai? SelectedKhuyenMai
        {
            get => _selectedKhuyenMai;
            set => SetProperty(ref _selectedKhuyenMai, value);
        }

        // Model khuyến mãi đang sửa (dùng cho binding popup sửa)
        private KhuyenMai _editKhuyenMai = new KhuyenMai();
        public KhuyenMai EditKhuyenMai
        {
            get => _editKhuyenMai;
            set => SetProperty(ref _editKhuyenMai, value);
        }

        // Ngày bắt đầu (DatePicker) cho popup sửa
        private DateTime? _editNgayBatDauDateTime;
        public DateTime? EditNgayBatDauDateTime
        {
            get => _editNgayBatDauDateTime;
            set
            {
                if (SetProperty(ref _editNgayBatDauDateTime, value))
                    EditKhuyenMai.NgayBatDau = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
            }
        }

        // Ngày kết thúc (DatePicker) cho popup sửa
        private DateTime? _editNgayKetThucDateTime;
        public DateTime? EditNgayKetThucDateTime
        {
            get => _editNgayKetThucDateTime;
            set
            {
                if (SetProperty(ref _editNgayKetThucDateTime, value))
                    EditKhuyenMai.NgayKetThuc = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
            }
        }

        #endregion

        #region ================== Tìm kiếm & lọc khuyến mãi ==================

        // Từ khóa tìm kiếm tên khuyến mãi
        private string _searchKeyword;
        public string SearchKeyword
        {
            get => _searchKeyword;
            set
            {
                if (SetProperty(ref _searchKeyword, value))
                    FilterPromotion();
            }
        }

        // Tìm kiếm theo mức giảm giá
        private string _searchMucGiam;
        public string SearchMucGiam
        {
            get => _searchMucGiam;
            set
            {
                if (SetProperty(ref _searchMucGiam, value))
                    FilterPromotion();
            }
        }

        // Lọc theo ngày bắt đầu
        private DateTime? _filterStartDate;
        public DateTime? FilterStartDate
        {
            get => _filterStartDate;
            set
            {
                if (SetProperty(ref _filterStartDate, value))
                    FilterPromotion();
            }
        }

        // Lọc theo ngày kết thúc
        private DateTime? _filterEndDate;
        public DateTime? FilterEndDate
        {
            get => _filterEndDate;
            set
            {
                if (SetProperty(ref _filterEndDate, value))
                    FilterPromotion();
            }
        }

        // Lọc theo trạng thái khuyến mãi (Tất cả/Đang diễn ra/Đã kết thúc/Sắp diễn ra)
        private string _filterStatus = "Tất cả";
        public string FilterStatus
        {
            get => _filterStatus;
            set
            {
                if (SetProperty(ref _filterStatus, value))
                    FilterPromotion();
            }
        }

        // Lọc theo loại khách hàng áp dụng
        private string _filterLoaiKhachHang = "Tất cả";
        public string FilterLoaiKhachHang
        {
            get => _filterLoaiKhachHang;
            set
            {
                if (SetProperty(ref _filterLoaiKhachHang, value))
                    FilterPromotion();
            }
        }

        #endregion

        #region ================== Command ==================

        // Command mở popup thêm khuyến mãi
        public ICommand OpenAddPromotionCommand { get; }
        // Command thực hiện thêm khuyến mãi
        public ICommand AddPromotionCommand { get; }
        // Command hủy popup thêm khuyến mãi
        public ICommand CancelAddPromotionCommand { get; }
        // Command mở popup sửa khuyến mãi
        public ICommand OpenEditPromotionCommand { get; }
        // Command lưu sửa khuyến mãi
        public ICommand SaveEditPromotionCommand { get; }
        // Command hủy popup sửa khuyến mãi
        public ICommand CancelEditPromotionCommand { get; }
        // Command xóa khuyến mãi (soft delete)
        public ICommand DeletePromotionCommand { get; }
        // Command lọc khuyến mãi
        public ICommand FilterPromotionCommand { get; }
        // Command làm mới bộ lọc/tìm kiếm
        public ICommand RefreshCommand { get; }

        #endregion

        #region ================== Khởi tạo ViewModel ==================

        /// <summary>
        /// Khởi tạo ViewModel, load dữ liệu, khởi tạo command, đăng ký nhận message.
        /// </summary>
        public KhuyenMaiViewModel()
        {
            LoadLoaiKhachHangList();
            LoadLoaiKhachHangForAddEdit(); // ✅ THÊM
            LoadKhuyenMaiList();

            // Khởi tạo command
            OpenAddPromotionCommand = new RelayCommand(OpenAddPromotion);
            AddPromotionCommand = new RelayCommand(AddPromotion, CanAddPromotion);
            CancelAddPromotionCommand = new RelayCommand(CancelAddPromotion);
            OpenEditPromotionCommand = new RelayCommand<KhuyenMai>(OpenEditPromotion);
            SaveEditPromotionCommand = new RelayCommand(SaveEditPromotion, CanSaveEditPromotion);
            CancelEditPromotionCommand = new RelayCommand(CancelEditPromotion);
            DeletePromotionCommand = new RelayCommand<KhuyenMai>(DeletePromotion);
            FilterPromotionCommand = new RelayCommand(FilterPromotion);
            RefreshCommand = new RelayCommand(RefreshFields);

            // Đăng ký nhận message khi loại khách hàng thay đổi để reload danh sách loại
            WeakReferenceMessenger.Default.Register<CustomerChangedMessage>(this, (r, m) =>
            {
                LoadLoaiKhachHangList();
            });
        }

        #endregion

        #region ================== Load dữ liệu từ DB ==================

        /// <summary>
        /// Tải danh sách khuyến mãi từ DB, tính trạng thái, loại khách hàng, mức giảm.
        /// </summary>
        private void LoadKhuyenMaiList()
        {
            using var db = new QuanLiLinhKienContext();
            var list = db.KhuyenMais
                .Include(km => km.MaLoaiKhachHangNavigation)
                .Where(km => km.IsDeleted == null || km.IsDeleted == false)
                .ToList();

            foreach (var km in list)
            {
                km.TrangThai = GetTrangThai(km.NgayBatDau, km.NgayKetThuc);
                km.LoaiKhachHang = km.MaLoaiKhachHangNavigation != null
                    ? km.MaLoaiKhachHangNavigation.TenLoaiKhachHang
                    : "Tất cả";
                km.MucGiam = km.PhanTraGiam;
                km.MoTa = km.MoTa ?? string.Empty;
            }

            _allKhuyenMaiList = new ObservableCollection<KhuyenMai>(list);
            FilterPromotion(); // Áp dụng filter ngay khi load
        }

        /// <summary>
        /// Tải danh sách loại khách hàng từ DB, thêm "Tất cả" vào đầu danh sách.
        /// </summary>
        private void LoadLoaiKhachHangList()
        {
            LoaiKhachHangList.Clear();

            // ✅ CHỈ thêm "Tất cả" cho mục đích FILTER, không cho ADD/EDIT
            LoaiKhachHangList.Add("Tất cả"); // Chỉ dùng cho filter

            using var db = new QuanLiLinhKienContext();
            var loaiList = db.LoaiKhachHangs
                .Where(l => l.IsDeleted == null || l.IsDeleted == false)
                .Select(l => l.TenLoaiKhachHang)
                .Where(name => name != null && name != "Tất cả")
                .Distinct()
                .ToList();
            foreach (var loai in loaiList)
                LoaiKhachHangList.Add(loai);
        }

        // ✅ THÊM: Load danh sách loại khách hàng cho Add/Edit
        private void LoadLoaiKhachHangForAddEdit()
        {
            LoaiKhachHangForAddEdit.Clear();
            using var db = new QuanLiLinhKienContext();
            var loaiList = db.LoaiKhachHangs
                .Where(l => l.IsDeleted == null || l.IsDeleted == false)
                .Select(l => l.TenLoaiKhachHang)
                .Where(name => name != null)
                .Distinct()
                .ToList();
            foreach (var loai in loaiList)
                LoaiKhachHangForAddEdit.Add(loai);
        }

        #endregion

        #region ================== Thêm khuyến mãi ==================

        /// <summary>
        /// Mở popup thêm khuyến mãi, reset dữ liệu nhập.
        /// </summary>
        private void OpenAddPromotion()
        {
            ClearAddPromotionFields();
            AddPopupVisibility = Visibility.Visible;
        }

        /// <summary>
        /// Đóng popup thêm khuyến mãi.
        /// </summary>
        private void CancelAddPromotion()
        {
            AddPopupVisibility = Visibility.Collapsed;
        }

        /// <summary>
        /// Kiểm tra điều kiện cho phép thêm khuyến mãi.
        /// </summary>
        private bool CanAddPromotion()
        {
            return !string.IsNullOrWhiteSpace(NewKhuyenMai.TenKhuyenMai)
                && NewKhuyenMai.PhanTraGiam.HasValue
                && NewKhuyenMai.NgayBatDau.HasValue
                && NewKhuyenMai.NgayKetThuc.HasValue
                && NewKhuyenMai.NgayBatDau.Value <= NewKhuyenMai.NgayKetThuc.Value; // Thêm validation này
        }

        /// <summary>
        /// Thêm mới khuyến mãi vào DB.
        /// </summary>
        private void AddPromotion()
        {
            // Kiểm tra validation ngày tháng
            if (NewKhuyenMai.NgayBatDau.HasValue && NewKhuyenMai.NgayKetThuc.HasValue)
            {
                if (NewKhuyenMai.NgayBatDau.Value > NewKhuyenMai.NgayKetThuc.Value)
                {
                    MessageBox.Show("Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc!", 
                                    "Lỗi nhập liệu", 
                                    MessageBoxButton.OK, 
                                    MessageBoxImage.Warning);
                    return;
                }
            }

            // Kiểm tra mức giảm hợp lệ
            if (NewKhuyenMai.PhanTraGiam.HasValue)
            {
                if (NewKhuyenMai.PhanTraGiam.Value <= 0 || NewKhuyenMai.PhanTraGiam.Value > 100)
                {
                    MessageBox.Show("Mức giảm phải trong khoảng từ 0% đến 100%!", 
                                    "Lỗi nhập liệu", 
                                    MessageBoxButton.OK, 
                                    MessageBoxImage.Warning);
                    return;
                }
            }

            using var db = new QuanLiLinhKienContext();

            // ✅ SỬA: Không cho phép tạo khuyến mãi "Tất cả"
            if (SelectedLoaiKhachHangForAdd == "Tất cả")
            {
                MessageBox.Show("Vui lòng chọn loại khách hàng cụ thể cho khuyến mãi!\nKhuyến mãi phải được áp dụng cho một nhóm khách hàng nhất định.", 
                                "Yêu cầu chọn loại khách hàng", 
                                MessageBoxButton.OK, 
                                MessageBoxImage.Warning);
                return;
            }
            
            // Bắt buộc phải có loại khách hàng
            NewKhuyenMai.MaLoaiKhachHang = db.LoaiKhachHangs
                .Where(l => l.TenLoaiKhachHang == SelectedLoaiKhachHangForAdd)
                .Select(l => (int?)l.MaLoaiKhachHang)
                .FirstOrDefault();

            if (NewKhuyenMai.MaLoaiKhachHang == null)
            {
                MessageBox.Show("Loại khách hàng không hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            db.KhuyenMais.Add(NewKhuyenMai);
            db.SaveChanges();

            LoadKhuyenMaiList();
            AddPopupVisibility = Visibility.Collapsed;
            MessageBox.Show("Thêm khuyến mãi thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            WeakReferenceMessenger.Default.Send(new PromotionChangedMessage("Changed"));
        }

        /// <summary>
        /// Reset dữ liệu nhập khi mở popup thêm khuyến mãi.
        /// </summary>
        private void ClearAddPromotionFields()
        {
            NewKhuyenMai = new KhuyenMai();
            NewNgayBatDauDateTime = null;
            NewNgayKetThucDateTime = null;
            SelectedLoaiKhachHangForAdd = "Tất cả";
        }

        #endregion

        #region ================== Sửa khuyến mãi ==================

        /// <summary>
        /// Mở popup sửa khuyến mãi, copy dữ liệu sang EditKhuyenMai.
        /// </summary>
        private void OpenEditPromotion(KhuyenMai? km)
        {
            if (km == null) return;
            // Clone dữ liệu sang EditKhuyenMai để binding
            EditKhuyenMai = new KhuyenMai
            {
                MaKhuyenMai = km.MaKhuyenMai,
                TenKhuyenMai = km.TenKhuyenMai,
                PhanTraGiam = km.PhanTraGiam,
                MoTa = km.MoTa,
                NgayBatDau = km.NgayBatDau,
                NgayKetThuc = km.NgayKetThuc,
                MaLoaiKhachHang = km.MaLoaiKhachHang,
                MaLoaiKhachHangNavigation = km.MaLoaiKhachHangNavigation
            };
            EditNgayBatDauDateTime = km.NgayBatDau.HasValue ? km.NgayBatDau.Value.ToDateTime(TimeOnly.MinValue) : null;
            EditNgayKetThucDateTime = km.NgayKetThuc.HasValue ? km.NgayKetThuc.Value.ToDateTime(TimeOnly.MinValue) : null;
            EditPopupVisibility = Visibility.Visible;
        }

        /// <summary>
        /// Đóng popup sửa khuyến mãi.
        /// </summary>
        private void CancelEditPromotion()
        {
            EditPopupVisibility = Visibility.Collapsed;
        }

        /// <summary>
        /// Kiểm tra điều kiện cho phép lưu sửa khuyến mãi.
        /// </summary>
        private bool CanSaveEditPromotion()
        {
            return EditKhuyenMai != null
                && !string.IsNullOrWhiteSpace(EditKhuyenMai.TenKhuyenMai)
                && EditKhuyenMai.PhanTraGiam.HasValue
                && EditKhuyenMai.NgayBatDau.HasValue
                && EditKhuyenMai.NgayKetThuc.HasValue
                && EditKhuyenMai.NgayBatDau.Value <= EditKhuyenMai.NgayKetThuc.Value; // Thêm validation này
        }

        /// <summary>
        /// Lưu thông tin sửa khuyến mãi vào DB.
        /// </summary>
        private void SaveEditPromotion()
        {
            if (EditKhuyenMai == null) return;

            // Kiểm tra validation ngày tháng
            if (EditKhuyenMai.NgayBatDau.HasValue && EditKhuyenMai.NgayKetThuc.HasValue)
            {
                if (EditKhuyenMai.NgayBatDau.Value > EditKhuyenMai.NgayKetThuc.Value)
                {
                    MessageBox.Show("Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc!", 
                                    "Lỗi nhập liệu", 
                                    MessageBoxButton.OK, 
                                    MessageBoxImage.Warning);
                    return;
                }
            }

            // Kiểm tra mức giảm hợp lệ
            if (EditKhuyenMai.PhanTraGiam.HasValue)
            {
                if (EditKhuyenMai.PhanTraGiam.Value <= 0 || EditKhuyenMai.PhanTraGiam.Value > 100)
                {
                    MessageBox.Show("Mức giảm phải trong khoảng từ 0% đến 100%!", 
                                    "Lỗi nhập liệu", 
                                    MessageBoxButton.OK, 
                                    MessageBoxImage.Warning);
                    return;
                }
            }

            using var db = new QuanLiLinhKienContext();
            var km = db.KhuyenMais.FirstOrDefault(x => x.MaKhuyenMai == EditKhuyenMai.MaKhuyenMai);
            if (km == null) return;

            km.TenKhuyenMai = EditKhuyenMai.TenKhuyenMai;
            km.PhanTraGiam = EditKhuyenMai.PhanTraGiam;
            km.MoTa = EditKhuyenMai.MoTa;
            km.NgayBatDau = EditKhuyenMai.NgayBatDau;
            km.NgayKetThuc = EditKhuyenMai.NgayKetThuc;

            if (EditKhuyenMai.LoaiKhachHang == "Tất cả")
                km.MaLoaiKhachHang = null;
            else
                km.MaLoaiKhachHang = db.LoaiKhachHangs
                    .Where(l => l.TenLoaiKhachHang == EditKhuyenMai.LoaiKhachHang)
                    .Select(l => (int?)l.MaLoaiKhachHang)
                    .FirstOrDefault();

            db.SaveChanges();
            LoadKhuyenMaiList();
            EditPopupVisibility = Visibility.Collapsed;
            MessageBox.Show("Cập nhật khuyến mãi thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            WeakReferenceMessenger.Default.Send(new PromotionChangedMessage("Changed"));
        }

        #endregion

        #region ================== Xóa khuyến mãi (soft delete) ==================

        /// <summary>
        /// Xóa mềm khuyến mãi (IsDeleted = true).
        /// </summary>
        private void DeletePromotion(KhuyenMai? km)
        {
            if (km == null) return;
            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa khuyến mãi \"{km.TenKhuyenMai}\"?",
                "Xác nhận xóa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            using var db = new QuanLiLinhKienContext();
            var entity = db.KhuyenMais.FirstOrDefault(x => x.MaKhuyenMai == km.MaKhuyenMai);
            if (entity == null) return;

            entity.IsDeleted = true;
            db.SaveChanges();

            LoadKhuyenMaiList();
            MessageBox.Show("Xóa khuyến mãi thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            WeakReferenceMessenger.Default.Send(new PromotionChangedMessage("Changed"));
        }

        #endregion

        #region ================== Lọc & tìm kiếm khuyến mãi ==================

        /// <summary>
        /// Lọc danh sách khuyến mãi theo các điều kiện tìm kiếm, filter.
        /// </summary>
        private void FilterPromotion()
        {
            // Cập nhật trạng thái cho từng khuyến mãi
            foreach (var km in _allKhuyenMaiList)
            {
                km.TrangThai = GetTrangThai(km.NgayBatDau, km.NgayKetThuc);
            }

            var filtered = _allKhuyenMaiList.Where(km =>
                (string.IsNullOrWhiteSpace(SearchKeyword) ||
                    (km.TenKhuyenMai?.IndexOf(SearchKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
                ) &&
                (string.IsNullOrWhiteSpace(SearchMucGiam) ||
                    (km.MucGiam != null &&
                     km.MucGiam.Value.ToString("0.##").IndexOf(SearchMucGiam, StringComparison.OrdinalIgnoreCase) >= 0)
                ) &&
                // Lọc theo ngày bắt đầu
                (!FilterStartDate.HasValue ||
                    (km.NgayBatDau.HasValue &&
                     DateOnly.FromDateTime(FilterStartDate.Value) <= km.NgayBatDau.Value)
                ) &&
                // Lọc theo ngày kết thúc
                (!FilterEndDate.HasValue ||
                    (km.NgayKetThuc.HasValue &&
                     DateOnly.FromDateTime(FilterEndDate.Value) >= km.NgayKetThuc.Value)
                ) &&
                (FilterLoaiKhachHang == "Tất cả" ||
                 string.Equals(km.LoaiKhachHang?.Trim(), FilterLoaiKhachHang?.Trim(), StringComparison.OrdinalIgnoreCase)) &&
                (FilterStatus == "Tất cả" || km.TrangThai == FilterStatus)
            ).ToList();

            KhuyenMaiList = new ObservableCollection<KhuyenMai>(filtered);
        }

        /// <summary>
        /// Xác định trạng thái khuyến mãi dựa vào ngày bắt đầu, kết thúc.
        /// </summary>
        private string GetTrangThai(DateOnly? ngayBatDau, DateOnly? ngayKetThuc)
        {
            if (ngayBatDau == null || ngayKetThuc == null)
                return "Không xác định";

            var today = DateOnly.FromDateTime(DateTime.Now);
            if (today < ngayBatDau) return "Sắp diễn ra";
            if (today > ngayKetThuc) return "Đã kết thúc";
            return "Đang diễn ra";
        }

        /// <summary>
        /// Làm mới toàn bộ bộ lọc/tìm kiếm, reload lại danh sách khuyến mãi.
        /// </summary>
        private void RefreshFields()
        {
            SearchKeyword = string.Empty;
            SearchMucGiam = string.Empty;
            FilterStartDate = null;
            FilterEndDate = null;
            FilterStatus = "Tất cả";
            FilterLoaiKhachHang = "Tất cả";
            LoadKhuyenMaiList();
        }

        #endregion
    }
}
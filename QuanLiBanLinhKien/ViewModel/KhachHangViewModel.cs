using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using QuanLiBanLinhKien.Models;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel quản lý toàn bộ nghiệp vụ liên quan đến khách hàng và loại khách hàng.
    /// Bao gồm: CRUD, binding dữ liệu, validation, popup, phân loại, thống kê, lịch sử giao dịch.
    /// </summary>
    public class KhachHangViewModel : BaseViewModel, IDataErrorInfo
    {
        #region ================== Loại Khách Hàng ==================

        // Danh sách loại khách hàng (bao gồm cả "Tất cả" để lọc)
        // Dùng cho ComboBox lọc và hiển thị danh sách loại khách hàng
        private ObservableCollection<LoaiKhachHang> _loaiKhachHangList;
        public ObservableCollection<LoaiKhachHang> LoaiKhachHangList
        {
            get => _loaiKhachHangList;
            set
            {
                // Khi thay đổi danh sách, cập nhật lại các danh sách phụ thuộc
                if (SetProperty(ref _loaiKhachHangList, value))
                {
                    OnPropertyChanged(nameof(LoaiKhachHangListForEdit));
                    OnPropertyChanged(nameof(LoaiKhachHangListForFilter));
                }
            }
        }

        // Danh sách loại khách hàng dùng cho chức năng sửa/xóa (bỏ "Tất cả", "Khách lẻ")
        // Đảm bảo người dùng không sửa/xóa các loại đặc biệt
        private ObservableCollection<LoaiKhachHang> _loaiKhachHangListForEdit;
        public ObservableCollection<LoaiKhachHang> LoaiKhachHangListForEdit
        {
            get
            {
                // Sinh ra khi cần, chỉ lấy loại hợp lệ để sửa/xóa
                if (_loaiKhachHangListForEdit == null && LoaiKhachHangList != null)
                {
                    _loaiKhachHangListForEdit = new ObservableCollection<LoaiKhachHang>(
                        LoaiKhachHangList.Where(l => l.MaLoaiKhachHang != 0 &&
                            (l.TenLoaiKhachHang == null || !l.TenLoaiKhachHang.Trim().Equals(LoaiKhachHangConstants.KHACH_LE, StringComparison.OrdinalIgnoreCase)))
                    );
                }
                return _loaiKhachHangListForEdit;
            }
            set => SetProperty(ref _loaiKhachHangListForEdit, value);
        }

        // Danh sách loại khách hàng dùng cho lọc (giữ "Tất cả", bỏ "Khách lẻ")
        // Dùng cho ComboBox lọc khách hàng theo loại
        public ObservableCollection<LoaiKhachHang> LoaiKhachHangListForFilter
        {
            get
            {
                if (LoaiKhachHangList == null) return null;
                return new ObservableCollection<LoaiKhachHang>(
                    LoaiKhachHangList.Where(l =>
                        l.MaLoaiKhachHang == 0 ||
                        (l.TenLoaiKhachHang == null || !l.TenLoaiKhachHang.Trim().Equals(LoaiKhachHangConstants.KHACH_LE, StringComparison.OrdinalIgnoreCase))
                    )
                );
            }
        }

        // Loại khách hàng được chọn để sửa/xóa (binding với DataGrid hoặc ComboBox)
        private LoaiKhachHang _selectedLoaiKhachHang;
        public LoaiKhachHang SelectedLoaiKhachHang
        {
            get => _selectedLoaiKhachHang;
            set
            {
                if (SetProperty(ref _selectedLoaiKhachHang, value))
                {
                    // Khi chọn loại, tự động đổ dữ liệu lên form sửa
                    if (value != null)
                    {
                        TenLoaiKhachHang = value.TenLoaiKhachHang ?? string.Empty;
                        MoTaLoaiKhachHang = value.MoTa ?? string.Empty;
                    }
                    else
                    {
                        TenLoaiKhachHang = string.Empty;
                        MoTaLoaiKhachHang = string.Empty;
                    }
                }
            }
        }

        // Loại khách hàng được chọn để lọc danh sách khách hàng
        private LoaiKhachHang _selectedLoaiKhachHangFilter;
        public LoaiKhachHang SelectedLoaiKhachHangFilter
        {
            get => _selectedLoaiKhachHangFilter;
            set
            {
                if (SetProperty(ref _selectedLoaiKhachHangFilter, value))
                {
                    // Khi thay đổi loại lọc, cập nhật lại danh sách khách hàng
                    FilterKhachHangList();
                }
            }
        }

        // Tên loại khách hàng (dùng cho binding form thêm/sửa)
        private string _tenLoaiKhachHang = string.Empty;
        public string TenLoaiKhachHang
        {
            get => _tenLoaiKhachHang;
            set => SetProperty(ref _tenLoaiKhachHang, value);
        }

        // Mô tả loại khách hàng (dùng cho binding form thêm/sửa)
        private string _moTaLoaiKhachHang = string.Empty;
        public string MoTaLoaiKhachHang
        {
            get => _moTaLoaiKhachHang;
            set => SetProperty(ref _moTaLoaiKhachHang, value);
        }

        #endregion

        #region ================== Khách Hàng ==================

        // Danh sách khách hàng hiển thị trên UI (sau khi lọc)
        private ObservableCollection<KhachHang> _khachHangList;
        public ObservableCollection<KhachHang> KhachHangList
        {
            get => _khachHangList;
            set => SetProperty(ref _khachHangList, value);
        }

        // Danh sách khách hàng đầy đủ (chưa lọc)
        // Dùng để filter nhanh mà không cần truy vấn lại DB
        private ObservableCollection<KhachHang> _allKhachHangList = new ObservableCollection<KhachHang>();

        // Khách hàng được chọn trên UI (DataGrid)
        private KhachHang _selectedKhachHang;
        public KhachHang SelectedKhachHang
        {
            get => _selectedKhachHang;
            set => SetProperty(ref _selectedKhachHang, value);
        }

        // Khách hàng đang sửa (binding với form sửa)
        private KhachHang _editKhachHang;
        public KhachHang EditKhachHang
        {
            get => _editKhachHang;
            set
            {
                if (SetProperty(ref _editKhachHang, value))
                {
                    // Thông báo thay đổi cho các proxy property để UI cập nhật
                    OnPropertyChanged(nameof(EditKhachHang_HoTenKhachHang));
                    OnPropertyChanged(nameof(EditKhachHang_SoDienThoai));
                    OnPropertyChanged(nameof(EditKhachHang_Email));
                    OnPropertyChanged(nameof(EditKhachHang_DiaChi));
                }
            }
        }

        // Khách hàng đang thêm mới (binding với form thêm)
        private KhachHang _addKhachHang;
        public KhachHang AddKhachHang
        {
            get => _addKhachHang;
            set
            {
                if (SetProperty(ref _addKhachHang, value))
                {
                    // Thông báo thay đổi cho các property proxy để UI reset field
                    OnPropertyChanged(nameof(AddKhachHang_HoTenKhachHang));
                    OnPropertyChanged(nameof(AddKhachHang_SoDienThoai));
                    OnPropertyChanged(nameof(AddKhachHang_Email));
                    OnPropertyChanged(nameof(AddKhachHang_DiaChi));
                }
            }
        }

        // Từ khóa tìm kiếm khách hàng (theo tên hoặc số điện thoại)
        private string _searchText;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    // Khi thay đổi từ khóa, lọc lại danh sách khách hàng
                    FilterKhachHangList();
                }
            }
        }

        #endregion

        #region ================== Popup Visibility ==================

        // Hiển thị popup thêm khách hàng (true/false)
        private bool _isAddPopupVisible;
        public bool IsAddPopupVisible
        {
            get => _isAddPopupVisible;
            set => SetProperty(ref _isAddPopupVisible, value);
        }

        // Hiển thị popup sửa khách hàng (true/false)
        private bool _isEditPopupVisible;
        public bool IsEditPopupVisible
        {
            get => _isEditPopupVisible;
            set => SetProperty(ref _isEditPopupVisible, value);
        }

        // Hiển thị popup lịch sử giao dịch (true/false)
        private bool _isLichSuPopupVisible;
        public bool IsLichSuPopupVisible
        {
            get => _isLichSuPopupVisible;
            set => SetProperty(ref _isLichSuPopupVisible, value);
        }

        #endregion

        #region ================== Lịch Sử Giao Dịch ==================

        // Danh sách hóa đơn giao dịch của khách hàng được chọn
        // Dùng để hiển thị popup lịch sử mua hàng
        private ObservableCollection<HoaDon> _lichSuGiaoDich;
        public ObservableCollection<HoaDon> LichSuGiaoDich
        {
            get => _lichSuGiaoDich;
            set => SetProperty(ref _lichSuGiaoDich, value);
        }

        #endregion

        #region ================== Phân Loại Khách Hàng & Thống Kê ==================

        /// <summary>
        /// Quy tắc phân loại khách hàng - CHỈ DỰA TRÊN DOANH SỐ
        /// </summary>
        public class CustomerTypeRules
        {
            public int MaLoaiKhachHang { get; set; }
            public string TenLoaiKhachHang { get; set; }
            public decimal MinDoanhSo { get; set; }     // Ngưỡng doanh số tối thiểu
            public decimal MaxDoanhSo { get; set; }     // Ngưỡng doanh số tối đa
            public string Description { get; set; }
        }

        // Danh sách quy tắc phân loại khách hàng (tải từ DB)
        private ObservableCollection<CustomerTypeRules> _customerTypeRulesList;
        public ObservableCollection<CustomerTypeRules> CustomerTypeRulesList
        {
            get
            {
                if (_customerTypeRulesList == null)
                {
                    LoadCustomerTypeRules();
                }
                return _customerTypeRulesList;
            }
            set => SetProperty(ref _customerTypeRulesList, value);
        }

        /// <summary>
        /// Tải quy tắc phân loại khách hàng - CHỈ DỰA TRÊN DOANH SỐ
        /// </summary>
        private void LoadCustomerTypeRules()
        {
            _customerTypeRulesList = new ObservableCollection<CustomerTypeRules>();
            using (var db = new QuanLiLinhKienContext())
            {
                var dbTypes = db.LoaiKhachHangs
                    .Where(x => x.IsDeleted != true && x.TenLoaiKhachHang != LoaiKhachHangConstants.KHACH_LE)
                    .ToList();

                foreach (var type in dbTypes)
                {
                    CustomerTypeRules rule = new CustomerTypeRules
                    {
                        MaLoaiKhachHang = type.MaLoaiKhachHang,
                        TenLoaiKhachHang = type.TenLoaiKhachHang,
                        Description = type.MoTa ?? string.Empty
                    };

                    // ✅ LOGIC MỚI: CHỈ DỰA TRÊN DOANH SỐ
                    switch (type.TenLoaiKhachHang?.Trim().ToLower())
                    {
                        case "khách hàng mới":
                            rule.MinDoanhSo = 0;
                            rule.MaxDoanhSo = 9999999;      // Dưới 10 triệu
                            rule.Description = "Khách hàng có doanh số dưới 10 triệu VND";
                            break;
                        case "khách hàng thân thiết":
                            rule.MinDoanhSo = 10000000;     // Từ 10 triệu
                            rule.MaxDoanhSo = 49999999;     // Đến dưới 50 triệu
                            rule.Description = "Khách hàng có doanh số từ 10-49 triệu VND";
                            break;
                        case "khách hàng vip":
                            rule.MinDoanhSo = 50000000;     // Từ 50 triệu
                            rule.MaxDoanhSo = 99999999;     // Đến dưới 100 triệu
                            rule.Description = "Khách hàng có doanh số từ 50-99 triệu VND";
                            break;
                        case "khách hàng sỉ":
                            rule.MinDoanhSo = 100000000;    // Từ 100 triệu trở lên
                            rule.MaxDoanhSo = decimal.MaxValue;
                            rule.Description = "Khách hàng có doanh số từ 100 triệu VND trở lên";
                            break;
                        default:
                            rule.MinDoanhSo = 0;
                            rule.MaxDoanhSo = 0;
                            break;
                    }

                    _customerTypeRulesList.Add(rule);
                }

                // Sắp xếp theo thứ tự phân cấp
                _customerTypeRulesList = new ObservableCollection<CustomerTypeRules>(
                    _customerTypeRulesList.OrderBy(r => r.MinDoanhSo));
            }
        }

        // Thống kê số lượng khách hàng, doanh số theo loại (dùng cho dashboard)
        private ObservableCollection<dynamic> _customerTypeStatistics;
        public ObservableCollection<dynamic> CustomerTypeStatistics
        {
            get => _customerTypeStatistics;
            set => SetProperty(ref _customerTypeStatistics, value);
        }

        /// <summary>
        /// Tính toán thống kê khách hàng theo loại (số lượng, tổng doanh số).
        /// </summary>
        private void LoadCustomerTypeStatistics()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                // Gom nhóm khách hàng theo loại
                var statistics = db.KhachHangs
                    .Where(k => k.IsDeleted != true)
                    .GroupBy(k => new { k.MaLoaiKhachHang, LoaiTen = k.MaLoaiKhachHangNavigation.TenLoaiKhachHang })
                    .Select(g => new
                    {
                        LoaiKhachHang = g.Key.LoaiTen,
                        SoLuong = g.Count(),
                        MaKhachHangs = g.Select(k => k.MaKhachHang).ToList()
                    })
                    .OrderBy(s => s.LoaiKhachHang)
                    .ToList();

                // Tính tổng doanh số cho từng nhóm
                var results = statistics.Select(s => {
                    var tongDoanhSo = db.HoaDons
                        .Where(h => s.MaKhachHangs.Contains(h.MaKhachHang ?? 0) &&
                                (h.IsDeleted == null || h.IsDeleted == false))
                        .Sum(h => h.TongTien ?? 0);

                    return new
                    {
                        s.LoaiKhachHang,
                        s.SoLuong,
                        TongDoanhSo = tongDoanhSo
                    };
                }).ToList();

                CustomerTypeStatistics = new ObservableCollection<dynamic>(results);
            }
        }

        #endregion

        #region ================== Command ==================

        // Các command cho loại khách hàng
        public ICommand RefreshLoaiKhachHangCommand { get; }
        public ICommand ThemLoaiKhachHangCommand { get; }
        public ICommand SuaLoaiKhachHangCommand { get; }
        public ICommand XoaLoaiKhachHangCommand { get; }

        // Các command cho khách hàng
        public ICommand RefreshKhachHangCommand { get; }
        public ICommand SaveAddKhachHangCommand { get; }
        public ICommand SuaKhachHangCommand { get; }
        public ICommand XoaKhachHangCommand { get; }
        public ICommand SaveEditKhachHangCommand { get; }
        public ICommand CancelAddKhachHangCommand { get; }
        public ICommand CancelEditKhachHangCommand { get; }
        public ICommand OpenAddKhachHangCommand { get; }
        public ICommand OpenEditKhachHangCommand { get; }

        // Command xem lịch sử giao dịch
        public ICommand XemLichSuGiaoDichCommand { get; }
        public ICommand DongLichSuPopupCommand { get; }

        // Command phân loại lại khách hàng
        public ICommand ReclassifyAllCustomersCommand { get; }

        #endregion

        #region ================== Constructor ==================

        /// <summary>
        /// Khởi tạo ViewModel, load dữ liệu, khởi tạo command, đăng ký nhận message.
        /// </summary>
        public KhachHangViewModel()
        {
            // Khởi tạo command cho loại khách hàng
            RefreshLoaiKhachHangCommand = new RelayCommand<object>((p) => RefreshLoaiKhachHang(), (p) => true);
            ThemLoaiKhachHangCommand = new RelayCommand<object>(ThemLoaiKhachHang, CanThemLoaiKhachHang);
            SuaLoaiKhachHangCommand = new RelayCommand<object>(SuaLoaiKhachHang, CanSuaLoaiKhachHang);
            XoaLoaiKhachHangCommand = new RelayCommand<object>(XoaLoaiKhachHang, CanXoaLoaiKhachHang);

            // Khởi tạo command cho khách hàng
            RefreshKhachHangCommand = new RelayCommand<object>((p) => RefreshKhachHang(), (p) => true);
            SaveAddKhachHangCommand = new RelayCommand(
                SaveAddKhachHang,
                () => string.IsNullOrWhiteSpace(this[nameof(AddKhachHang_HoTenKhachHang)]) &&
                      string.IsNullOrWhiteSpace(this[nameof(AddKhachHang_SoDienThoai)]) &&
                      string.IsNullOrWhiteSpace(this[nameof(AddKhachHang_Email)]) &&
                      string.IsNullOrWhiteSpace(this[nameof(AddKhachHang_DiaChi)]) &&
                      !string.IsNullOrWhiteSpace(AddKhachHang_HoTenKhachHang) &&
                      !string.IsNullOrWhiteSpace(AddKhachHang_SoDienThoai) &&
                      !string.IsNullOrWhiteSpace(AddKhachHang_Email)
            );
            SuaKhachHangCommand = new RelayCommand(OpenEditKhachHang, () => SelectedKhachHang != null);
            XoaKhachHangCommand = new RelayCommand(XoaKhachHang, () => SelectedKhachHang != null);
            SaveEditKhachHangCommand = new RelayCommand(
                SaveEditKhachHang,
                () => string.IsNullOrWhiteSpace(this[nameof(EditKhachHang_HoTenKhachHang)]) &&
                      string.IsNullOrWhiteSpace(this[nameof(EditKhachHang_SoDienThoai)]) &&
                      string.IsNullOrWhiteSpace(this[nameof(EditKhachHang_Email)]) &&
                      string.IsNullOrWhiteSpace(this[nameof(EditKhachHang_DiaChi)]) &&
                      !string.IsNullOrWhiteSpace(EditKhachHang_HoTenKhachHang) &&
                      !string.IsNullOrWhiteSpace(EditKhachHang_SoDienThoai) &&
                      !string.IsNullOrWhiteSpace(EditKhachHang_Email)
            );
            CancelAddKhachHangCommand = new RelayCommand(() => { IsAddPopupVisible = false; AddKhachHang = null; });
            CancelEditKhachHangCommand = new RelayCommand(() => { IsEditPopupVisible = false; EditKhachHang = null; });
            OpenAddKhachHangCommand = new RelayCommand(() =>
            {
                // Tìm loại "Khách hàng mới"
                var loaiMoi = LoaiKhachHangList?.FirstOrDefault(l =>
                    l.TenLoaiKhachHang != null &&
                    l.TenLoaiKhachHang.Trim().Equals(LoaiKhachHangConstants.KHACH_HANG_MOI, StringComparison.OrdinalIgnoreCase));

                AddKhachHang = new KhachHang
                {
                    MaLoaiKhachHang = loaiMoi?.MaLoaiKhachHang ?? 1 // Mặc định là "Khách hàng mới"
                };
                
                // Reset touched fields khi mở form mới
                _touchedFields.Clear();
                
                IsAddPopupVisible = true;
            });

            OpenEditKhachHangCommand = new RelayCommand(OpenEditKhachHang, () => SelectedKhachHang != null);

            // Command xem lịch sử giao dịch
            XemLichSuGiaoDichCommand = new RelayCommand(XemLichSuGiaoDich, () => SelectedKhachHang != null);
            DongLichSuPopupCommand = new RelayCommand(() => IsLichSuPopupVisible = false);

            // Command phân loại lại khách hàng
            ReclassifyAllCustomersCommand = new RelayCommand(ReclassifyAllCustomers);

            // Load quy tắc phân loại khách hàng
            LoadCustomerTypeRules();

            // Load dữ liệu ban đầu
            LoadLoaiKhachHangList();
            LoadKhachHangList();
            LoadCustomerTypeStatistics();

            // Đăng ký nhận message khi có thay đổi khách hàng để tự động reload danh sách
            WeakReferenceMessenger.Default.Register<CustomerChangedMessage>(this, (r, m) =>
            {
                LoadKhachHangList();
            });
        }

        #endregion

        #region ================== Quản Lý Loại Khách Hàng ==================

        /// <summary>
        /// Làm mới danh sách loại khách hàng, reset form nhập liệu.
        /// </summary>
        private void RefreshLoaiKhachHang()
        {
            LoadLoaiKhachHangList();

            LoaiKhachHangListForEdit = new ObservableCollection<LoaiKhachHang>(
                LoaiKhachHangList.Where(l => l.TenLoaiKhachHang != LoaiKhachHangConstants.TAT_CA)
            );

            OnPropertyChanged(nameof(LoaiKhachHangList));
            OnPropertyChanged(nameof(LoaiKhachHangListForEdit));

            SelectedLoaiKhachHang = null;
            TenLoaiKhachHang = string.Empty;
            MoTaLoaiKhachHang = string.Empty;
        }

        /// <summary>
        /// Load danh sách loại khách hàng từ DB, thêm "Tất cả" vào đầu danh sách.
        /// </summary>
        private void LoadLoaiKhachHangList()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var list = db.LoaiKhachHangs
                    .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                    .AsNoTracking()
                    .ToList();
                list.Insert(0, new LoaiKhachHang { MaLoaiKhachHang = 0, TenLoaiKhachHang = LoaiKhachHangConstants.TAT_CA });
                LoaiKhachHangList = new ObservableCollection<LoaiKhachHang>(list);

                LoaiKhachHangListForEdit = new ObservableCollection<LoaiKhachHang>(
                    LoaiKhachHangList.Where(l => l.MaLoaiKhachHang != 0 &&
                        (l.TenLoaiKhachHang == null || !l.TenLoaiKhachHang.Trim().Equals(LoaiKhachHangConstants.KHACH_LE, StringComparison.OrdinalIgnoreCase)))
                );
            }
            SelectedLoaiKhachHangFilter = LoaiKhachHangList.FirstOrDefault();
        }

        /// <summary>
        /// Thêm mới loại khách hàng vào DB.
        /// </summary>
        private void ThemLoaiKhachHang(object parameter)
        {
            using (var db = new QuanLiLinhKienContext())
            {
                // Kiểm tra trùng tên loại khách hàng
                bool isDuplicate = db.LoaiKhachHangs
                    .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                    .Any(lkh => lkh.TenLoaiKhachHang != null &&
                                lkh.TenLoaiKhachHang.Trim().ToLower() == TenLoaiKhachHang.Trim().ToLower());
                if (isDuplicate)
                {
                    return;
                }

                var newLoai = new LoaiKhachHang
                {
                    TenLoaiKhachHang = TenLoaiKhachHang,
                    MoTa = MoTaLoaiKhachHang
                };
                db.LoaiKhachHangs.Add(newLoai);
                db.SaveChanges();
                LoaiKhachHangList.Add(newLoai);
            }
            WeakReferenceMessenger.Default.Send(new CustomerChangedMessage("Changed"));
            RefreshLoaiKhachHang();
            ClearForm();
        }

        private bool CanThemLoaiKhachHang(object parameter)
        {
            // Chỉ cho phép thêm khi không chọn loại nào và tên hợp lệ
            return SelectedLoaiKhachHang == null
                && !string.IsNullOrWhiteSpace(TenLoaiKhachHang)
                && this[nameof(TenLoaiKhachHang)] == null;
        }

        /// <summary>
        /// Sửa loại khách hàng được chọn.
        /// </summary>
        private void SuaLoaiKhachHang(object parameter)
        {
            if (SelectedLoaiKhachHang != null)
            {
                int selectedId = SelectedLoaiKhachHang.MaLoaiKhachHang;
                using (var db = new QuanLiLinhKienContext())
                {
                    var entity = db.LoaiKhachHangs
                        .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                        .FirstOrDefault(x => x.MaLoaiKhachHang == selectedId);
                    if (entity != null)
                    {
                        entity.TenLoaiKhachHang = TenLoaiKhachHang;
                        entity.MoTa = MoTaLoaiKhachHang;
                        db.SaveChanges();
                    }
                }
                WeakReferenceMessenger.Default.Send(new CustomerChangedMessage("Changed"));
                RefreshLoaiKhachHang();
                LoadLoaiKhachHangList();
                SelectedLoaiKhachHang = LoaiKhachHangList.FirstOrDefault(x => x.MaLoaiKhachHang == selectedId);
                ClearForm();
            }
        }

        private bool CanSuaLoaiKhachHang(object parameter)
        {
            return SelectedLoaiKhachHang != null && !string.IsNullOrWhiteSpace(TenLoaiKhachHang);
        }

        /// <summary>
        /// Xóa mềm loại khách hàng được chọn (IsDeleted = true).
        /// </summary>
        private void XoaLoaiKhachHang(object parameter)
        {
            if (SelectedLoaiKhachHang != null)
            {
                var result = MessageBox.Show(
                    $"Bạn có chắc chắn muốn xóa loại khách hàng \"{SelectedLoaiKhachHang.TenLoaiKhachHang}\"?",
                    "Xác nhận xóa",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                    return;

                using (var db = new QuanLiLinhKienContext())
                {
                    var entity = db.LoaiKhachHangs
                        .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                        .FirstOrDefault(x => x.MaLoaiKhachHang == SelectedLoaiKhachHang.MaLoaiKhachHang);
                    if (entity != null)
                    {
                        entity.IsDeleted = true;
                        db.SaveChanges();
                    }
                }
                WeakReferenceMessenger.Default.Send(new CustomerChangedMessage("Changed"));
                RefreshLoaiKhachHang();
                LoaiKhachHangList.Remove(SelectedLoaiKhachHang);
                ClearForm();
            }
        }

        private bool CanXoaLoaiKhachHang(object parameter)
        {
            return SelectedLoaiKhachHang != null;
        }

        // Đặt lại form nhập liệu loại khách hàng
        private void ClearForm()
        {
            SelectedLoaiKhachHang = null;
            TenLoaiKhachHang = string.Empty;
            MoTaLoaiKhachHang = string.Empty;
        }

        #endregion

        #region ================== Quản Lý Khách Hàng ==================

        /// <summary>
        /// Làm mới danh sách khách hàng (reset selection).
        /// </summary>
        private void RefreshKhachHang()
        {
            SelectedKhachHang = null;
        }

        /// <summary>
        /// Load danh sách khách hàng từ DB, tính doanh số cho từng khách.
        /// </summary>
        private void LoadKhachHangList()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var list = db.KhachHangs
                    .Include(x => x.MaLoaiKhachHangNavigation)
                    .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                    .AsNoTracking()
                    .ToList();

                // Tính tổng doanh số cho từng khách hàng
                foreach (var khach in list)
                {
                    khach.TongDoanhSo = db.HoaDons
                        .Where(h => h.MaKhachHang == khach.MaKhachHang && (h.IsDeleted == null || h.IsDeleted == false))
                        .Sum(h => h.TongTien ?? 0);
                }

                _allKhachHangList = new ObservableCollection<KhachHang>(list);
                FilterKhachHangList();
            }
            OnPropertyChanged(nameof(KhachHangList));
        }

        /// <summary>
        /// Lọc danh sách khách hàng theo loại và từ khóa tìm kiếm.
        /// </summary>
        private void FilterKhachHangList()
        {
            if (_allKhachHangList == null)
            {
                KhachHangList = new ObservableCollection<KhachHang>();
                return;
            }

            var filtered = _allKhachHangList.AsEnumerable();

            // Lọc theo loại khách hàng nếu có chọn
            if (SelectedLoaiKhachHangFilter != null && SelectedLoaiKhachHangFilter.MaLoaiKhachHang != 0)
            {
                filtered = filtered.Where(kh => kh.MaLoaiKhachHang == SelectedLoaiKhachHangFilter.MaLoaiKhachHang);
            }

            // Lọc theo tên hoặc số điện thoại nếu có nhập từ khóa
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var search = SearchText.Trim().ToLower();
                filtered = filtered.Where(kh =>
                    (!string.IsNullOrEmpty(kh.HoTenKhachHang) && kh.HoTenKhachHang.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(kh.SoDienThoai) && kh.SoDienThoai.ToLower().Contains(search))
                );
            }

            KhachHangList = new ObservableCollection<KhachHang>(filtered);
        }

        /// <summary>
        /// Thêm mới khách hàng vào DB, kiểm tra trùng số điện thoại/email.
        /// </summary>
        private void SaveAddKhachHang()
        {
            if (string.IsNullOrWhiteSpace(AddKhachHang.HoTenKhachHang) ||
                string.IsNullOrWhiteSpace(AddKhachHang.SoDienThoai) ||
                string.IsNullOrWhiteSpace(AddKhachHang.Email))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin bắt buộc.");
                return;
            }

            using var db = new QuanLiLinhKienContext();

            // Kiểm tra trùng số điện thoại hoặc email với tất cả khách hàng (kể cả đã xóa)
            bool isDuplicate = db.KhachHangs
                .Where(kh => kh.IsDeleted == null || kh.IsDeleted == false)
                .Any(kh => kh.SoDienThoai == AddKhachHang.SoDienThoai || kh.Email == AddKhachHang.Email);

            if (isDuplicate)
            {
                MessageBox.Show("Số điện thoại hoặc email đã tồn tại trong hệ thống.");
                return;
            }

            try
            {
                // Gán loại "Khách hàng mới" cho khách mới thêm
                var loaiMoi = GetOrCreateKhachHangMoiType(db);
                AddKhachHang.MaLoaiKhachHang = loaiMoi.MaLoaiKhachHang;

                db.KhachHangs.Add(AddKhachHang);
                db.SaveChanges();

                // Lấy lại khách hàng vừa thêm để cập nhật UI
                var added = db.KhachHangs
                    .Include(x => x.MaLoaiKhachHangNavigation)
                    .AsNoTracking()
                    .FirstOrDefault(x => x.SoDienThoai == AddKhachHang.SoDienThoai && x.Email == AddKhachHang.Email);

                if (added != null)
                {
                    _allKhachHangList.Add(added);
                    FilterKhachHangList();
                }

                WeakReferenceMessenger.Default.Send(new CustomerChangedMessage("Changed"));
                IsAddPopupVisible = false;
                AddKhachHang = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể thêm khách hàng: " + ex.Message);
            }
        }

        /// <summary>
        /// Xóa mềm khách hàng được chọn (IsDeleted = true).
        /// </summary>
        private void XoaKhachHang()
        {
            if (SelectedKhachHang == null) return;

            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa khách hàng \"{SelectedKhachHang.HoTenKhachHang}\"?",
                "Xác nhận xóa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            using var db = new QuanLiLinhKienContext();
            var kh = db.KhachHangs
                .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                .FirstOrDefault(x => x.MaKhachHang == SelectedKhachHang.MaKhachHang);
            if (kh != null)
            {
                kh.IsDeleted = true;
                db.SaveChanges();

                var removeItem = _allKhachHangList.FirstOrDefault(x => x.MaKhachHang == kh.MaKhachHang);
                if (removeItem != null)
                {
                    _allKhachHangList.Remove(removeItem);
                    FilterKhachHangList();
                }
            }
            WeakReferenceMessenger.Default.Send(new CustomerChangedMessage("Changed"));
            SelectedKhachHang = null;
        }

        /// <summary>
        /// Mở popup sửa khách hàng, copy dữ liệu sang EditKhachHang.
        /// </summary>
        private void OpenEditKhachHang()
        {
            if (SelectedKhachHang != null)
            {
                EditKhachHang = new KhachHang
                {
                    MaKhachHang = SelectedKhachHang.MaKhachHang,
                    HoTenKhachHang = SelectedKhachHang.HoTenKhachHang,
                    GioiTinh = SelectedKhachHang.GioiTinh,
                    SoDienThoai = SelectedKhachHang.SoDienThoai,
                    Email = SelectedKhachHang.Email,
                    DiaChi = SelectedKhachHang.DiaChi,
                    SoLanMua = SelectedKhachHang.SoLanMua,
                    MaLoaiKhachHang = SelectedKhachHang.MaLoaiKhachHang
                };
                IsEditPopupVisible = true;
            }
        }

        /// <summary>
        /// Lưu thông tin sửa khách hàng vào DB, kiểm tra trùng số điện thoại/email.
        /// </summary>
        private void SaveEditKhachHang()
        {
            if (EditKhachHang == null)
                return;

            using var db = new QuanLiLinhKienContext();
            var kh = db.KhachHangs
                .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                .FirstOrDefault(x => x.MaKhachHang == EditKhachHang.MaKhachHang);
            if (kh != null)
            {
                // Kiểm tra trùng số điện thoại/email với khách khác
                bool isDuplicate = db.KhachHangs
                    .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                    .Any(x => x.MaKhachHang != EditKhachHang.MaKhachHang &&
                              (x.SoDienThoai == EditKhachHang.SoDienThoai || x.Email == EditKhachHang.Email));
                if (isDuplicate)
                {
                    MessageBox.Show("Số điện thoại hoặc email đã tồn tại.");
                    return;
                }

                kh.HoTenKhachHang = EditKhachHang.HoTenKhachHang;
                kh.GioiTinh = EditKhachHang.GioiTinh;
                kh.SoDienThoai = EditKhachHang.SoDienThoai;
                kh.Email = EditKhachHang.Email;
                kh.DiaChi = EditKhachHang.DiaChi;
                kh.MaLoaiKhachHang = EditKhachHang.MaLoaiKhachHang;
                db.SaveChanges();

                // Cập nhật lại trong danh sách
                var updated = db.KhachHangs
                    .Include(x => x.MaLoaiKhachHangNavigation)
                    .AsNoTracking()
                    .FirstOrDefault(x => x.MaKhachHang == EditKhachHang.MaKhachHang);
                if (updated != null)
                {
                    var idx = _allKhachHangList.IndexOf(_allKhachHangList.FirstOrDefault(x => x.MaKhachHang == updated.MaKhachHang));
                    if (idx >= 0)
                    {
                        _allKhachHangList[idx] = updated;
                        FilterKhachHangList();
                    }
                }
            }
            WeakReferenceMessenger.Default.Send(new CustomerChangedMessage("Changed"));
            LoadKhachHangList();
            IsEditPopupVisible = false;
            EditKhachHang = null;
        }

        /// <summary>
        /// Lấy hoặc tạo loại khách hàng "Khách hàng mới" nếu chưa có trong DB.
        /// </summary>
        private LoaiKhachHang GetOrCreateKhachHangMoiType(QuanLiLinhKienContext db)
        {
            var loaiMoi = db.LoaiKhachHangs
                .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                .Where(l => l.TenLoaiKhachHang != null)
                .Where(l => l.TenLoaiKhachHang.ToLower() == LoaiKhachHangConstants.KHACH_HANG_MOI.ToLower())
                .FirstOrDefault();

            if (loaiMoi == null)
            {
                loaiMoi = new LoaiKhachHang
                {
                    TenLoaiKhachHang = LoaiKhachHangConstants.KHACH_HANG_MOI,
                    MoTa = "Khách hàng vừa được thêm vào hệ thống",
                    IsDeleted = false
                };
                db.LoaiKhachHangs.Add(loaiMoi);
                db.SaveChanges();
            }

            return loaiMoi;
        }

        #endregion

        #region ================== Lịch Sử Giao Dịch ==================

        /// <summary>
        /// Xem lịch sử giao dịch (hóa đơn) của khách hàng được chọn.
        /// </summary>
        private void XemLichSuGiaoDich()
        {
            if (SelectedKhachHang == null) return;

            try
            {
                var tenKhachHang = SelectedKhachHang.HoTenKhachHang;
                var maKhachHang = SelectedKhachHang.MaKhachHang;

                using (var db = new QuanLiLinhKienContext())
                {
                    // Lấy danh sách mã hóa đơn của khách hàng
                    var hoaDonIds = db.HoaDons
                        .Where(h => h.MaKhachHang == maKhachHang && (h.IsDeleted == null || h.IsDeleted == false))
                        .Select(h => h.MaHoaDon)
                        .ToList();

                    var fullHoaDons = new List<HoaDon>();

                    // Lấy chi tiết từng hóa đơn (bao gồm nhân viên, chi tiết sản phẩm, dịch vụ)
                    foreach (var id in hoaDonIds)
                    {
                        var hoaDon = db.HoaDons
                            .AsNoTracking()
                            .FirstOrDefault(h => h.MaHoaDon == id);

                        if (hoaDon != null)
                        {
                            hoaDon.MaNhanVienNavigation = db.NhanViens
                                .AsNoTracking()
                                .FirstOrDefault(nv => nv.MaNhanVien == hoaDon.MaNhanVien);

                            hoaDon.ChiTietHoaDons = db.ChiTietHoaDons
                                .Where(ct => ct.MaHoaDon == hoaDon.MaHoaDon &&
                                            (ct.IsDeleted == null || ct.IsDeleted == false))
                                .AsNoTracking()
                                .ToList();

                            hoaDon.ChiTietHoaDon_DichVus = db.ChiTietHoaDon_DichVus
                                .Where(ct => ct.MaHoaDon == hoaDon.MaHoaDon &&
                                            (ct.IsDeleted == null || ct.IsDeleted == false))
                                .AsNoTracking()
                                .ToList();

                            fullHoaDons.Add(hoaDon);
                        }
                    }

                    // Sắp xếp hóa đơn mới nhất lên đầu
                    fullHoaDons = fullHoaDons.OrderByDescending(h => h.NgayLapHoaDon).ToList();
                    LichSuGiaoDich = new ObservableCollection<HoaDon>(fullHoaDons);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải lịch sử giao dịch: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            IsLichSuPopupVisible = true;
        }

        #endregion

        #region ================== Phân Loại Khách Hàng ==================
            
        /// <summary>
        /// Phân loại lại toàn bộ khách hàng - CHỈ DỰA TRÊN DOANH SỐ
        /// </summary>
        private void ReclassifyAllCustomers()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var khachHangs = db.KhachHangs
                    .Where(k => k.IsDeleted != true)
                    .Where(k => k.MaLoaiKhachHangNavigation.TenLoaiKhachHang != LoaiKhachHangConstants.KHACH_LE)
                    .ToList();

                var loaiKhachHangList = db.LoaiKhachHangs
                    .Where(l => l.IsDeleted != true)
                    .Where(l => l.TenLoaiKhachHang != LoaiKhachHangConstants.KHACH_LE)
                    .ToList();

                var loaiMoi = loaiKhachHangList.FirstOrDefault(l => 
                    l.TenLoaiKhachHang.ToLower().Contains("mới"));
                var loaiThanThiet = loaiKhachHangList.FirstOrDefault(l => 
                    l.TenLoaiKhachHang.ToLower().Contains("thân thiết"));
                var loaiVip = loaiKhachHangList.FirstOrDefault(l => 
                    l.TenLoaiKhachHang.ToLower().Contains("vip"));
                var loaiSi = loaiKhachHangList.FirstOrDefault(l => 
                    l.TenLoaiKhachHang.ToLower().Contains("sỉ"));

                foreach (var khachHang in khachHangs)
                {
                    // Tính tổng doanh số
                    decimal tongDoanhSo = db.HoaDons
                        .Where(h => h.MaKhachHang == khachHang.MaKhachHang && 
                                   (h.IsDeleted == null || h.IsDeleted == false))
                        .Sum(h => h.TongTien ?? 0);

                    khachHang.TongDoanhSo = tongDoanhSo;

                    // Đếm số lần mua (chỉ để thống kê, không dùng để phân loại)
                    int soLanMua = db.HoaDons
                        .Where(h => h.MaKhachHang == khachHang.MaKhachHang && 
                                   (h.IsDeleted == null || h.IsDeleted == false))
                        .Count();

                    khachHang.SoLanMua = soLanMua;

                    // ✅ LOGIC PHÂN LOẠI MỚI: CHỈ DỰA TRÊN DOANH SỐ
                    if (tongDoanhSo >= 100000000 && loaiSi != null)
                    {
                        // Khách sỉ: >= 100 triệu
                        khachHang.MaLoaiKhachHang = loaiSi.MaLoaiKhachHang;
                    }
                    else if (tongDoanhSo >= 50000000 && loaiVip != null)
                    {
                        // Khách VIP: >= 50 triệu
                        khachHang.MaLoaiKhachHang = loaiVip.MaLoaiKhachHang;
                    }
                    else if (tongDoanhSo >= 10000000 && loaiThanThiet != null)
                    {
                        // Khách thân thiết: >= 10 triệu
                        khachHang.MaLoaiKhachHang = loaiThanThiet.MaLoaiKhachHang;
                    }
                    else if (loaiMoi != null)
                    {
                        // Khách mới: < 10 triệu
                        khachHang.MaLoaiKhachHang = loaiMoi.MaLoaiKhachHang;
                    }
                }

                db.SaveChanges();
                LoadCustomerTypeStatistics();
                LoadKhachHangList();
            }

            MessageBox.Show("Đã phân loại lại tất cả khách hàng chỉ dựa trên doanh số!", "Thông báo",
                MessageBoxButton.OK, MessageBoxImage.Information);

            WeakReferenceMessenger.Default.Send(new CustomerChangedMessage("ReclassifyAll"));
        }

        #endregion

        #region ================== Validation Tracking ==================

        // Theo dõi các field đã được tương tác để chỉ validate khi cần
        private HashSet<string> _touchedFields = new HashSet<string>();
        private HashSet<string> _editTouchedFields = new HashSet<string>();

        #endregion

        #region ================== IDataErrorInfo ==================

        /// <summary>
        /// Validation cho các trường nhập liệu (kiểm tra trùng tên loại khách hàng).
        /// </summary>
        public string this[string columnName]
        {
            get
            {
                switch (columnName)
                {
                    case nameof(AddKhachHang_HoTenKhachHang):
                        if (!_touchedFields.Contains(columnName)) return null; // Chỉ validate khi đã touch
                        if (string.IsNullOrWhiteSpace(AddKhachHang_HoTenKhachHang))
                            return "Vui lòng nhập họ tên khách hàng.";
                        if (AddKhachHang_HoTenKhachHang.Length > 100)
                            return "Họ tên tối đa 100 ký tự.";
                        break;
                    case nameof(AddKhachHang_SoDienThoai):
                        if (!_touchedFields.Contains(columnName)) return null;
                        if (string.IsNullOrWhiteSpace(AddKhachHang_SoDienThoai))
                            return "Vui lòng nhập số điện thoại.";
                        if (AddKhachHang_SoDienThoai.Length > 15)
                            return "Số điện thoại tối đa 15 ký tự.";
                        if (!string.IsNullOrWhiteSpace(AddKhachHang_SoDienThoai) &&
                            !System.Text.RegularExpressions.Regex.IsMatch(AddKhachHang_SoDienThoai, @"^0\d{9}$"))
                            return "Số điện thoại không hợp lệ. Định dạng: 0xxxxxxxxx";
                        break;
                    case nameof(AddKhachHang_Email):
                        if (!_touchedFields.Contains(columnName)) return null;
                        if (string.IsNullOrWhiteSpace(AddKhachHang_Email))
                            return "Vui lòng nhập email.";
                        if (AddKhachHang_Email.Length > 100)
                            return "Email tối đa 100 ký tự.";
                        if (!string.IsNullOrWhiteSpace(AddKhachHang_Email) &&
                            !System.Text.RegularExpressions.Regex.IsMatch(AddKhachHang_Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                            return "Email không hợp lệ.";
                        break;
                    case nameof(AddKhachHang_DiaChi):
                        if (!_touchedFields.Contains(columnName)) return null;
                        if (!string.IsNullOrWhiteSpace(AddKhachHang_DiaChi) && AddKhachHang_DiaChi.Length > 255)
                            return "Địa chỉ tối đa 255 ký tự.";
                        break;
                    // Tương tự cho EditKhachHang
                    case nameof(EditKhachHang_HoTenKhachHang):
                        if (!_editTouchedFields.Contains(columnName)) return null;
                        if (string.IsNullOrWhiteSpace(EditKhachHang_HoTenKhachHang))
                            return "Vui lòng nhập họ tên khách hàng.";
                        if (EditKhachHang_HoTenKhachHang.Length > 100)
                            return "Họ tên tối đa 100 ký tự.";
                        break;
                    case nameof(EditKhachHang_SoDienThoai):
                        if (!_editTouchedFields.Contains(columnName)) return null;
                        if (string.IsNullOrWhiteSpace(EditKhachHang_SoDienThoai))
                            return "Vui lòng nhập số điện thoại.";
                        if (EditKhachHang_SoDienThoai.Length > 15)
                            return "Số điện thoại tối đa 15 ký tự.";
                        if (!string.IsNullOrWhiteSpace(EditKhachHang_SoDienThoai) &&
                            !System.Text.RegularExpressions.Regex.IsMatch(EditKhachHang_SoDienThoai, @"^0\d{9}$"))
                            return "Số điện thoại không hợp lệ. Định dạng: 0xxxxxxxxx";
                        break;
                    case nameof(EditKhachHang_Email):
                        if (!_editTouchedFields.Contains(columnName)) return null;
                        if (string.IsNullOrWhiteSpace(EditKhachHang_Email))
                            return "Vui lòng nhập email.";
                        if (EditKhachHang_Email.Length > 100)
                            return "Email tối đa 100 ký tự.";
                        if (!string.IsNullOrWhiteSpace(EditKhachHang_Email) &&
                            !System.Text.RegularExpressions.Regex.IsMatch(EditKhachHang_Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                            return "Email không hợp lệ.";
                        break;
                    case nameof(EditKhachHang_DiaChi):
                        if (!_editTouchedFields.Contains(columnName)) return null;
                        if (!string.IsNullOrWhiteSpace(EditKhachHang_DiaChi) && EditKhachHang_DiaChi.Length > 255)
                            return "Địa chỉ tối đa 255 ký tự.";
                        break;
                }
                return null;
            }
        }

        public string Error => null;

        #endregion

        // Thay thế các proxy property hiện tại
        public string AddKhachHang_HoTenKhachHang
        {
            get => AddKhachHang?.HoTenKhachHang ?? string.Empty;
            set
            {
                if (AddKhachHang != null)
                {
                    _touchedFields.Add(nameof(AddKhachHang_HoTenKhachHang)); // Mark as touched
                    AddKhachHang.HoTenKhachHang = value;
                    OnPropertyChanged(nameof(AddKhachHang_HoTenKhachHang));
                    ((RelayCommand)SaveAddKhachHangCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string AddKhachHang_SoDienThoai
        {
            get => AddKhachHang?.SoDienThoai ?? string.Empty;
            set
            {
                if (AddKhachHang != null)
                {
                    _touchedFields.Add(nameof(AddKhachHang_SoDienThoai));
                    AddKhachHang.SoDienThoai = value;
                    OnPropertyChanged(nameof(AddKhachHang_SoDienThoai));
                    ((RelayCommand)SaveAddKhachHangCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string AddKhachHang_Email
        {
            get => AddKhachHang?.Email ?? string.Empty;
            set
            {
                if (AddKhachHang != null)
                {
                    _touchedFields.Add(nameof(AddKhachHang_Email));
                    AddKhachHang.Email = value;
                    OnPropertyChanged(nameof(AddKhachHang_Email));
                    ((RelayCommand)SaveAddKhachHangCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string AddKhachHang_DiaChi
        {
            get => AddKhachHang?.DiaChi ?? string.Empty;
            set
            {
                if (AddKhachHang != null)
                {
                    _touchedFields.Add(nameof(AddKhachHang_DiaChi));
                    AddKhachHang.DiaChi = value;
                    OnPropertyChanged(nameof(AddKhachHang_DiaChi));
                    ((RelayCommand)SaveAddKhachHangCommand).RaiseCanExecuteChanged();
                }
            }
        }

        // Tương tự cho EditKhachHang
        public string EditKhachHang_HoTenKhachHang
        {
            get => EditKhachHang?.HoTenKhachHang ?? string.Empty;
            set
            {
                if (EditKhachHang != null)
                {
                    _editTouchedFields.Add(nameof(EditKhachHang_HoTenKhachHang));
                    EditKhachHang.HoTenKhachHang = value;
                    OnPropertyChanged(nameof(EditKhachHang_HoTenKhachHang));
                    ((RelayCommand)SaveEditKhachHangCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string EditKhachHang_SoDienThoai
        {
            get => EditKhachHang?.SoDienThoai ?? string.Empty;
            set
            {
                if (EditKhachHang != null)
                {
                    _editTouchedFields.Add(nameof(EditKhachHang_SoDienThoai));
                    EditKhachHang.SoDienThoai = value;
                    OnPropertyChanged(nameof(EditKhachHang_SoDienThoai));
                    ((RelayCommand)SaveEditKhachHangCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string EditKhachHang_Email
        {
            get => EditKhachHang?.Email ?? string.Empty;
            set
            {
                if (EditKhachHang != null)
                {
                    _editTouchedFields.Add(nameof(EditKhachHang_Email));
                    EditKhachHang.Email = value;
                    OnPropertyChanged(nameof(EditKhachHang_Email));
                    ((RelayCommand)SaveEditKhachHangCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string EditKhachHang_DiaChi
        {
            get => EditKhachHang?.DiaChi ?? string.Empty;
            set
            {
                if (EditKhachHang != null)
                {
                    _editTouchedFields.Add(nameof(EditKhachHang_DiaChi));
                    EditKhachHang.DiaChi = value;
                    OnPropertyChanged(nameof(EditKhachHang_DiaChi));
                    ((RelayCommand)SaveEditKhachHangCommand).RaiseCanExecuteChanged();
                }
            }
        }
    }

    /// <summary>
    /// Các hằng số tên loại khách hàng đặc biệt.
    /// </summary>
    public static class LoaiKhachHangConstants
    {
        public const string KHACH_HANG_MOI = "Khách hàng mới";
        public const string KHACH_LE = "Khách lẻ";
        public const string TAT_CA = "Tất cả";
    }
}
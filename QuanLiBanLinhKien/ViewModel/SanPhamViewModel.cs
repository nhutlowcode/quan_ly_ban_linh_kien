using QuanLiBanLinhKien.Models;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Messaging;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel quản lý nghiệp vụ hiển thị, thêm, sửa, xóa, tìm kiếm, phân trang sản phẩm.
    /// </summary>
    public class SanPhamViewModel : BaseViewModel
    {
        #region ================== Model hiển thị sản phẩm ==================

        /// <summary>
        /// Model dùng để hiển thị sản phẩm trên UI (không phải entity gốc).
        /// </summary>
        public class SanPhamHienThi
        {
            public string MaSanPham { get; set; }
            public string Ten { get; set; }
            public string Loai { get; set; }
            public int SoLuong { get; set; }
            public decimal Gia { get; set; }
            public string MoTa { get; set; }
            public string Anh { get; set; }
        }

        #endregion

        #region ================== Danh sách dữ liệu & thuộc tính phân trang ==================

        // Danh sách sản phẩm hiển thị (sau khi lọc, phân trang)
        public ObservableCollection<SanPhamHienThi> DanhSachSanPham { get; set; } = new();

        // Danh sách sản phẩm kho (dùng cho popup thêm/sửa)
        public ObservableCollection<SanPhamKho> DanhSachSanPhamKho { get; set; } = new();

        // Danh sách loại sản phẩm cho filter
        public ObservableCollection<LoaiSanPham> DanhSachLoaiSanPham { get; set; } = new();

        // Số sản phẩm mỗi trang
        private int _pageSize = 24;
        // Trang hiện tại
        private int _currentPage = 1;
        public int CurrentPage
        {
            get => _currentPage;
            set { _currentPage = value; OnPropertyChanged(); ApplyPaging(); }
        }
        // Tổng số trang
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(DanhSachSanPham.Count / (double)_pageSize));

        // Danh sách sản phẩm hiển thị trên trang hiện tại (phân trang)
        public IEnumerable<SanPhamHienThi> DanhSachSanPhamHienThi =>
            DanhSachSanPham.Where(sp => !string.IsNullOrWhiteSpace(sp.Anh) && !string.IsNullOrWhiteSpace(sp.MoTa))
                           .Skip((CurrentPage - 1) * _pageSize)
                           .Take(_pageSize);

        // Danh sách sản phẩm kho chưa được thêm vào hiển thị
        public IEnumerable<SanPhamKho> DanhSachSanPhamKhoChuaThem
        {
            get
            {
                var ketQua = DanhSachSanPhamKho.Where(kho =>
                    !DanhSachSanPham.Any(h => h.MaSanPham == kho.MaSanPham &&
                                             !string.IsNullOrWhiteSpace(h.Anh) &&
                                             !string.IsNullOrWhiteSpace(h.MoTa)));

                // Áp dụng filter theo loại sản phẩm nếu có
                if (LoaiDuocChon != null && LoaiDuocChon.TenLoaiSanPham != "Tất cả")
                {
                    ketQua = ketQua.Where(kho => kho.Loai == LoaiDuocChon.TenLoaiSanPham);
                }

                return ketQua;
            }
        }

        // Có thể chuyển trang trước/sau không
        public bool CanPreviousPage => CurrentPage > 1;
        public bool CanNextPage => CurrentPage < TotalPages;

        #endregion

        #region ================== Command cho UI ==================

        public ICommand MoPopupCommand { get; }
        public ICommand HuyCommand { get; }
        public ICommand LuuSanPhamCommand { get; }
        public ICommand ChonAnhCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand SuaSanPhamCommand { get; }
        public ICommand XoaSanPhamCommand { get; }
        public ICommand LuuSuaSanPhamCommand { get; }
        public ICommand DongSuaSanPhamCommand { get; }
        public ICommand ChonAnhSuaCommand { get; }
        public ICommand LocSanPhamCommand { get; }
        public ICommand NextPageCommand { get; }
        public ICommand PreviousPageCommand { get; }
        public ICommand FirstPageCommand { get; }
        public ICommand LastPageCommand { get; }
        public ICommand LamMoiDuLieuCommand { get; }
        public ICommand XoaTimKiemCommand { get; }

        #endregion

        #region ================== Thuộc tính popup, thêm/sửa sản phẩm ==================

        // Trạng thái mở popup thêm sản phẩm
        private bool _isPopupOpen;
        public bool IsPopupOpen { get => _isPopupOpen; set { _isPopupOpen = value; OnPropertyChanged(); } }

        // Trạng thái mở popup sửa sản phẩm
        private bool _isEditPopupOpen;
        public bool IsEditPopupOpen { get => _isEditPopupOpen; set { _isEditPopupOpen = value; OnPropertyChanged(); } }

        // Sản phẩm kho được chọn để thêm/sửa
        private SanPhamKho _sanPhamKhoDuocChon;
        public SanPhamKho SanPhamKhoDuocChon
        {
            get => _sanPhamKhoDuocChon;
            set
            {
                if (_isRefreshing)
                {
                    _sanPhamKhoDuocChon = value;
                    OnPropertyChanged();
                    return;
                }

                if (_sanPhamKhoDuocChon?.MaSanPham != value?.MaSanPham)
                {
                    _sanPhamKhoDuocChon = value;
                    OnPropertyChanged();

                    if (value != null)
                    {
                        GiaBanMoi = value.GiaBan;
                        var maSanPham = int.Parse(value.MaSanPham);
                        var sp = DataProvider.Ins.Db.SanPhams.FirstOrDefault(x => x.MaSanPham == maSanPham);
                        MoTaMoi = sp?.MoTa ?? "";
                        AnhMoi = sp?.HinhAnh ?? "";
                    }
                }
            }
        }

        // Thông tin nhập mới cho sản phẩm
        private string _moTaMoi;
        public string MoTaMoi { get => _moTaMoi; set { _moTaMoi = value; OnPropertyChanged(); } }

        private string _anhMoi;
        public string AnhMoi { get => _anhMoi; set { _anhMoi = value; OnPropertyChanged(); } }

        private decimal _giaBanMoi;
        public decimal GiaBanMoi { get => _giaBanMoi; set { _giaBanMoi = value; OnPropertyChanged(); } }

        // Sản phẩm đang sửa
        private SanPhamHienThi _sanPhamDangSua;
        public SanPhamHienThi SanPhamDangSua { get => _sanPhamDangSua; set { _sanPhamDangSua = value; OnPropertyChanged(); } }

        private string _moTaSua;
        public string MoTaSua { get => _moTaSua; set { _moTaSua = value; OnPropertyChanged(); } }

        private string _anhSua;
        public string AnhSua { get => _anhSua; set { _anhSua = value; OnPropertyChanged(); } }

        private decimal _giaBanSua;
        public decimal GiaBanSua { get => _giaBanSua; set { _giaBanSua = value; OnPropertyChanged(); } }

        #endregion

        #region ================== Thuộc tính chọn/lọc/sắp xếp ==================

        // Sản phẩm đang được chọn trên UI
        private SanPhamHienThi _sanPhamDangChon;
        public SanPhamHienThi SanPhamDangChon
        {
            get => _sanPhamDangChon;
            set { _sanPhamDangChon = value; OnPropertyChanged(); }
        }

        // Từ khóa tìm kiếm
        private string _tuKhoa;
        public string TuKhoa
        {
            get => _tuKhoa;
            set { _tuKhoa = value; OnPropertyChanged(); LocSanPham(); }
        }

        // Loại sản phẩm được chọn để lọc - THÊM REFRESH COMBOBOX KHI THAY ĐỔI
        private LoaiSanPham _loaiDuocChon;
        public LoaiSanPham LoaiDuocChon
        {
            get => _loaiDuocChon;
            set { 
                _loaiDuocChon = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(DanhSachSanPhamKhoChuaThem)); // Thêm dòng này
                LocSanPham(); 
            }
        }

        // Sắp xếp
        private string _sortBy = "Ten";
        public string SortBy
        {
            get => _sortBy;
            set { _sortBy = value; OnPropertyChanged(); SortProducts(); }
        }

        private bool _isAscending = true;
        public bool IsAscending
        {
            get => _isAscending;
            set { _isAscending = value; OnPropertyChanged(); SortProducts(); }
        }

        #endregion

        #region ================== Đồng bộ dữ liệu & timer tự động refresh ==================

        private DispatcherTimer _refreshTimer;
        private bool _isRefreshing = false;
        private readonly object _dbLock = new object();

        #endregion

        #region ================== Khởi tạo ViewModel ==================

        public SanPhamViewModel()
        {
            // Lấy danh sách sản phẩm kho từ database
            DanhSachSanPhamKho = new ObservableCollection<SanPhamKho>(
                DataProvider.Ins.Db.SanPhams
                    .Where(sp => sp.IsDeleted == false || sp.IsDeleted == null)
                    .Select(sp => new SanPhamKho
                    {
                        MaSanPham = sp.MaSanPham.ToString(),
                        TenSanPham = sp.TenSanPham,
                        Loai = sp.MaLoaiSanPhamNavigation != null ? sp.MaLoaiSanPhamNavigation.TenLoaiSanPham : "",
                        SoLuong = DataProvider.Ins.Db.Khos
                            .Where(k => k.MaSanPham == sp.MaSanPham)
                            .Sum(k => k.TonKho ?? 0),
                        GiaBan = (
                            sp.ChiTietNhapKhos
                                .OrderByDescending(ct => ct.NhapKho.NgayNhap)
                                .Select(ct => (decimal?)ct.GiaBan)
                                .FirstOrDefault(gb => gb != null && gb > 0)
                            ?? sp.GiaBan
                            ?? 0m
                        )
                    })
                    .Where(sp => sp.SoLuong > 0)
                    .ToList()
            );

            // Lấy danh sách sản phẩm hiển thị
            DanhSachSanPham = new ObservableCollection<SanPhamHienThi>(
                DataProvider.Ins.Db.SanPhams
                    .Where(sp => sp.IsDeleted == false || sp.IsDeleted == null)
                    .Select(sp => new SanPhamHienThi
                    {
                        MaSanPham = sp.MaSanPham.ToString(),
                        Ten = sp.TenSanPham,
                        Loai = sp.MaLoaiSanPhamNavigation != null ? sp.MaLoaiSanPhamNavigation.TenLoaiSanPham : "",
                        SoLuong = DataProvider.Ins.Db.Khos
                            .Where(k => k.MaSanPham == sp.MaSanPham)
                            .Sum(k => k.TonKho ?? 0),
                        Gia = (
                            sp.ChiTietNhapKhos
                                .Where(ct => ct.SoLuong > ct.SoLuongDaBan)
                                .OrderBy(ct => ct.NhapKho.NgayNhap)
                                .Select(ct => (decimal?)ct.GiaBan)
                                .FirstOrDefault()
                            ?? sp.GiaBan
                            ?? 0m
                        ),
                        MoTa = sp.MoTa ?? "",
                        Anh = sp.HinhAnh
                    })
                    .Where(sp => !string.IsNullOrEmpty(sp.Anh) &&
                                 !string.IsNullOrEmpty(sp.MoTa) &&
                                 sp.SoLuong > 0)
                    .ToList()
            );

            // Lấy danh sách loại sản phẩm cho filter
            DanhSachLoaiSanPham = new ObservableCollection<LoaiSanPham>(
                DataProvider.Ins.Db.LoaiSanPhams
                    .Where(lsp => lsp.IsDeleted == false || lsp.IsDeleted == null)
                    .ToList()
            );
            // Thêm loại "Tất cả"
            DanhSachLoaiSanPham.Insert(0, new LoaiSanPham { MaLoaiSanPham = 0, TenLoaiSanPham = "Tất cả" });
            LoaiDuocChon = DanhSachLoaiSanPham.FirstOrDefault();

            // Khởi tạo command cho UI
            MoPopupCommand = new RelayCommand(() => { IsPopupOpen = true; ResetPopup(); });
            HuyCommand = new RelayCommand(() => { IsPopupOpen = false; ResetPopup(); });
            LuuSanPhamCommand = new RelayCommand(LuuSanPham, () => SanPhamKhoDuocChon != null);
            ChonAnhCommand = new RelayCommand(ChonAnh);
            ResetCommand = new RelayCommand(ResetPopup);
            SuaSanPhamCommand = new RelayCommand<SanPhamHienThi>(MoPopupSuaSanPham);
            XoaSanPhamCommand = new RelayCommand<SanPhamHienThi>(XoaSanPham);
            LuuSuaSanPhamCommand = new RelayCommand(LuuSuaSanPham);
            DongSuaSanPhamCommand = new RelayCommand(() => { IsEditPopupOpen = false; });
            ChonAnhSuaCommand = new RelayCommand(ChonAnhSua);
            LocSanPhamCommand = new RelayCommand(() => LocSanPham());
            FirstPageCommand = new RelayCommand(FirstPage, () => CanPreviousPage);
            LastPageCommand = new RelayCommand(LastPage, () => CanNextPage);
            NextPageCommand = new RelayCommand(NextPage, () => CanNextPage);
            PreviousPageCommand = new RelayCommand(PreviousPage, () => CanPreviousPage);
            LamMoiDuLieuCommand = new RelayCommand(LamMoiDuLieu);
            XoaTimKiemCommand = new RelayCommand(XoaTimKiem);

            // Đăng ký lắng nghe thay đổi CurrentUser để update quyền
            CustomModels.CurrentUser.UserChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(IsManager));
                OnPropertyChanged(nameof(CanEditProducts));
                OnPropertyChanged(nameof(CanDeleteProducts));
            };

            // Khởi tạo timer tự động refresh dữ liệu sản phẩm
            _refreshTimer = new DispatcherTimer();
            _refreshTimer.Interval = TimeSpan.FromSeconds(10);
            _refreshTimer.Tick += async (s, e) =>
            {
                if (_isRefreshing)
                    return;

                _isRefreshing = true;
                await Task.Run(() =>
                {
                    var sanPhamKhoList = GetDanhSachSanPhamKhoFromDB();
                    var sanPhamList = GetDanhSachSanPhamFromDB(LoaiDuocChon, TuKhoa);

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        UpdateDanhSachSanPhamKho(sanPhamKhoList);
                        UpdateDanhSachSanPham(sanPhamList, false);
                        _isRefreshing = false;
                    });
                });
            };
            _refreshTimer.Start();
        }

        #endregion

        #region ================== Xử lý nghiệp vụ sản phẩm ==================

        /// <summary>
        /// Lưu thông tin sản phẩm mới (thêm mô tả, ảnh, giá bán).
        /// </summary>
        private void LuuSanPham()
        {
            if (SanPhamKhoDuocChon == null) return;

            if (GiaBanMoi <= 0)
            {
                MessageBox.Show("Giá bán phải lớn hơn 0", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var maSanPham = int.Parse(SanPhamKhoDuocChon.MaSanPham);
            var sanPham = DataProvider.Ins.Db.SanPhams.FirstOrDefault(sp => sp.MaSanPham == maSanPham);
            if (sanPham != null)
            {
                sanPham.HinhAnh = AnhMoi;
                sanPham.MoTa = MoTaMoi;

                var chiTietNhap = sanPham.ChiTietNhapKhos?
                    .OrderByDescending(ct => ct.NhapKho.NgayNhap)
                    .FirstOrDefault();
                if (chiTietNhap != null)
                {
                    chiTietNhap.GiaBan = GiaBanMoi;
                }

                DataProvider.Ins.Db.SaveChanges();
            }

            WeakReferenceMessenger.Default.Send(new ProductChangedMessage("Changed"));
            LocSanPham();
            RefreshDanhSachSanPhamKho();
            ResetPopup();

            MessageBox.Show("Lưu thông tin sản phẩm thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);

            
        }

        /// <summary>
        /// Mở popup sửa sản phẩm, load dữ liệu vào form sửa.
        /// </summary>
        private void MoPopupSuaSanPham(SanPhamHienThi sp)
        {
            if (sp == null) return;
            SanPhamDangSua = sp;
            MoTaSua = sp.MoTa;
            AnhSua = sp.Anh;
            GiaBanSua = sp.Gia;
            IsEditPopupOpen = true;
        }

        /// <summary>
        /// Xóa mô tả và ảnh sản phẩm (không xóa vật lý sản phẩm).
        /// </summary>
        private void XoaSanPham(SanPhamHienThi sp)
        {
            if (sp == null) return;
            if (MessageBox.Show($"Bạn có chắc chắn muốn xóa sản phẩm \"{sp.Ten}\" không?", "Xác nhận xóa", MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.OK)
            {
                var sanPham = DataProvider.Ins.Db.SanPhams.FirstOrDefault(x => x.MaSanPham.ToString() == sp.MaSanPham);
                if (sanPham != null)
                {
                    sanPham.HinhAnh = null;
                    sanPham.MoTa = null;
                    DataProvider.Ins.Db.SaveChanges();
                }
                WeakReferenceMessenger.Default.Send(new ProductChangedMessage("Changed"));
                LocSanPham();
                RefreshDanhSachSanPhamKho();
            }
        }

        /// <summary>
        /// Lưu thông tin sửa sản phẩm.
        /// </summary>
        private void LuuSuaSanPham()
        {
            if (SanPhamDangSua == null) return;
            var sp = DataProvider.Ins.Db.SanPhams.FirstOrDefault(x => x.MaSanPham.ToString() == SanPhamDangSua.MaSanPham);
            if (sp != null)
            {
                sp.HinhAnh = AnhSua;
                sp.MoTa = MoTaSua;

                var chiTietNhap = sp.ChiTietNhapKhos?
                    .OrderByDescending(ct => ct.NhapKho.NgayNhap)
                    .FirstOrDefault();
                if (chiTietNhap != null)
                {
                    chiTietNhap.GiaBan = GiaBanSua;
                }

                DataProvider.Ins.Db.SaveChanges();
            }
            WeakReferenceMessenger.Default.Send(new ProductChangedMessage("Changed"));
            LocSanPham();
            RefreshDanhSachSanPhamKho();
            IsEditPopupOpen = false;
        }

        /// <summary>
        /// Lọc sản phẩm theo loại, từ khóa.
        /// </summary>
        private void LocSanPham(bool resetPage = true)
        {
            var danhSach = GetDanhSachSanPhamFromDB(LoaiDuocChon, TuKhoa);
            UpdateDanhSachSanPham(danhSach, resetPage);
        }

        /// <summary>
        /// Làm mới danh sách sản phẩm kho từ DB.
        /// </summary>
        private void RefreshDanhSachSanPhamKho()
        {
            var list = GetDanhSachSanPhamKhoFromDB();
            UpdateDanhSachSanPhamKho(list);
        }

        #endregion

        #region ================== Truy vấn dữ liệu từ DB ==================

        /// <summary>
        /// Lấy danh sách sản phẩm kho từ DB.
        /// </summary>
        private List<SanPhamKho> GetDanhSachSanPhamKhoFromDB()
        {
            lock (_dbLock)
            {
                return DataProvider.Ins.Db.SanPhams
                    .Where(sp => sp.IsDeleted == false || sp.IsDeleted == null)
                    .Select(sp => new SanPhamKho
                    {
                        MaSanPham = sp.MaSanPham.ToString(),
                        TenSanPham = sp.TenSanPham,
                        Loai = sp.MaLoaiSanPhamNavigation != null ? sp.MaLoaiSanPhamNavigation.TenLoaiSanPham : "",
                        SoLuong = DataProvider.Ins.Db.Khos
                            .Where(k => k.MaSanPham == sp.MaSanPham)
                            .Sum(k => k.TonKho ?? 0),
                        GiaBan = (sp.ChiTietNhapKhos
                            .OrderByDescending(ct => ct.NhapKho.NgayNhap)
                            .Select(ct => (decimal?)ct.GiaBan)
                            .FirstOrDefault(gb => gb != null && gb > 0)
                        ?? sp.GiaBan
                        ?? 0m)
                    })
                    .Where(sp => sp.SoLuong > 0)
                    .ToList();
            }
        }

        /// <summary>
        /// Cập nhật danh sách sản phẩm kho trên UI.
        /// </summary>
        private void UpdateDanhSachSanPhamKho(List<SanPhamKho> list)
        {
            var maDangChon = SanPhamKhoDuocChon?.MaSanPham;

            DanhSachSanPhamKho.Clear();
            foreach (var item in list)
                DanhSachSanPhamKho.Add(item);

            if (maDangChon != null)
            {
                SanPhamKhoDuocChon = DanhSachSanPhamKho.FirstOrDefault(x => x.MaSanPham == maDangChon);
            }

            OnPropertyChanged(nameof(DanhSachSanPhamKho));
            OnPropertyChanged(nameof(DanhSachSanPhamKhoChuaThem));
        }

        /// <summary>
        /// Lấy danh sách sản phẩm hiển thị từ DB, áp dụng filter loại và từ khóa.
        /// </summary>
        private List<SanPhamHienThi> GetDanhSachSanPhamFromDB(LoaiSanPham loaiDuocChon, string tuKhoa)
        {
            lock (_dbLock)
            {
                var danhSach = DataProvider.Ins.Db.SanPhams
                    .Where(sp => sp.IsDeleted == false || sp.IsDeleted == null)
                    .Select(sp => new SanPhamHienThi
                    {
                        MaSanPham = sp.MaSanPham.ToString(),
                        Ten = sp.TenSanPham,
                        Loai = sp.MaLoaiSanPhamNavigation != null ? sp.MaLoaiSanPhamNavigation.TenLoaiSanPham : "",
                        SoLuong = DataProvider.Ins.Db.Khos
                            .Where(k => k.MaSanPham == sp.MaSanPham)
                            .Sum(k => k.TonKho ?? 0),
                        Gia = (sp.ChiTietNhapKhos
                            .Where(ct => ct.SoLuong > ct.SoLuongDaBan)
                            .OrderBy(ct => ct.NhapKho.NgayNhap)
                            .Select(ct => (decimal?)ct.GiaBan)
                            .FirstOrDefault()
                        ?? sp.GiaBan
                        ?? 0m),
                        MoTa = sp.MoTa ?? "",
                        Anh = sp.HinhAnh
                    })
                    .ToList();

                danhSach = danhSach
                    .Where(sp => !string.IsNullOrEmpty(sp.Anh) &&
                                 !string.IsNullOrEmpty(sp.MoTa) &&
                                 sp.SoLuong > 0)
                    .ToList();

                if (loaiDuocChon != null && loaiDuocChon.TenLoaiSanPham != "Tất cả")
                    danhSach = danhSach.Where(sp => sp.Loai == loaiDuocChon.TenLoaiSanPham).ToList();

                if (!string.IsNullOrWhiteSpace(tuKhoa))
                {
                    string tuKhoaChuan = ChuanHoaChuoi(tuKhoa);
                    danhSach = danhSach.Where(sp =>
                        ChuanHoaChuoi(sp.Ten).Contains(tuKhoaChuan) ||
                        ChuanHoaChuoi(sp.MaSanPham).Contains(tuKhoaChuan)
                    ).ToList();
                }

                return danhSach;
            }
        }

        /// <summary>
        /// Cập nhật danh sách sản phẩm hiển thị trên UI.
        /// </summary>
        private void UpdateDanhSachSanPham(List<SanPhamHienThi> list, bool resetPage)
        {
            DanhSachSanPham.Clear();
            foreach (var item in list)
                DanhSachSanPham.Add(item);

            SortProducts();

            OnPropertyChanged(nameof(TotalPages));
            OnPropertyChanged(nameof(CanNextPage));
            OnPropertyChanged(nameof(CanPreviousPage));
            OnPropertyChanged(nameof(DanhSachSanPhamKhoChuaThem)); // Thêm dòng này

            if (resetPage)
                CurrentPage = 1;
        }

        #endregion

        #region ================== Tiện ích UI, phân trang, sắp xếp, chọn ảnh ==================

        private void ApplyPaging()
        {
            OnPropertyChanged(nameof(DanhSachSanPhamHienThi));
            OnPropertyChanged(nameof(CanPreviousPage));
            OnPropertyChanged(nameof(CanNextPage));
            CommandManager.InvalidateRequerySuggested();
        }

        private void ChonAnh()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Image files (*.png;*.jpg)|*.png;*.jpg" };
            if (dlg.ShowDialog() == true)
            {
                AnhMoi = dlg.FileName;
            }
        }

        private void ChonAnhSua()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Image files (*.png;*.jpg)|*.png;*.jpg" };
            if (dlg.ShowDialog() == true)
            {
                AnhSua = dlg.FileName;
            }
        }

        private void ResetPopup()
        {
            SanPhamKhoDuocChon = null;
            MoTaMoi = null;
            AnhMoi = null;
            GiaBanMoi = 0;
        }

        private string ChuanHoaChuoi(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string normalized = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in normalized)
            {
                var uc = CharUnicodeInfo.GetUnicodeCategory(c);
                if (uc != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).ToLower();
        }

        private void SortProducts()
        {
            var sorted = DanhSachSanPham.ToList();

            switch (SortBy)
            {
                case "Gia":
                    sorted = IsAscending ?
                        sorted.OrderBy(sp => sp.Gia).ToList() :
                        sorted.OrderByDescending(sp => sp.Gia).ToList();
                    break;
                case "SoLuong":
                    sorted = IsAscending ?
                        sorted.OrderBy(sp => sp.SoLuong).ToList() :
                        sorted.OrderByDescending(sp => sp.SoLuong).ToList();
                    break;
                default: // Ten
                    sorted = IsAscending ?
                        sorted.OrderBy(sp => sp.Ten).ToList() :
                        sorted.OrderByDescending(sp => sp.Ten).ToList();
                    break;
            }

            DanhSachSanPham.Clear();
            foreach (var item in sorted)
            {
                DanhSachSanPham.Add(item);
            }

            OnPropertyChanged(nameof(TotalPages));
            OnPropertyChanged(nameof(CanNextPage));
            OnPropertyChanged(nameof(CanPreviousPage));
            ApplyPaging();
        }

        private void NextPage() => CurrentPage = Math.Min(CurrentPage + 1, TotalPages);
        private void PreviousPage() => CurrentPage = Math.Max(1, CurrentPage - 1);
        private void FirstPage() => CurrentPage = 1;
        private void LastPage() => CurrentPage = TotalPages;

        private void LamMoiDuLieu()
        {
            TuKhoa = string.Empty;
            LoaiDuocChon = DanhSachLoaiSanPham.FirstOrDefault(l => l.TenLoaiSanPham == "Tất cả");
            RefreshDanhSachSanPhamKho();
            LocSanPham();
            CurrentPage = 1;
        }

        private void XoaTimKiem()
        {
            TuKhoa = string.Empty;
        }

        #endregion

        public bool IsManager => 
    string.Equals(CustomModels.CurrentUser.UserRole, "Quản lý", StringComparison.OrdinalIgnoreCase);

    public bool CanEditProducts => IsManager;
    public bool CanDeleteProducts => IsManager;
    }
}
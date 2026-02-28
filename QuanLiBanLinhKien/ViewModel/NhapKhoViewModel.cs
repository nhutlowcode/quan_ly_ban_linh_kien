using QuanLiBanLinhKien.CustomModels;
using QuanLiBanLinhKien.Models;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Messaging;
using QuanLiBanLinhKien.ViewModel.Messages;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks; // Thêm dòng này
using System.Linq.Expressions; // Thêm dòng này
using LiveCharts;
using LiveCharts.Wpf;
using LiveCharts.Configurations;
// Thêm các using cho xuất báo cáo
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.Win32;
using System.IO;
using System.Diagnostics;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel quản lý toàn bộ nghiệp vụ nhập kho:
    /// - Quản lý nhà cung cấp (CRUD, validation)
    /// - Thêm/sửa/xóa phiếu nhập kho, sản phẩm nhập kho
    /// - Lọc, tìm kiếm, hiển thị lịch sử nhập kho
    /// - Binding dữ liệu cho các combobox, popup, dialog
    /// - Xuất báo cáo Excel và PDF
    /// </summary>
    public class NhapKhoViewModel : BaseViewModel
    {
        #region ================== Fields (Biến nội bộ) ==================

        // Danh sách nhà cung cấp (toàn bộ)
        private ObservableCollection<NhaCungCap> _danhSachNhaCungCap;
        // Nhà cung cấp được chọn để sửa/xóa
        private NhaCungCap _selectedNhaCungCap;
        // Nhà cung cấp được chọn để xem lịch sử nhập hàng
        private NhaCungCap _selectedNhaCungCapLichSu;

        // Thông tin nhập liệu nhà cung cấp
        private string _tenNhaCungCap;
        private string _nguoiLienHe;
        private string _soDienThoai;
        private string _email;
        private string _diaChi;
        private string _thongTinThem;

        // Danh sách loại sản phẩm, đơn vị tính cho combobox
        private ObservableCollection<LoaiSanPham> _loaiSanPhamList;
        private ObservableCollection<DonViTinh> _donViTinhList;

        // Trạng thái mở dialog thêm sản phẩm nhập kho
        private bool _isOpenAddSanPhamNhapDialog;
        // Nhà cung cấp được chọn khi nhập kho
        private NhaCungCap _selectedNhaCungCapNhap;
        // Ngày nhập kho
        private DateTime? _ngayNhap; // Bỏ = DateTime.Now;
        // Ghi chú phiếu nhập
        private string _ghiChu;

        // Danh sách sản phẩm nhập kho (hiển thị trên UI)
        private ObservableCollection<SanPhamNhapDisplay> _danhSachSanPhamNhapDisplay = new();
        // Sản phẩm nhập kho được chọn (để xóa)
        private SanPhamNhapDisplay _selectedSanPhamNhap;

        // Danh sách phiếu nhập kho (lịch sử)
        private ObservableCollection<PhieuNhapDisplay> _danhSachPhieuNhap = new();
        // Phiếu nhập kho được chọn (để xem/xóa)
        private PhieuNhapDisplay _selectedPhieuNhap;

        // Bộ lọc lịch sử nhập kho
        private DateTime? _tuNgay;
        private DateTime? _denNgay;
        private NhaCungCap _selectedNhaCungCapDS;

        // Danh sách nhà cung cấp hiển thị (bỏ "Tất cả")
        private ObservableCollection<NhaCungCap> _danhSachNhaCungCapHienThi;

        // Mã nhà cung cấp (dùng cho binding)
        private int _maNhaCungCap;

        // ================ Thống kê và báo cáo ================
        
        // Bộ lọc thời gian cho thống kê
        private DateTime? _tuNgayThongKe;
        private DateTime? _denNgayThongKe;
        
        // Trạng thái loading thống kê
        private bool _isLoadingThongKe;
        
        // Dữ liệu thống kê tổng quan
        private int _tongSoPhieuNhap;
        private decimal _tongGiaTriNhap;
        private int _tongSoLuongSanPham;
        private int _soNhaCungCap;
        
        // Dữ liệu thống kê chi tiết
        private ObservableCollection<ThongKeSanPhamItem> _thongKeSanPham = new();
        private ObservableCollection<ThongKeNhaCungCapItem> _thongKeNhaCungCap = new();
        private ObservableCollection<TopNhaCungCapItem> _topNhaCungCap = new();
        
        // Dữ liệu biểu đồ (placeholder cho tương lai)
        private ObservableCollection<ChartGiaTriNhapItem> _chartGiaTriNhap = new();

        // Thêm thêm flags để tránh vòng lặp
        private bool _isLoadingData = false;
        private bool _isLoadingFilterData = false;

        // Series collection cho biểu đồ LiveCharts
        private SeriesCollection _chartSeries;
        private AxesCollection _chartAxisX;
        private AxesCollection _chartAxisY;

        #endregion

        #region ================== Properties (Thuộc tính public cho binding) ==================

        // Danh sách nhà cung cấp (toàn bộ)
        public ObservableCollection<NhaCungCap> DanhSachNhaCungCap
        {
            get => _danhSachNhaCungCap;
            set { _danhSachNhaCungCap = value; OnPropertyChanged(); }
        }
        // Alias cho DanhSachNhaCungCap (dùng cho binding khác)
        public ObservableCollection<NhaCungCap> NhaCungCapList
        {
            get => DanhSachNhaCungCap;
            set { DanhSachNhaCungCap = value; OnPropertyChanged(); }
        }
        // Danh sách nhà cung cấp hiển thị (bỏ "Tất cả")
        public ObservableCollection<NhaCungCap> DanhSachNhaCungCapHienThi
        {
            get => _danhSachNhaCungCapHienThi;
            set { _danhSachNhaCungCapHienThi = value; OnPropertyChanged(); }
        }
        // Nhà cung cấp được chọn để sửa/xóa
        public NhaCungCap SelectedNhaCungCap
        {
            get => _selectedNhaCungCap;
            set
            {
                _selectedNhaCungCap = value;
                OnPropertyChanged();
                SyncNhaCungCapSelection();
            }
        }

        // Thông tin nhập liệu nhà cung cấp
        public string TenNhaCungCap { get => _tenNhaCungCap; set { _tenNhaCungCap = value; OnPropertyChanged(); } }
        public string NguoiLienHe { get => _nguoiLienHe; set { _nguoiLienHe = value; OnPropertyChanged(); } }
        public string SoDienThoai { get => _soDienThoai; set { _soDienThoai = value; OnPropertyChanged(); } }
        public string Email { get => _email; set { _email = value; OnPropertyChanged(); } }
        public string DiaChi { get => _diaChi; set { _diaChi = value; OnPropertyChanged(); } }
        public string ThongTinThem { get => _thongTinThem; set { _thongTinThem = value; OnPropertyChanged(); } }

        // Danh sách loại sản phẩm, đơn vị tính cho combobox
        public ObservableCollection<LoaiSanPham> LoaiSanPhamList
        {
            get => _loaiSanPhamList;
            set { _loaiSanPhamList = value; OnPropertyChanged(); }
        }
        public ObservableCollection<DonViTinh> DonViTinhList
        {
            get => _donViTinhList;
            set { _donViTinhList = value; OnPropertyChanged(); }
        }

        // Model sản phẩm nhập mới (dùng cho dialog thêm sản phẩm nhập kho)
        public SanPhamNhapMoi NewSanPham { get; set; } = new();

        // Danh sách sản phẩm nhập kho (dùng cho binding dialog)
        public ObservableCollection<SanPhamNhapMoi> DanhSachSanPhamNhap { get; set; } = new();

        // Mã nhà cung cấp (dùng cho binding)
        public int MaNhaCungCap { get => _maNhaCungCap; set { _maNhaCungCap = value; OnPropertyChanged(); } }

        // Trạng thái mở dialog thêm sản phẩm nhập kho
        public bool IsOpenAddSanPhamNhapDialog
        {
            get => _isOpenAddSanPhamNhapDialog;
            set { _isOpenAddSanPhamNhapDialog = value; OnPropertyChanged(); }
        }

        // Nhà cung cấp được chọn khi nhập kho
        public NhaCungCap SelectedNhaCungCapNhap
        {
            get => _selectedNhaCungCapNhap;
            set { _selectedNhaCungCapNhap = value; OnPropertyChanged(); }
        }
        // Ngày nhập kho
        public DateTime? NgayNhap
        {
            get => _ngayNhap;
            set { _ngayNhap = value; OnPropertyChanged(); }
        }
        // Ghi chú phiếu nhập
        public string GhiChu
        {
            get => _ghiChu;
            set { _ghiChu = value; OnPropertyChanged(); }
        }
        // Danh sách sản phẩm nhập kho (hiển thị trên UI)
        public ObservableCollection<SanPhamNhapDisplay> DanhSachSanPhamNhapDisplay
        {
            get => _danhSachSanPhamNhapDisplay;
            set { _danhSachSanPhamNhapDisplay = value; OnPropertyChanged(); }
        }
        // Sản phẩm nhập kho được chọn (để xóa)
        public SanPhamNhapDisplay SelectedSanPhamNhap
        {
            get => _selectedSanPhamNhap;
            set { _selectedSanPhamNhap = value; OnPropertyChanged(); }
        }
        // Tổng tiền phiếu nhập (tính động)
        public decimal TongTienPhieuNhap => DanhSachSanPhamNhapDisplay != null
            ? DanhSachSanPhamNhapDisplay.Sum(x => x.SoLuong * x.DonGia)
            : 0;

        // Lịch sử nhập hàng theo nhà cung cấp
        public NhaCungCap SelectedNhaCungCapLichSu
        {
            get => _selectedNhaCungCapLichSu;
            set
            {
                if (value == null || !DanhSachNhaCungCap.Contains(value))
                    _selectedNhaCungCapLichSu = DanhSachNhaCungCap.FirstOrDefault(x => x.MaNhaCungCap == 0);
                else
                    _selectedNhaCungCapLichSu = value;
                OnPropertyChanged();
                LoadLichSuNhapHangTheoNCC();
            }
        }
        public ObservableCollection<LichSuNhapHangItem> LichSuNhapHangTheoNCC { get; set; } = new();

        // Danh sách phiếu nhập kho (lịch sử)
        public ObservableCollection<PhieuNhapDisplay> DanhSachPhieuNhap
        {
            get => _danhSachPhieuNhap;
            set { _danhSachPhieuNhap = value; OnPropertyChanged(); }
        }
        // Phiếu nhập kho được chọn (để xem/xóa)
        public PhieuNhapDisplay SelectedPhieuNhap
        {
            get => _selectedPhieuNhap;
            set { _selectedPhieuNhap = value; OnPropertyChanged(); }
        }
        // Bộ lọc ngày bắt đầu
        public DateTime? TuNgay
        {
            get => _tuNgay;
            set 
            { 
                if (_tuNgay != value && !_isLoadingFilterData)
                {
                    _tuNgay = value; 
                    OnPropertyChanged();
                    LoadDanhSachPhieuNhap(); // Thêm dòng này
                }
            }
        }
        // Bộ lọc ngày kết thúc  
        public DateTime? DenNgay
        {
            get => _denNgay;
            set 
            { 
                if (_denNgay != value && !_isLoadingFilterData)
                {
                    _denNgay = value; 
                    OnPropertyChanged();
                    LoadDanhSachPhieuNhap(); // Thêm dòng này
                }
            }
        }
        // Bộ lọc nhà cung cấp
        public NhaCungCap SelectedNhaCungCapDS
        {
            get => _selectedNhaCungCapDS;
            set 
            { 
                if (_selectedNhaCungCapDS != value && !_isLoadingFilterData)
                {
                    _selectedNhaCungCapDS = value; 
                    OnPropertyChanged();
                    LoadDanhSachPhieuNhap(); // Thêm dòng này
                }
            }
        }

        // ================ Properties thống kê và báo cáo ================
        
        /// <summary>
        /// Bộ lọc ngày bắt đầu cho thống kê
        /// </summary>
        public DateTime? TuNgayThongKe
        {
            get => _tuNgayThongKe;
            set 
            { 
                if (_tuNgayThongKe != value && !_isLoadingData)
                {
                    _tuNgayThongKe = value; 
                    OnPropertyChanged();
                }
            }
        }
        
        /// <summary>
        /// Bộ lọc ngày kết thúc cho thống kê
        /// </summary>
        public DateTime? DenNgayThongKe
        {
            get => _denNgayThongKe;
            set 
            { 
                if (_denNgayThongKe != value && !_isLoadingData)
                {
                    _denNgayThongKe = value; 
                    OnPropertyChanged();
                }
            }
        }
        
        /// <summary>
        /// Trạng thái đang tải dữ liệu thống kê
        /// </summary>
        public bool IsLoadingThongKe
        {
            get => _isLoadingThongKe;
            set { _isLoadingThongKe = value; OnPropertyChanged(); }
        }
        
        /// <summary>
        /// Tổng số phiếu nhập trong khoảng thời gian được chọn
        /// </summary>
        public int TongSoPhieuNhap
        {
            get => _tongSoPhieuNhap;
            set { _tongSoPhieuNhap = value; OnPropertyChanged(); }
        }
        
        /// <summary>
        /// Tổng giá trị nhập hàng trong khoảng thời gian được chọn
        /// </summary>
        public decimal TongGiaTriNhap
        {
            get => _tongGiaTriNhap;
            set { _tongGiaTriNhap = value; OnPropertyChanged(); }
        }
        
        /// <summary>
        /// Tổng số lượng sản phẩm đã nhập trong khoảng thời gian được chọn
        /// </summary>
        public int TongSoLuongSanPham
        {
            get => _tongSoLuongSanPham;
            set { _tongSoLuongSanPham = value; OnPropertyChanged(); }
        }
        
        /// <summary>
        /// Số lượng nhà cung cấp tham gia nhập hàng trong khoảng thời gian được chọn
        /// </summary>
        public int SoNhaCungCap
        {
            get => _soNhaCungCap;
            set { _soNhaCungCap = value; OnPropertyChanged(); }
        }
        
        /// <summary>
        /// Danh sách thống kê theo sản phẩm
        /// </summary>
        public ObservableCollection<ThongKeSanPhamItem> ThongKeSanPham
        {
            get => _thongKeSanPham;
            set { _thongKeSanPham = value; OnPropertyChanged(); }
        }
        
        /// <summary>
        /// Danh sách thống kê theo nhà cung cấp
        /// </summary>
        public ObservableCollection<ThongKeNhaCungCapItem> ThongKeNhaCungCap
        {
            get => _thongKeNhaCungCap;
            set { _thongKeNhaCungCap = value; OnPropertyChanged(); }
        }
        
        /// <summary>
        /// Danh sách top nhà cung cấp (top 5)
        /// </summary>
        public ObservableCollection<TopNhaCungCapItem> TopNhaCungCap
        {
            get => _topNhaCungCap;
            set { _topNhaCungCap = value; OnPropertyChanged(); }
        }
        
        /// <summary>
        /// Dữ liệu biểu đồ giá trị nhập theo thời gian (placeholder cho LiveCharts)
        /// </summary>
        public ObservableCollection<ChartGiaTriNhapItem> ChartGiaTriNhap
        {
            get => _chartGiaTriNhap;
            set { _chartGiaTriNhap = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Series collection cho biểu đồ LiveCharts
        /// </summary>
        public SeriesCollection ChartSeries
        {
            get => _chartSeries;
            set { _chartSeries = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Trục X cho biểu đồ
        /// </summary>
        public AxesCollection ChartAxisX
        {
            get => _chartAxisX;
            set { _chartAxisX = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Trục Y cho biểu đồ
        /// </summary>
        public AxesCollection ChartAxisY
        {
            get => _chartAxisY;
            set { _chartAxisY = value; OnPropertyChanged(); }
        }

        // ================== Commands ==================

        public ICommand AddNhaCungCapCommand { get; private set; }
        public ICommand EditNhaCungCapCommand { get; private set; }
        public ICommand DeleteNhaCungCapCommand { get; private set; }
        public ICommand RestarNhaCungCapCommand { get; private set; }
        public ICommand SaveAddSanPhamNhapCommand { get; private set; }
        public ICommand CancelAddSanPhamNhapCommand { get; private set; }
        public ICommand AddSanPhamCommand { get; private set; }
        public ICommand AddSanPhamNhapCommand { get; private set; }
        public ICommand LuuPhieuNhapCommand { get; private set; }
        public ICommand HuyPhieuNhapCommand { get; private set; }
        public ICommand DeleteSanPhamNhapCommand { get; private set; }
        public ICommand OpenThongTinNhapKhoCommand { get; private set; }
        public ICommand RefreshDanhSachPhieuNhapCommand { get; private set; }
        public ICommand ResetFilterCommand { get; private set; }
        public ICommand DeletePhieuNhapCommand { get; private set; }
        // Commands cho thống kê và báo cáo
        public ICommand LoadThongKeCommand { get; private set; }
        // Thêm commands cho các button nhanh
        public ICommand SetCurrentMonthCommand { get; private set; }
        public ICommand SetLastMonthCommand { get; private set; }
        public ICommand SetLast30DaysCommand { get; private set; }
        public ICommand SetCurrentYearCommand { get; private set; }
        public ICommand SetLast7DaysCommand { get; private set; } // Thêm command mới
        
        // ================== Commands xuất báo cáo ==================
        public ICommand ExportExcelReportCommand { get; private set; }
        public ICommand ExportPdfReportCommand { get; private set; }

        #endregion

        #region ================== Constructor ==================

        /// <summary>
        /// Khởi tạo ViewModel, load dữ liệu, khởi tạo command, đăng ký nhận message.
        /// </summary>
        public NhapKhoViewModel()
        {
            LoadNhaCungCapList();
            UpdateNhaCungCapCollections();

            // Load danh sách loại sản phẩm, đơn vị tính cho combobox
            LoaiSanPhamList = new ObservableCollection<LoaiSanPham>(
                DataProvider.Ins.Db.LoaiSanPhams.Where(x => x.IsDeleted == false || x.IsDeleted == null)
            );
            DonViTinhList = new ObservableCollection<DonViTinh>(
                DataProvider.Ins.Db.DonViTinhs.Where(x => x.IsDeleted == false || x.IsDeleted == null)
            );
            SelectedNhaCungCapDS = DanhSachNhaCungCap.First();
            SelectedNhaCungCapLichSu = DanhSachNhaCungCap.FirstOrDefault(ncc => ncc.MaNhaCungCap == 0);

            // Khởi tạo command cho các chức năng nhập kho
            AddNhaCungCapCommand = new RelayCommand<object>(AddNhaCungCap, CanAddNhaCungCap);
            EditNhaCungCapCommand = new RelayCommand<object>(EditNhaCungCap, CanEditNhaCungCap);
            DeleteNhaCungCapCommand = new RelayCommand<object>(DeleteNhaCungCap, p => SelectedNhaCungCap != null);
            RestarNhaCungCapCommand = new RelayCommand<object>(p => RestarNhaCungCap());
            AddSanPhamCommand = new RelayCommand<object>(AddSanPham, CanAddSanPham);
            AddSanPhamNhapCommand = new RelayCommand<object>(p => OpenAddSanPhamNhapDialog());
            CancelAddSanPhamNhapCommand = new RelayCommand<object>(p => CancelAddSanPhamNhap());
            SaveAddSanPhamNhapCommand = new RelayCommand<object>(p => SaveAddSanPhamNhap(), p => CanAddSanPham(null));
            LuuPhieuNhapCommand = new RelayCommand<object>(p => LuuPhieuNhap(), p => CanLuuPhieuNhap());
            HuyPhieuNhapCommand = new RelayCommand<object>(p => HuyPhieuNhap());
            DeleteSanPhamNhapCommand = new RelayCommand<object>(p => XoaSanPhamNhap(), p => SelectedSanPhamNhap != null);
            OpenThongTinNhapKhoCommand = new RelayCommand<PhieuNhapDisplay>(OpenThongTinNhapKho);
            RefreshDanhSachPhieuNhapCommand = new RelayCommand<object>(p => 
            {
                LoadDanhSachPhieuNhap();
            });
            DeletePhieuNhapCommand = new RelayCommand<PhieuNhapDisplay>(DeletePhieuNhap, p => p != null);
            ResetFilterCommand = new RelayCommand<object>(p => ResetFilter());
            // Khởi tạo commands cho thống kê
            LoadThongKeCommand = new RelayCommand<object>(p => LoadThongKe());
            SetCurrentMonthCommand = new RelayCommand<object>(p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("CurrentMonth"); 
                    LoadThongKe();
                }
            });

            SetLastMonthCommand = new RelayCommand<object>(p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("LastMonth"); 
                    LoadThongKe();
                }
            });

            SetLast30DaysCommand = new RelayCommand<object>(p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("Last30Days"); 
                    LoadThongKe();
                }
            });

            SetCurrentYearCommand = new RelayCommand<object>(p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("CurrentYear"); 
                    LoadThongKe();
                }
            });

            // Thêm command cho Last7Days
            SetLast7DaysCommand = new RelayCommand<object>(p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("Last7Days"); 
                    LoadThongKe();
                }
            });

            // ================== Khởi tạo commands xuất báo cáo ==================
            ExportExcelReportCommand = new RelayCommand<object>(p => ExportExcelReport());
            ExportPdfReportCommand = new RelayCommand<object>(p => ExportPdfReport());

            // Lắng nghe thay đổi danh mục để cập nhật combobox
            WeakReferenceMessenger.Default.Register<DanhMucChangedMessage>(this, (r, m) =>
            {
                if (m.Value == "LoaiSanPham")
                {
                    LoaiSanPhamList = new ObservableCollection<LoaiSanPham>(
                        DataProvider.Ins.Db.LoaiSanPhams.Where(x => x.IsDeleted == false || x.IsDeleted == null)
                    );
                }
                else if (m.Value == "DonViTinh")
                {
                    DonViTinhList = new ObservableCollection<DonViTinh>(
                        DataProvider.Ins.Db.DonViTinhs.Where(x => x.IsDeleted == false || x.IsDeleted == null)
                    );
                }
            });

            LoadDanhSachPhieuNhap();

            // Khởi tạo dữ liệu thống kê mặc định (tháng hiện tại)
            InitializeDefaultStatisticsData();
            
            // Khởi tạo LiveCharts
            InitializeLiveCharts();
        }

        /// <summary>
        /// Khởi tạo LiveCharts với cấu hình mặc định
        /// </summary>
        private void InitializeLiveCharts()
        {
            ChartSeries = new SeriesCollection();
            ChartAxisX = new AxesCollection();
            ChartAxisY = new AxesCollection();
        }

        #endregion

        #region ================== Public Methods ==================

        /// <summary>
        /// Tải lịch sử nhập hàng theo nhà cung cấp (dùng cho tab lịch sử).
        /// </summary>
        public void LoadLichSuNhapHangTheoNCC()
        {
            LichSuNhapHangTheoNCC.Clear();

            var db = DataProvider.Ins.Db;
            var query = db.NhapKhos
                .Include(nk => nk.ChiTietNhapKhos)
                    .ThenInclude(ct => ct.SanPham)
                .Where(nk => nk.IsDeleted == false || nk.IsDeleted == null);

            if (SelectedNhaCungCapLichSu != null && SelectedNhaCungCapLichSu.MaNhaCungCap != 0)
                query = query.Where(nk => nk.MaNhaCungCap == SelectedNhaCungCapLichSu.MaNhaCungCap);

            var list = query
                .SelectMany(nk => nk.ChiTietNhapKhos.Select(ct => new
                {
                    MaNhaCungCap = nk.MaNhaCungCap,
                    NgayNhap = nk.NgayNhap,
                    TenSanPham = ct.SanPham != null ? ct.SanPham.TenSanPham : "",
                    SoLuong = ct.SoLuong,
                    DonGia = ct.DonGia,
                    GiaBan = ct.GiaBan,
                    GhiChu = nk.GhiChu
                }))
                .AsEnumerable()
                .Select(x => new LichSuNhapHangItem
                {
                    MaNhaCungCap = x.MaNhaCungCap,
                    NgayNhap = x.NgayNhap.HasValue ? x.NgayNhap.Value.ToDateTime(TimeOnly.MinValue) : null,
                    TenSanPham = x.TenSanPham,
                    SoLuong = x.SoLuong,
                    DonGia = x.DonGia,
                    GiaBan = x.GiaBan,
                    GhiChu = x.GhiChu
                })
                .OrderByDescending(x => x.NgayNhap)
                .ThenBy(x => x.TenSanPham) // Sắp xếp phụ theo tên sản phẩm
                .ToList();

            foreach (var item in list)
                LichSuNhapHangTheoNCC.Add(item);

            OnPropertyChanged(nameof(LichSuNhapHangTheoNCC));
        }

        /// <summary>
        /// Tải danh sách phiếu nhập kho (lịch sử), áp dụng bộ lọc ngày và nhà cung cấp.
        /// </summary>
        public void LoadDanhSachPhieuNhap()
        {
            if (_isLoadingFilterData) return;

            try
            {
                _isLoadingFilterData = true;
                
                var db = DataProvider.Ins.Db;
                var query = db.NhapKhos
                    .Where(nk => nk.IsDeleted == false || nk.IsDeleted == null);

                // Áp dụng filter ngày với validation
                if (TuNgay.HasValue)
                {
                    DateOnly tuNgayDateOnly = DateOnly.FromDateTime(TuNgay.Value);
                    query = query.Where(nk => nk.NgayNhap >= tuNgayDateOnly);
                }
                
                if (DenNgay.HasValue)
                {
                    DateOnly denNgayDateOnly = DateOnly.FromDateTime(DenNgay.Value);
                    query = query.Where(nk => nk.NgayNhap <= denNgayDateOnly);
                }
                
                // Validate ngày: Từ ngày <= Đến ngày
                if (TuNgay.HasValue && DenNgay.HasValue && TuNgay.Value > DenNgay.Value)
                {
                    MessageBox.Show("Từ ngày không thể lớn hơn đến ngày!", "Lỗi bộ lọc", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Áp dụng filter nhà cung cấp
                if (SelectedNhaCungCapDS != null && SelectedNhaCungCapDS.MaNhaCungCap != 0)
                {
                    query = query.Where(nk => nk.MaNhaCungCap == SelectedNhaCungCapDS.MaNhaCungCap);
                }

                var nhapKhoList = query
                    .Include(nk => nk.ChiTietNhapKhos)
                    .ToList();

                var nhaCungCapDict = db.NhaCungCaps
                    .Where(ncc => ncc.IsDeleted == false || ncc.IsDeleted == null)
                    .ToDictionary(ncc => ncc.MaNhaCungCap, ncc => ncc.TenNhaCungCap ?? string.Empty);

                var list = nhapKhoList
                    .Select(nk => new PhieuNhapDisplay
                    {
                        MaPhieuNhap = nk.MaNhapKho,
                        MaNhaCungCap = nk.MaNhaCungCap ?? 0,
                        TenNhaCungCap = nhaCungCapDict.TryGetValue(nk.MaNhaCungCap ?? 0, out var ten) ? ten : string.Empty,
                        NgayNhap = nk.NgayNhap.HasValue ? nk.NgayNhap.Value.ToDateTime(TimeOnly.MinValue) : DateTime.MinValue,
                        TongTien = nk.ChiTietNhapKhos.Sum(ct => ct.SoLuong * ct.DonGia),
                        TongSoLuong = nk.ChiTietNhapKhos.Sum(ct => ct.SoLuong),
                        GhiChu = nk.GhiChu ?? ""
                    })
                    .OrderByDescending(x => x.NgayNhap)
                    .ThenByDescending(x => x.MaPhieuNhap) // Sắp xếp phụ theo mã phiếu
                    .ToList();

                DanhSachPhieuNhap = new ObservableCollection<PhieuNhapDisplay>(list);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải danh sách phiếu nhập: {ex.Message}", "Lỗi", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isLoadingFilterData = false;
            }
        }

        /// <summary>
        /// Đặt lại bộ lọc danh sách phiếu nhập kho.
        /// </summary>
        public void ResetDanhSachPhieuNhapFilter()
        {
            TuNgay = null;
            DenNgay = null;
            SelectedNhaCungCapDS = null;
        }

        /// <summary>
        /// Reset bộ lọc và tải lại toàn bộ danh sách
        /// </summary>
        /// <summary>
        /// Reset bộ lọc và tải lại toàn bộ danh sách
        /// </summary>
        public void ResetFilter()
        {
            _isLoadingFilterData = true;
            try
            {
                _tuNgay = null;
                _denNgay = null;
                _selectedNhaCungCapDS = DanhSachNhaCungCap?.FirstOrDefault(x => x.MaNhaCungCap == 0);

                OnPropertyChanged(nameof(TuNgay));
                OnPropertyChanged(nameof(DenNgay));
                OnPropertyChanged(nameof(SelectedNhaCungCapDS));
            }
            finally
            {
                _isLoadingFilterData = false;
            }

            LoadDanhSachPhieuNhap();

            // Thêm thông báo để user biết đã reset thành công
            MessageBox.Show("Đã reset bộ lọc thành công!", "Thông báo",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #region ================== Optimized Statistics Methods ==================

        /// <summary>
        /// Khởi tạo dữ liệu thống kê mặc định với performance tối ưu
        /// </summary>
        private async void InitializeDefaultStatisticsData()
        {
            _isLoadingData = true;
            try
            {
                SetDefaultTimeRange("CurrentMonth");
                await LoadThongKeAsync();
            }
            finally
            {
                _isLoadingData = false;
            }
        }
        
        /// <summary>
        /// Load thống kê bất đồng bộ để tránh block UI
        /// </summary>
        public async Task LoadThongKeAsync()
        {
            if (_isLoadingData || IsLoadingThongKe)
                return;

            if (!TuNgayThongKe.HasValue && !DenNgayThongKe.HasValue)
            {
                ResetStatisticsData();
                return;
            }

            IsLoadingThongKe = true;
            
            try
            {
                // Chạy tất cả các tác vụ song song để tăng performance
                var tasks = new []
                {
                    Task.Run(() => LoadThongKeTongQuan()),
                    Task.Run(() => LoadThongKeSanPham()),
                    Task.Run(() => LoadThongKeNhaCungCap()),
                    Task.Run(() => LoadTopNhaCungCap()),
                    Task.Run(() => LoadChartGiaTriNhap())
                };

                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu thống kê: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoadingThongKe = false;
            }
        }

        /// <summary>
        /// Reset toàn bộ dữ liệu thống kê về 0
        /// </summary>
        private void ResetStatisticsData()
        {
            TongSoPhieuNhap = 0;
            TongGiaTriNhap = 0;
            TongSoLuongSanPham = 0;
            SoNhaCungCap = 0;
            ThongKeSanPham.Clear();
            ThongKeNhaCungCap.Clear();
            TopNhaCungCap.Clear();
            ChartGiaTriNhap.Clear();
        }

        /// <summary>
        /// Tối ưu hóa query thống kê tổng quan với single query
        /// </summary>
        private void LoadThongKeTongQuan()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var query = db.NhapKhos
                    .Where(nk => nk.IsDeleted == false || nk.IsDeleted == null);
                    
                query = ApplyDateFilter(query);
                
                // Single query để lấy tất cả dữ liệu cần thiết
                var statisticsData = query
                    .Include(nk => nk.ChiTietNhapKhos)
                    .Select(nk => new
                    {
                        MaNhaCungCap = nk.MaNhaCungCap,
                        ChiTiet = nk.ChiTietNhapKhos.Select(ct => new
                        {
                            SoLuong = ct.SoLuong,
                            DonGia = ct.DonGia
                        }).ToList()
                    })
                    .ToList();

                // Tính toán trong memory
                TongSoPhieuNhap = statisticsData.Count;
                TongGiaTriNhap = statisticsData
                    .SelectMany(x => x.ChiTiet)
                    .Sum(ct => ct.SoLuong * ct.DonGia);
                TongSoLuongSanPham = statisticsData
                    .SelectMany(x => x.ChiTiet)
                    .Sum(ct => ct.SoLuong);
                SoNhaCungCap = statisticsData
                    .Where(x => x.MaNhaCungCap.HasValue)
                    .Select(x => x.MaNhaCungCap.Value)
                    .Distinct()
                    .Count();
            }
        }
        
        /// <summary>
        /// Tối ưu hóa thống kê sản phẩm với compiled query
        /// </summary>
        private void LoadThongKeSanPham()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var query = db.NhapKhos
                    .Where(nk => nk.IsDeleted == false || nk.IsDeleted == null);
                    
                query = ApplyDateFilter(query);
                
                var thongKe = query
                    .SelectMany(nk => nk.ChiTietNhapKhos)
                    .Where(ct => ct.SanPham != null && 
                                (ct.SanPham.IsDeleted == false || ct.SanPham.IsDeleted == null))
                    .GroupBy(ct => new { ct.SanPham.MaSanPham, ct.SanPham.TenSanPham })
                    .Select(g => new ThongKeSanPhamItem
                    {
                        TenSanPham = g.Key.TenSanPham ?? "",
                        SoLuongNhap = g.Sum(ct => ct.SoLuong),
                        GiaTri = g.Sum(ct => ct.SoLuong * ct.DonGia)
                    })
                    .OrderByDescending(x => x.GiaTri)
                    .Take(20)
                    .ToList();

        // Gán STT trong memory
        for (int i = 0; i < thongKe.Count; i++)
        {
            thongKe[i].STT = i + 1;
        }

        Application.Current.Dispatcher.Invoke(() =>
        {
            ThongKeSanPham = new ObservableCollection<ThongKeSanPhamItem>(thongKe);
        });
    }
}

/// <summary>
/// Tối ưu hóa thống kê nhà cung cấp
/// </summary>
private void LoadThongKeNhaCungCap()
{
    using (var db = new QuanLiLinhKienContext())
    {
        var query = db.NhapKhos
            .Where(nk => nk.IsDeleted == false || nk.IsDeleted == null && nk.MaNhaCungCap.HasValue);
            
        query = ApplyDateFilter(query);
        
        var thongKe = query
            .Where(nk => nk.MaNhaCungCapNavigation.IsDeleted == false || 
                        nk.MaNhaCungCapNavigation.IsDeleted == null)
            .GroupBy(nk => new { nk.MaNhaCungCap, nk.MaNhaCungCapNavigation.TenNhaCungCap })
            .Select(g => new ThongKeNhaCungCapItem
            {
                TenNhaCungCap = g.Key.TenNhaCungCap ?? "",
                SoPhieuNhap = g.Count(),
                TongGiaTri = g.SelectMany(nk => nk.ChiTietNhapKhos)
                             .Sum(ct => ct.SoLuong * ct.DonGia)
            })
            .OrderByDescending(x => x.TongGiaTri)
            .ToList();

        // Gán STT
        for (int i = 0; i < thongKe.Count; i++)
        {
            thongKe[i].STT = i + 1;
        }

        Application.Current.Dispatcher.Invoke(() =>
        {
            ThongKeNhaCungCap = new ObservableCollection<ThongKeNhaCungCapItem>(thongKe);
        });
    }
}

/// <summary>
/// Tối ưu hóa Top nhà cung cấp
/// </summary>
private void LoadTopNhaCungCap()
{
    using (var db = new QuanLiLinhKienContext())
    {
        var query = db.NhapKhos
            .Where(nk => nk.IsDeleted == false || nk.IsDeleted == null && nk.MaNhaCungCap.HasValue);
            
        query = ApplyDateFilter(query);
        
        var topNCC = query
            .Where(nk => nk.MaNhaCungCapNavigation.IsDeleted == false || 
                        nk.MaNhaCungCapNavigation.IsDeleted == null)
            .GroupBy(nk => new { nk.MaNhaCungCap, nk.MaNhaCungCapNavigation.TenNhaCungCap })
            .Select(g => new TopNhaCungCapItem
            {
                TenNhaCungCap = g.Key.TenNhaCungCap ?? "",
                SoPhieuNhap = g.Count(),
                TongGiaTri = g.SelectMany(nk => nk.ChiTietNhapKhos)
                             .Sum(ct => ct.SoLuong * ct.DonGia)
            })
            .OrderByDescending(x => x.TongGiaTri)
            .Take(5)
            .ToList();

        // Gán STT
        for (int i = 0; i < topNCC.Count; i++)
        {
            topNCC[i].STT = i + 1;
        }

        Application.Current.Dispatcher.Invoke(() =>
        {
            TopNhaCungCap = new ObservableCollection<TopNhaCungCapItem>(topNCC);
        });
    }
}

/// <summary>
/// Tối ưu hóa chart data với grouping thông minh
/// </summary>
private void LoadChartGiaTriNhap()
{
    using (var db = new QuanLiLinhKienContext())
    {
        var query = db.NhapKhos
            .Where(nk => nk.IsDeleted == false || nk.IsDeleted == null && nk.NgayNhap.HasValue);
            
        query = ApplyDateFilter(query);
        
        // Lấy dữ liệu từ database trước, sau đó xử lý trong memory
        var rawData = query
            .Select(nk => new
            {
                NgayNhap = nk.NgayNhap.Value,
                ChiTietNhapKhos = nk.ChiTietNhapKhos.Select(ct => new
                {
                    SoLuong = ct.SoLuong,
                    DonGia = ct.DonGia
                }).ToList()
            })
            .ToList();

        // Xử lý trong memory để tránh lỗi LINQ to Entities
        var chartData = rawData
            .GroupBy(x => x.NgayNhap)
            .Select(g => new ChartGiaTriNhapItem
            {
                NgayNhap = g.Key.ToDateTime(TimeOnly.MinValue),
                GiaTri = g.SelectMany(x => x.ChiTietNhapKhos)
                          .Sum(ct => ct.SoLuong * ct.DonGia)
            })
            .OrderBy(x => x.NgayNhap)
            .ToList();

        Application.Current.Dispatcher.Invoke(() =>
        {
            ChartGiaTriNhap = new ObservableCollection<ChartGiaTriNhapItem>(chartData);
            UpdateLiveChart();
        });
    }
}

/// <summary>
/// Cập nhật LiveCharts với dữ liệu mới
/// </summary>
private void UpdateLiveChart()
{
    if (ChartGiaTriNhap == null || !ChartGiaTriNhap.Any())
    {
        ChartSeries = new SeriesCollection();
        return;
    }

    // Tạo series cho biểu đồ đường
    var lineSeries = new LineSeries
    {
        Title = "Giá trị nhập",
        Values = new ChartValues<decimal>(ChartGiaTriNhap.Select(x => x.GiaTri)),
        Stroke = System.Windows.Media.Brushes.DodgerBlue,
        Fill = System.Windows.Media.Brushes.Transparent,
        StrokeThickness = 3,
        PointGeometrySize = 8,
        PointGeometry = DefaultGeometries.Circle
    };

    ChartSeries = new SeriesCollection { lineSeries };

    // Cấu hình trục X (ngày)
    ChartAxisX = new AxesCollection
    {
        new Axis
        {
            Title = "Ngày nhập",
            Labels = ChartGiaTriNhap.Select(x => x.NgayNhap.ToString("dd/MM")).ToArray(),
            LabelsRotation = 45,
            Separator = new Separator
            {
                Step = 1,
                IsEnabled = false
            }
        }
    };

    // Cấu hình trục Y (giá trị)
    ChartAxisY = new AxesCollection
    {
        new Axis
        {
            Title = "Giá trị (VNĐ)",
            LabelFormatter = value => value.ToString("N0"),
            MinValue = 0
        }
    };
}

        /// <summary>
        /// Tạo expression filter cho ngày một cách tối ưu
        /// </summary>
        private Expression<Func<NhapKho, bool>> BuildDateFilter()
        {
            if (!TuNgayThongKe.HasValue && !DenNgayThongKe.HasValue)
                return nk => true;

            if (TuNgayThongKe.HasValue && DenNgayThongKe.HasValue)
            {
                var tuNgay = DateOnly.FromDateTime(TuNgayThongKe.Value);
                var denNgay = DateOnly.FromDateTime(DenNgayThongKe.Value);
                return nk => nk.NgayNhap >= tuNgay && nk.NgayNhap <= denNgay;
            }
            
            if (TuNgayThongKe.HasValue)
            {
                var tuNgay = DateOnly.FromDateTime(TuNgayThongKe.Value);
                return nk => nk.NgayNhap >= tuNgay;
            }
            
            if (DenNgayThongKe.HasValue)
            {
                var denNgay = DateOnly.FromDateTime(DenNgayThongKe.Value);
                return nk => nk.NgayNhap <= denNgay;
            }

            return nk => true;
        }

/***
/// Tạo predicate filter cho ngày một cách đơn giản
**/
private IQueryable<NhapKho> ApplyDateFilter(IQueryable<NhapKho> query)
{
    if (TuNgayThongKe.HasValue)
    {
        var tuNgay = DateOnly.FromDateTime(TuNgayThongKe.Value);
        query = query.Where(nk => nk.NgayNhap >= tuNgay);
    }
    
    if (DenNgayThongKe.HasValue)
    {
        var denNgay = DateOnly.FromDateTime(DenNgayThongKe.Value);
        query = query.Where(nk => nk.NgayNhap <= denNgay);
    }

    return query;
}

        /// <summary>
        /// Commands được tối ưu với async
        /// </summary>
        private void InitializeOptimizedCommands()
        {
            LoadThongKeCommand = new RelayCommand<object>(async p => await LoadThongKeAsync());
            
            SetCurrentMonthCommand = new RelayCommand<object>(async p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("CurrentMonth"); 
                    await LoadThongKeAsync();
                }
            });

            SetLastMonthCommand = new RelayCommand<object>(async p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("LastMonth"); 
                    await LoadThongKeAsync();
                }
            });

            SetLast30DaysCommand = new RelayCommand<object>(async p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("Last30Days"); 
                    await LoadThongKeAsync();
                }
            });

            SetCurrentYearCommand = new RelayCommand<object>(async p => 
            {
                if (!_isLoadingData)
                {
                    SetDefaultTimeRange("CurrentYear"); 
                    await LoadThongKeAsync();
                }
            });
        }

        #endregion

        #region ================== Private Methods ==================

        /// <summary>
        /// Tải danh sách nhà cung cấp từ DB, thêm "Tất cả" vào đầu danh sách.
        /// </summary>
        private void LoadNhaCungCapList()
        {
            var nccList = DataProvider.Ins.Db.NhaCungCaps
                .Where(x => x.IsDeleted == false || x.IsDeleted == null)
                .ToList();

            if (!nccList.Any(x => x.MaNhaCungCap == 0))
                nccList.Insert(0, new NhaCungCap { MaNhaCungCap = 0, TenNhaCungCap = "Tất cả" });

            DanhSachNhaCungCap = new ObservableCollection<NhaCungCap>(nccList);

            if (SelectedNhaCungCapLichSu == null || !DanhSachNhaCungCap.Contains(SelectedNhaCungCapLichSu))
                SelectedNhaCungCapLichSu = DanhSachNhaCungCap.FirstOrDefault(x => x.MaNhaCungCap == 0);
        }

        /// <summary>
        /// Đồng bộ thông tin nhập liệu khi chọn nhà cung cấp.
        /// </summary>
        private void SyncNhaCungCapSelection()
        {
            TenNhaCungCap = _selectedNhaCungCap?.TenNhaCungCap;
            NguoiLienHe = _selectedNhaCungCap?.NguoiLienHe;
            SoDienThoai = _selectedNhaCungCap?.SoDienThoai;
            Email = _selectedNhaCungCap?.Email;
            DiaChi = _selectedNhaCungCap?.DiaChi;
            ThongTinThem = _selectedNhaCungCap?.ThongTinThem;
        }

        /// <summary>
        /// Thêm mới nhà cung cấp vào DB.
        /// </summary>
        private void AddNhaCungCap(object p)
        {
            var ncc = new NhaCungCap
            {
                TenNhaCungCap = TenNhaCungCap,
                NguoiLienHe = NguoiLienHe,
                SoDienThoai = SoDienThoai,
                Email = Email,
                DiaChi = DiaChi,
                ThongTinThem = ThongTinThem,
                IsDeleted = false
            };
            DataProvider.Ins.Db.NhaCungCaps.Add(ncc);
            DataProvider.Ins.Db.SaveChanges();

            LoadNhaCungCapList();
            UpdateNhaCungCapCollections();
            RestarNhaCungCap();
        }

        /// <summary>
        /// Kiểm tra điều kiện cho phép thêm nhà cung cấp.
        /// </summary>
        private bool CanAddNhaCungCap(object p)
        {
            if (SelectedNhaCungCap != null)
                return false;
            if (string.IsNullOrWhiteSpace(TenNhaCungCap) || string.IsNullOrWhiteSpace(SoDienThoai) || string.IsNullOrWhiteSpace(Email))
                return false;
            if (this[nameof(TenNhaCungCap)] != null ||
                this[nameof(SoDienThoai)] != null ||
                this[nameof(Email)] != null)
                return false;
            return true;
        }

        /// <summary>
        /// Sửa thông tin nhà cung cấp được chọn.
        /// </summary>
        private void EditNhaCungCap(object p)
        {
            if (SelectedNhaCungCap != null)
            {
                var ncc = DataProvider.Ins.Db.NhaCungCaps.SingleOrDefault(x => x.MaNhaCungCap == SelectedNhaCungCap.MaNhaCungCap);
                if (ncc != null)
                {
                    ncc.TenNhaCungCap = TenNhaCungCap;
                    ncc.NguoiLienHe = NguoiLienHe;
                    ncc.SoDienThoai = SoDienThoai;
                    ncc.Email = Email;
                    ncc.DiaChi = DiaChi;
                    ncc.ThongTinThem = ThongTinThem;
                    DataProvider.Ins.Db.SaveChanges();
                    LoadNhaCungCapList();
                    UpdateNhaCungCapCollections();
                }
            }
        }

        /// <summary>
        /// Kiểm tra điều kiện cho phép sửa nhà cung cấp.
        /// </summary>
        private bool CanEditNhaCungCap(object p)
        {
            if (SelectedNhaCungCap == null || string.IsNullOrWhiteSpace(TenNhaCungCap) ||
                string.IsNullOrWhiteSpace(SoDienThoai) || string.IsNullOrWhiteSpace(Email))
                return false;

            // Tạo DbContext mới thay vì dùng DataProvider.Ins.Db
            using (var db = new QuanLiLinhKienContext())
            {
                return !db.NhaCungCaps.Any(x =>
                    (x.SoDienThoai == SoDienThoai || x.Email == Email)
                    && x.MaNhaCungCap != SelectedNhaCungCap.MaNhaCungCap
                    && (x.IsDeleted == false || x.IsDeleted == null));
            }
        }

        /// <summary>
        /// Xóa mềm nhà cung cấp được chọn.
        /// </summary>
        private void DeleteNhaCungCap(object p)
        {
            if (SelectedNhaCungCap != null)
            {
                var ncc = DataProvider.Ins.Db.NhaCungCaps.SingleOrDefault(x => x.MaNhaCungCap == SelectedNhaCungCap.MaNhaCungCap);
                if (ncc != null)
                {
                    ncc.IsDeleted = true;
                    DataProvider.Ins.Db.SaveChanges();
                    LoadNhaCungCapList();
                    UpdateNhaCungCapCollections();
                    RestarNhaCungCap();
                }
            }
        }

        /// <summary>
        /// Đặt lại form nhập liệu nhà cung cấp.
        /// </summary>
        private void RestarNhaCungCap()
        {
            SelectedNhaCungCap = null;
            TenNhaCungCap = string.Empty;
            NguoiLienHe = string.Empty;
            SoDienThoai = string.Empty;
            Email = string.Empty;
            DiaChi = string.Empty;
            ThongTinThem = string.Empty;
        }

        /// <summary>
        /// Kiểm tra điều kiện cho phép thêm sản phẩm nhập kho.
        /// </summary>
        private bool CanAddSanPham(object p)
        {
            if (string.IsNullOrWhiteSpace(NewSanPham.TenSanPham)) return false;
            if (NewSanPham.DonGia <= 0 || NewSanPham.GiaBan <= 0) return false;
            if (NewSanPham.SelectedLoaiSanPham == null || NewSanPham.SelectedDonViTinh == null)
                return false;
            if (NewSanPham.SelectedNhaCungCap == null)
                return false;
            return true;
        }

        /// <summary>
        /// Thêm sản phẩm mới vào DB nếu chưa tồn tại (dùng cho nhập kho).
        /// </summary>
        private void AddSanPham(object p)
        {
            var maLoaiSanPham = LoaiSanPhamList.FirstOrDefault(l => l.TenLoaiSanPham == NewSanPham.SelectedLoaiSanPham.TenLoaiSanPham)?.MaLoaiSanPham;
            var maDonVi = DonViTinhList.FirstOrDefault(d => d.TenDonVi == NewSanPham.SelectedDonViTinh.TenDonVi)?.MaDonVi;
            var tenSanPham = NewSanPham.TenSanPham?.Trim().ToLowerInvariant();

            var sanPham = DataProvider.Ins.Db.SanPhams.FirstOrDefault(sp =>
                sp.TenSanPham.Trim().ToLower() == tenSanPham &&
                sp.MaLoaiSanPham == maLoaiSanPham &&
                sp.MaDonVi == maDonVi &&
                (sp.IsDeleted == false || sp.IsDeleted == null)
            );

            if (sanPham == null)
            {
                sanPham = new SanPham
                {
                    TenSanPham = NewSanPham.TenSanPham,
                    MaLoaiSanPham = maLoaiSanPham,
                    MaDonVi = maDonVi,
                    MaNhaCungCap = NewSanPham.SelectedNhaCungCap.MaNhaCungCap,
                    GiaBan = NewSanPham.GiaBan
                };
                DataProvider.Ins.Db.SanPhams.Add(sanPham);
                DataProvider.Ins.Db.SaveChanges();
            }
        }

        /// <summary>
        /// Mở dialog thêm sản phẩm nhập kho.
        /// </summary>
        private void OpenAddSanPhamNhapDialog()
        {
            if (SelectedNhaCungCapNhap == null)
            {
                MessageBox.Show("Vui lòng chọn nhà cung cấp trước khi thêm sản phẩm!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            NewSanPham = new SanPhamNhapMoi();
            NewSanPham.SelectedNhaCungCap = SelectedNhaCungCapNhap;
            OnPropertyChanged(nameof(NewSanPham));
            IsOpenAddSanPhamNhapDialog = true;
        }

        /// <summary>
        /// Đóng dialog thêm sản phẩm nhập kho.
        /// </summary>
        private void CancelAddSanPhamNhap()
        {
            IsOpenAddSanPhamNhapDialog = false;
        }

        /// <summary>
        /// Lưu sản phẩm nhập kho vào danh sách tạm (chưa lưu DB).
        /// </summary>
        private void SaveAddSanPhamNhap()
        {
            if (string.IsNullOrWhiteSpace(NewSanPham.TenSanPham)
                || NewSanPham.SelectedLoaiSanPham == null
                || NewSanPham.SelectedDonViTinh == null
                || NewSanPham.DonGia <= 0
                || NewSanPham.GiaBan <= 0
                || NewSanPham.SoLuong <= 0)
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin sản phẩm!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DanhSachSanPhamNhapDisplay.Any(sp =>
                sp.TenSanPham == NewSanPham.TenSanPham &&
                sp.TenLoaiSanPham == NewSanPham.SelectedLoaiSanPham.TenLoaiSanPham))
            {
                MessageBox.Show("Sản phẩm này đã tồn tại trong danh sách.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DanhSachSanPhamNhapDisplay.Add(new SanPhamNhapDisplay
            {
                MaSanPham = null,
                TenSanPham = NewSanPham.TenSanPham,
                TenLoaiSanPham = NewSanPham.SelectedLoaiSanPham.TenLoaiSanPham,
                TenDonVi = NewSanPham.SelectedDonViTinh.TenDonVi,
                SoLuong = (int)NewSanPham.SoLuong,
                DonGia = NewSanPham.DonGia,
                GiaBan = NewSanPham.GiaBan
            });
            IsOpenAddSanPhamNhapDialog = false;
            OnPropertyChanged(nameof(TongTienPhieuNhap));
        }

        /// <summary>
        /// Kiểm tra điều kiện cho phép lưu phiếu nhập kho.
        /// </summary>
        private bool CanLuuPhieuNhap()
        {
            return SelectedNhaCungCapNhap != null
                && NgayNhap != null
                && DanhSachSanPhamNhapDisplay.Count > 0
                && DanhSachSanPhamNhapDisplay.All(x => x.SoLuong > 0 && x.DonGia > 0 && x.GiaBan > 0);
        }

        /// <summary>
        /// Lưu phiếu nhập kho và cập nhật tồn kho, sản phẩm, chi tiết nhập kho vào DB.
        /// </summary>
        public void LuuPhieuNhap()
        {
            if (SelectedNhaCungCapNhap == null || NgayNhap == null || DanhSachSanPhamNhapDisplay == null || !DanhSachSanPhamNhapDisplay.Any())
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin phiếu nhập và sản phẩm.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var phieuNhap = new NhapKho
                    {
                        MaNhaCungCap = SelectedNhaCungCapNhap.MaNhaCungCap,
                        NgayNhap = NgayNhap.HasValue ? DateOnly.FromDateTime(NgayNhap.Value) : null,
                        GhiChu = GhiChu,
                        IsDeleted = false
                    };
                    db.NhapKhos.Add(phieuNhap);
                    db.SaveChanges();

                    foreach (var sp in DanhSachSanPhamNhapDisplay)
                    {
                        var sanPham = db.SanPhams.FirstOrDefault(s => s.TenSanPham == sp.TenSanPham && (s.IsDeleted == false || s.IsDeleted == null));
                        if (sanPham == null)
                        {
                            sanPham = new SanPham
                            {
                                TenSanPham = sp.TenSanPham,
                                MaLoaiSanPham = LoaiSanPhamList.FirstOrDefault(l => l.TenLoaiSanPham == sp.TenLoaiSanPham)?.MaLoaiSanPham,
                                MaDonVi = DonViTinhList.FirstOrDefault(d => d.TenDonVi == sp.TenDonVi)?.MaDonVi,
                                MaNhaCungCap = SelectedNhaCungCapNhap.MaNhaCungCap,
                                GiaBan = sp.GiaBan,
                                IsDeleted = false
                            };
                            db.SanPhams.Add(sanPham);
                            db.SaveChanges();
                        }

                        var chiTiet = new ChiTietNhapKho
                        {
                            MaNhapKho = phieuNhap.MaNhapKho,
                            MaSanPham = sanPham.MaSanPham,
                            SoLuong = sp.SoLuong,
                            DonGia = sp.DonGia,
                            GiaBan = sp.GiaBan,
                            NgayNhap = NgayNhap.HasValue ? NgayNhap.Value : DateTime.Now,
                            SoLuongDaBan = 0 // Luôn khởi tạo mới
                        };
                        db.ChiTietNhapKhos.Add(chiTiet);

                        var kho = db.Khos.FirstOrDefault(k => k.MaSanPham == sanPham.MaSanPham);
                        if (kho != null)
                        {
                            kho.TonKho += sp.SoLuong;
                            kho.NgayCapNhat = DateOnly.FromDateTime(DateTime.Now);
                        }
                        else
                        {
                            db.Khos.Add(new Kho
                            {
                                MaSanPham = sanPham.MaSanPham,
                                TonKho = sp.SoLuong,
                                NgayCapNhat = DateOnly.FromDateTime(DateTime.Now),
                                IsDeleted = false
                            });
                        }
                    }
                    db.SaveChanges();
                }

                MessageBox.Show("Lưu phiếu nhập thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                WeakReferenceMessenger.Default.Send(new TonKhoChangedMessage());
                LoadDanhSachPhieuNhap();
                DanhSachSanPhamNhapDisplay.Clear();
                OnPropertyChanged(nameof(TongTienPhieuNhap));
                LoadLichSuNhapHangTheoNCC();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi lưu phiếu nhập: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Hủy phiếu nhập kho (xóa danh sách sản phẩm nhập, reset form).
        /// </summary>
        private void HuyPhieuNhap()
        {
            DanhSachSanPhamNhapDisplay.Clear();
            GhiChu = string.Empty;
            SelectedNhaCungCapNhap = null;
            NgayNhap = null; // Thay đổi từ DateTime.Now thành null
            OnPropertyChanged(nameof(TongTienPhieuNhap));
        }

        /// <summary>
        /// Xóa sản phẩm nhập kho khỏi danh sách tạm.
        /// </summary>
        private void XoaSanPhamNhap()
        {
            if (SelectedSanPhamNhap != null)
            {
                DanhSachSanPhamNhapDisplay.Remove(SelectedSanPhamNhap);
                OnPropertyChanged(nameof(TongTienPhieuNhap));
            }
        }

        /// <summary>
        /// Mở popup/thông tin chi tiết phiếu nhập kho.
        /// </summary>
        private void OpenThongTinNhapKho(PhieuNhapDisplay phieu)
        {
            if (phieu == null) return;

            using (var db = new QuanLiLinhKienContext())
            {
                var phieuNhap = db.NhapKhos
                    .Include(nk => nk.ChiTietNhapKhos)
                        .ThenInclude(ct => ct.SanPham)
                            .ThenInclude(sp => sp.MaLoaiSanPhamNavigation)
                    .Include(nk => nk.ChiTietNhapKhos)
                        .ThenInclude(ct => ct.SanPham)
                            .ThenInclude(sp => sp.MaDonViNavigation)
                    .FirstOrDefault(nk => nk.MaNhapKho == phieu.MaPhieuNhap);

                if (phieuNhap == null)
                {
                    MessageBox.Show("Không tìm thấy phiếu nhập kho.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var chiTietList = phieuNhap.ChiTietNhapKhos.Select(ct => new SanPhamNhapDisplay
                {
                    MaSanPham = ct.MaSanPham,
                    TenSanPham = ct.SanPham?.TenSanPham ?? "",
                    TenLoaiSanPham = ct.SanPham?.MaLoaiSanPhamNavigation?.TenLoaiSanPham ?? "",
                    TenDonVi = ct.SanPham?.MaDonViNavigation?.TenDonVi ?? "",
                    SoLuong = ct.SoLuong,
                    DonGia = ct.DonGia,
                    GiaBan = ct.GiaBan,
                    TongTien = ct.SoLuong * ct.DonGia
                }).ToList();

                var window = new ThongTinNhapKhoWindow();
                window.DataContext = new ThongTinNhapKhoViewModel(
                    phieu.MaPhieuNhap,
                    phieu.MaNhaCungCap,
                    phieu.TenNhaCungCap,
                    phieu.NgayNhap,
                    chiTietList.Sum(x => x.TongTien),
                    chiTietList.Sum(x => x.SoLuong),
                    phieu.GhiChu,
                    chiTietList
                );
                window.ShowDialog();
            }
        }

        /// <summary>
        /// Xóa mềm phiếu nhập kho (IsDeleted = true).
        /// </summary>
        private void DeletePhieuNhap(PhieuNhapDisplay phieu)
        {
            if (phieu == null) return;

            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa phiếu nhập [{phieu.MaPhieuNhap}] không?",
                "Xác nhận xóa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            using (var db = new QuanLiLinhKienContext())
            {
                var nhapKho = db.NhapKhos
                    .Include(nk => nk.ChiTietNhapKhos)
                    .FirstOrDefault(nk => nk.MaNhapKho == phieu.MaPhieuNhap);

                if (nhapKho != null)
                {
                    nhapKho.IsDeleted = true;
                    db.SaveChanges();
                }
            }

            LoadDanhSachPhieuNhap();
            MessageBox.Show("Đã xóa phiếu nhập thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// Cập nhật lại các collection nhà cung cấp cho combobox, filter.
        /// </summary>
        private void UpdateNhaCungCapCollections()
        {
            DanhSachNhaCungCapHienThi = new ObservableCollection<NhaCungCap>(DanhSachNhaCungCap.Where(x => x.MaNhaCungCap != 0));
            OnPropertyChanged(nameof(DanhSachNhaCungCapHienThi));
            NhaCungCapList = new ObservableCollection<NhaCungCap>(DanhSachNhaCungCap);
            OnPropertyChanged(nameof(NhaCungCapList));
        }

        #endregion

        #region ================== Validation (IDataErrorInfo) ==================

        public string this[string columnName]
        {
            get
            {
                switch (columnName)
                {
                    case nameof(TenNhaCungCap):
                        if (!string.IsNullOrWhiteSpace(TenNhaCungCap))
                        {
                            // Fix: Tạo DbContext riêng thay vì dùng singleton
                            using (var db = new QuanLiLinhKienContext())
                            {
                                var isDuplicate = db.NhaCungCaps.Any(x =>
                                    x.TenNhaCungCap == TenNhaCungCap &&
                                    (x.IsDeleted == false || x.IsDeleted == null) &&
                                    (SelectedNhaCungCap == null || x.MaNhaCungCap != SelectedNhaCungCap.MaNhaCungCap)
                                );
                                if (isDuplicate)
                                    return "Tên nhà cung cấp đã tồn tại";
                            }
                        }
                        break;
                    case nameof(SoDienThoai):
                        if (!string.IsNullOrWhiteSpace(SoDienThoai))
                        {
                            // Fix: Tạo DbContext riêng thay vì dùng singleton
                            using (var db = new QuanLiLinhKienContext())
                            {
                                var isDuplicate = db.NhaCungCaps.Any(x =>
                                    x.SoDienThoai == SoDienThoai &&
                                    (x.IsDeleted == false || x.IsDeleted == null) &&
                                    (SelectedNhaCungCap == null || x.MaNhaCungCap != SelectedNhaCungCap.MaNhaCungCap)
                                );
                                if (isDuplicate)
                                    return "Số điện thoại đã tồn tại";
                            }
                        }
                        break;
                    case nameof(Email):
                        if (!string.IsNullOrWhiteSpace(Email))
                        {
                            // Fix: Tạo DbContext riêng thay vì dùng singleton
                            using (var db = new QuanLiLinhKienContext())
                            {
                                var isDuplicate = db.NhaCungCaps.Any(x =>
                                    x.Email == Email &&
                                    (x.IsDeleted == false || x.IsDeleted == null) &&
                                    (SelectedNhaCungCap == null || x.MaNhaCungCap != SelectedNhaCungCap.MaNhaCungCap)
                                );
                                if (isDuplicate)
                                    return "Email đã tồn tại";
                            }
                        }
                        break;
                }
                return null;
            }
        }
        public string Error => null;

        #endregion

        /// <summary>
        /// Tổng giá trị nhập hàng được format
        /// </summary>
        public string TongGiaTriNhapFormatted => TongGiaTriNhap.ToString("N0") + " VNĐ";

        /// <summary>
        /// Thiết lập khoảng thời gian mặc định
        /// </summary>
        private void SetDefaultTimeRange(string period)
        {
            _isLoadingData = true;
            try
            {
                var today = DateTime.Now;
                
                switch (period)
                {
                    case "CurrentMonth":
                        _tuNgayThongKe = new DateTime(today.Year, today.Month, 1);
                        _denNgayThongKe = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
                        break;
                        
                    case "LastMonth":
                        var lastMonth = today.AddMonths(-1);
                        _tuNgayThongKe = new DateTime(lastMonth.Year, lastMonth.Month, 1);
                        _denNgayThongKe = new DateTime(lastMonth.Year, lastMonth.Month, DateTime.DaysInMonth(lastMonth.Year, lastMonth.Month));
                        break;
                        
                    case "Last30Days":
                        _tuNgayThongKe = today.AddDays(-30);
                        _denNgayThongKe = today;
                        break;
                        
                    case "CurrentYear":
                        _tuNgayThongKe = new DateTime(today.Year, 1, 1);
                        _denNgayThongKe = new DateTime(today.Year, 12, 31);
                        break;
                        
                    case "Last7Days":
                        _tuNgayThongKe = today.AddDays(-7);
                        _denNgayThongKe = today;
                        break;
                        
                    default:
                        _tuNgayThongKe = new DateTime(today.Year, today.Month, 1);
                        _denNgayThongKe = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
                        break;
                }
                
                // Notify sau khi đã set xong
                OnPropertyChanged(nameof(TuNgayThongKe));
                OnPropertyChanged(nameof(DenNgayThongKe));
            }
            finally
            {
                _isLoadingData = false;
            }
        }

        /// <summary>
        /// Tải toàn bộ dữ liệu thống kê (sync version)
        /// </summary>
        public void LoadThongKe()
        {
            if (_isLoadingData || IsLoadingThongKe)
                return;
                
            // Chỉ load thống kê khi có ít nhất một ngày được chọn
            if (!TuNgayThongKe.HasValue && !DenNgayThongKe.HasValue)
            {
                ResetStatisticsData();
                return;
            }

            IsLoadingThongKe = true;
            
            try
            {
                LoadThongKeTongQuan();
                LoadThongKeSanPham();
                LoadThongKeNhaCungCap();
                LoadTopNhaCungCap();
                LoadChartGiaTriNhap();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu thống kê: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoadingThongKe = false;
            }
        }

        #endregion

        #region ================== Export Report Methods ==================

        /// <summary>
        /// Xuất báo cáo thống kê nhập kho ra file Excel
        /// </summary>
        private void ExportExcelReport()
        {
            try
            {
                if (!TuNgayThongKe.HasValue && !DenNgayThongKe.HasValue)
                {
                    MessageBox.Show("Vui lòng chọn khoảng thời gian để xuất báo cáo!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Excel Files|*.xlsx",
                    DefaultExt = "xlsx",
                    FileName = $"BaoCaoThongKeNhapKho_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    Mouse.OverrideCursor = Cursors.Wait;

                    using (var workbook = new XLWorkbook())
                    {
                        CreateOverviewSheet(workbook);
                        CreateDetailStatisticsSheet(workbook);
                        CreateSupplierStatisticsSheet(workbook);
                        CreateProductStatisticsSheet(workbook);

                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    Mouse.OverrideCursor = null;

                    MessageBox.Show("Xuất báo cáo Excel thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Mở file sau khi xuất
                    if (MessageBox.Show("Bạn có muốn mở file vừa xuất không?", "Mở file", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        Process.Start(new ProcessStartInfo(saveFileDialog.FileName) { UseShellExecute = true });
                    }
                }
            }
            catch (Exception ex)
            {
                Mouse.OverrideCursor = null;
                MessageBox.Show($"Lỗi khi xuất Excel: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Xuất báo cáo thống kê nhập kho ra file PDF
        /// </summary>
        private void ExportPdfReport()
        {
            try
            {
                if (!TuNgayThongKe.HasValue && !DenNgayThongKe.HasValue)
                {
                    MessageBox.Show("Vui lòng chọn khoảng thời gian để xuất báo cáo!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Đảm bảo sử dụng license community cho QuestPDF
                QuestPDF.Settings.License = LicenseType.Community;

                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "PDF Files|*.pdf",
                    DefaultExt = "pdf",
                    FileName = $"BaoCaoThongKeNhapKho_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    Mouse.OverrideCursor = Cursors.Wait;

                    var filePath = saveFileDialog.FileName;

                    // Tạo PDF với QuestPDF
                    Document.Create(container =>
                    {
                        container.Page(page =>
                        {
                            page.Size(PageSizes.A4);
                            page.Margin(20);

                            CreatePdfHeader(page);
                            CreatePdfContent(page);
                        });
                    }).GeneratePdf(filePath);

                    Mouse.OverrideCursor = null;

                    MessageBox.Show("Xuất báo cáo PDF thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Mở file sau khi xuất
                    if (MessageBox.Show("Bạn có muốn mở file vừa xuất không?", "Mở file", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
                    }
                }
            }
            catch (Exception ex)
            {
                Mouse.OverrideCursor = null;
                MessageBox.Show($"Lỗi khi xuất PDF: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #region ================== Excel Export Helper Methods ==================

        /// <summary>
        /// Tạo sheet tổng quan cho báo cáo Excel
        /// </summary>
        private void CreateOverviewSheet(XLWorkbook workbook)
        {
            var sheet = workbook.Worksheets.Add("Tổng quan");

            // Tiêu đề báo cáo
            sheet.Cell(1, 1).Value = "BÁO CÁO THỐNG KÊ NHẬP KHO";
            sheet.Range(1, 1, 1, 6).Merge();
            sheet.Cell(1, 1).Style
                .Font.SetBold(true)
                .Font.SetFontSize(18)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.LightBlue);

            // Thông tin thời gian
            sheet.Cell(3, 1).Value = "Thời gian báo cáo:";
            sheet.Cell(3, 2).Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

            var timeRange = "";
            if (TuNgayThongKe.HasValue && DenNgayThongKe.HasValue)
                timeRange = $"Từ {TuNgayThongKe.Value:dd/MM/yyyy} đến {DenNgayThongKe.Value:dd/MM/yyyy}";
            else if (TuNgayThongKe.HasValue)
                timeRange = $"Từ {TuNgayThongKe.Value:dd/MM/yyyy}";
            else if (DenNgayThongKe.HasValue)
                timeRange = $"Đến {DenNgayThongKe.Value:dd/MM/yyyy}";

            sheet.Cell(4, 1).Value = "Khoảng thời gian:";
            sheet.Cell(4, 2).Value = timeRange;

            // Bảng thống kê tổng quan
            sheet.Cell(6, 1).Value = "THỐNG KÊ TỔNG QUAN";
            sheet.Range(6, 1, 6, 6).Merge();
            sheet.Cell(6, 1).Style
                .Font.SetBold(true)
                .Font.SetFontSize(14)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.LightGray);

            // Headers
            var row = 7;
            sheet.Cell(row, 1).Value = "Chỉ tiêu";
            sheet.Cell(row, 2).Value = "Giá trị";
            sheet.Range(row, 1, row, 2).Style
                .Font.SetBold(true)
                .Fill.SetBackgroundColor(XLColor.Gray)
                .Font.SetFontColor(XLColor.White);

            // Dữ liệu
            var stats = new[]
            {
                new { Name = "Tổng số phiếu nhập", Value = TongSoPhieuNhap.ToString("N0") },
                new { Name = "Tổng giá trị nhập", Value = TongGiaTriNhap.ToString("N0") + " VNĐ" },
                new { Name = "Tổng số lượng sản phẩm", Value = TongSoLuongSanPham.ToString("N0") },
                new { Name = "Số nhà cung cấp tham gia", Value = SoNhaCungCap.ToString("N0") }
            };

            row = 8;
            foreach (var stat in stats)
            {
                sheet.Cell(row, 1).Value = stat.Name;
                sheet.Cell(row, 2).Value = stat.Value;
                row++;
            }

            // Định dạng bảng
            var tableRange = sheet.Range(7, 1, row - 1, 2);
            tableRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            tableRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);

            // Tự động điều chỉnh độ rộng cột
            sheet.Column(1).Width = 30;
            sheet.Column(2).Width = 25;
        }

        /// <summary>
        /// Tạo sheet thống kê chi tiết
        /// </summary>
        private void CreateDetailStatisticsSheet(XLWorkbook workbook)
        {
            var sheet = workbook.Worksheets.Add("Chi tiết phiếu nhập");

            // Header
            sheet.Cell(1, 1).Value = "CHI TIẾT PHIẾU NHẬP KHO";
            sheet.Range(1, 1, 1, 7).Merge();
            sheet.Cell(1, 1).Style
                .Font.SetBold(true)
                .Font.SetFontSize(16)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.LightBlue);

            // Lấy dữ liệu chi tiết phiếu nhập
            using (var db = new QuanLiLinhKienContext())
            {
                var query = db.NhapKhos
                    .Include(nk => nk.MaNhaCungCapNavigation)
                    .Include(nk => nk.ChiTietNhapKhos)
                        .ThenInclude(ct => ct.SanPham)
                    .Where(nk => nk.IsDeleted == false || nk.IsDeleted == null);

                query = ApplyDateFilter(query);

                var phieuNhapList = query.ToList();

                // Headers cho bảng dữ liệu
                var headers = new[] { "Mã phiếu", "Ngày nhập", "Nhà cung cấp", "Tên sản phẩm", "Số lượng", "Đơn giá", "Thành tiền" };
                var headerRow = 3;
                for (int i = 0; i < headers.Length; i++)
                {
                    sheet.Cell(headerRow, i + 1).Value = headers[i];
                    sheet.Cell(headerRow, i + 1).Style
                        .Font.SetBold(true)
                        .Fill.SetBackgroundColor(XLColor.Gray)
                        .Font.SetFontColor(XLColor.White);
                }

                // Dữ liệu
                var dataRow = 4;
                foreach (var phieuNhap in phieuNhapList)
                {
                    foreach (var chiTiet in phieuNhap.ChiTietNhapKhos)
                    {
                        sheet.Cell(dataRow, 1).Value = phieuNhap.MaNhapKho;
                        sheet.Cell(dataRow, 2).Value = phieuNhap.NgayNhap?.ToString("dd/MM/yyyy") ?? "";
                        sheet.Cell(dataRow, 3).Value = phieuNhap.MaNhaCungCapNavigation?.TenNhaCungCap ?? "";
                        sheet.Cell(dataRow, 4).Value = chiTiet.SanPham?.TenSanPham ?? "";
                        sheet.Cell(dataRow, 5).Value = chiTiet.SoLuong;
                        sheet.Cell(dataRow, 6).Value = chiTiet.DonGia;
                        sheet.Cell(dataRow, 7).Value = chiTiet.SoLuong * chiTiet.DonGia;

                        // Format số
                        sheet.Cell(dataRow, 6).Style.NumberFormat.Format = "#,##0";
                        sheet.Cell(dataRow, 7).Style.NumberFormat.Format = "#,##0";

                        dataRow++;
                    }
                }

                // Định dạng bảng
                if (dataRow > 4)
                {
                    var tableRange = sheet.Range(headerRow, 1, dataRow - 1, headers.Length);
                    tableRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                    tableRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
                }

                // Tự động điều chỉnh độ rộng cột
                sheet.Columns().AdjustToContents();
            }
        }

        /// <summary>
        /// Tạo sheet thống kê nhà cung cấp
        /// </summary>
        private void CreateSupplierStatisticsSheet(XLWorkbook workbook)
        {
            var sheet = workbook.Worksheets.Add("Thống kê NCC");

            // Header
            sheet.Cell(1, 1).Value = "THỐNG KÊ THEO NHÀ CUNG CẤP";
            sheet.Range(1, 1, 1, 4).Merge();
            sheet.Cell(1, 1).Style
                .Font.SetBold(true)
                .Font.SetFontSize(16)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.LightBlue);

            // Headers cho bảng dữ liệu
            var headers = new[] { "STT", "Tên nhà cung cấp", "Số phiếu nhập", "Tổng giá trị (VNĐ)" };
            var headerRow = 3;
            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cell(headerRow, i + 1).Value = headers[i];
                sheet.Cell(headerRow, i + 1).Style
                    .Font.SetBold(true)
                    .Fill.SetBackgroundColor(XLColor.Gray)
                    .Font.SetFontColor(XLColor.White);
            }

            // Dữ liệu từ ThongKeNhaCungCap
            var dataRow = 4;
            foreach (var item in ThongKeNhaCungCap)
            {
                sheet.Cell(dataRow, 1).Value = item.STT;
                sheet.Cell(dataRow, 2).Value = item.TenNhaCungCap;
                sheet.Cell(dataRow, 3).Value = item.SoPhieuNhap;
                sheet.Cell(dataRow, 4).Value = item.TongGiaTri;

                // Format số
                sheet.Cell(dataRow, 4).Style.NumberFormat.Format = "#,##0";

                dataRow++;
            }

            // Định dạng bảng
            if (dataRow > 4)
            {
                var tableRange = sheet.Range(headerRow, 1, dataRow - 1, headers.Length);
                tableRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                tableRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
            }

            // Tự động điều chỉnh độ rộng cột
            sheet.Columns().AdjustToContents();
        }

        /// <summary>
        /// Tạo sheet thống kê sản phẩm
        /// </summary>
        private void CreateProductStatisticsSheet(XLWorkbook workbook)
        {
            var sheet = workbook.Worksheets.Add("Thống kê sản phẩm");

            // Header
            sheet.Cell(1, 1).Value = "THỐNG KÊ THEO SẢN PHẨM";
            sheet.Range(1, 1, 1, 4).Merge();
            sheet.Cell(1, 1).Style
                .Font.SetBold(true)
                .Font.SetFontSize(16)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.LightBlue);

            // Headers cho bảng dữ liệu
            var headers = new[] { "STT", "Tên sản phẩm", "Số lượng nhập", "Giá trị (VNĐ)" };
            var headerRow = 3;
            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cell(headerRow, i + 1).Value = headers[i];
                sheet.Cell(headerRow, i + 1).Style
                    .Font.SetBold(true)
                    .Fill.SetBackgroundColor(XLColor.Gray)
                    .Font.SetFontColor(XLColor.White);
            }

            // Dữ liệu từ ThongKeSanPham
            var dataRow = 4;
            foreach (var item in ThongKeSanPham)
            {
                sheet.Cell(dataRow, 1).Value = item.STT;
                sheet.Cell(dataRow, 2).Value = item.TenSanPham;
                sheet.Cell(dataRow, 3).Value = item.SoLuongNhap;
                sheet.Cell(dataRow, 4).Value = item.GiaTri;

                // Format số
                sheet.Cell(dataRow, 4).Style.NumberFormat.Format = "#,##0";

                dataRow++;
            }

            // Định dạng bảng
            if (dataRow > 4)
            {
                var tableRange = sheet.Range(headerRow, 1, dataRow - 1, headers.Length);
                tableRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                tableRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
            }

            // Tự động điều chỉnh độ rộng cột
            sheet.Columns().AdjustToContents();
        }

        #endregion

        #region ================== PDF Export Helper Methods ==================

        /// <summary>
        /// Tạo header cho PDF
        /// </summary>
        private void CreatePdfHeader(PageDescriptor page)
        {
            page.Header().Column(header =>
            {
                header.Item().AlignCenter().Text("GEARSTORE - Linh Kiện Máy Tính")
                    .FontSize(18).Bold().FontColor(Colors.Blue.Medium);

                header.Item().AlignCenter().Text("BÁO CÁO THỐNG KÊ NHẬP KHO")
                    .FontSize(16).Bold().FontColor(Colors.Black);

                var timeRange = "";
                if (TuNgayThongKe.HasValue && DenNgayThongKe.HasValue)
                    timeRange = $"Từ {TuNgayThongKe.Value:dd/MM/yyyy} đến {DenNgayThongKe.Value:dd/MM/yyyy}";
                else if (TuNgayThongKe.HasValue)
                    timeRange = $"Từ {TuNgayThongKe.Value:dd/MM/yyyy}";
                else if (DenNgayThongKe.HasValue)
                    timeRange = $"Đến {DenNgayThongKe.Value:dd/MM/yyyy}";

                header.Item().AlignCenter().Text($"Thời gian: {timeRange}")
                    .FontSize(12).FontColor(Colors.Grey.Medium);

                header.Item().AlignCenter().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}")
                    .FontSize(10).FontColor(Colors.Grey.Medium);
            });
        }

        /// <summary>
        /// Tạo nội dung chính cho PDF
        /// </summary>
        private void CreatePdfContent(PageDescriptor page)
        {
            page.Content().Column(content =>
            {
                content.Spacing(15);

                // Thống kê tổng quan
                content.Item().Text("THỐNG KÊ TỔNG QUAN").FontSize(14).Bold().FontColor(Colors.Blue.Medium);

                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyle).Text("Chỉ tiêu").Bold();
                        header.Cell().Element(CellStyle).Text("Giá trị").Bold();
                    });

                    table.Cell().Element(CellStyle).Text("Tổng số phiếu nhập");
                    table.Cell().Element(CellStyle).Text($"{TongSoPhieuNhap:N0} phiếu");

                    table.Cell().Element(CellStyle).Text("Tổng giá trị nhập");
                    table.Cell().Element(CellStyle).Text($"{TongGiaTriNhap:N0} VNĐ");

                    table.Cell().Element(CellStyle).Text("Tổng số lượng sản phẩm");
                    table.Cell().Element(CellStyle).Text($"{TongSoLuongSanPham:N0} sản phẩm");

                    table.Cell().Element(CellStyle).Text("Số nhà cung cấp tham gia");
                    table.Cell().Element(CellStyle).Text($"{SoNhaCungCap:N0} nhà cung cấp");
                });

                // Top nhà cung cấp
                content.Item().Text("TOP NHÀ CUNG CẤP").FontSize(14).Bold().FontColor(Colors.Blue.Medium);

                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(30);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyle).Text("STT").Bold();
                        header.Cell().Element(CellStyle).Text("Tên nhà cung cấp").Bold();
                        header.Cell().Element(CellStyle).Text("Số phiếu").Bold();
                        header.Cell().Element(CellStyle).Text("Tổng giá trị").Bold();
                    });

                    foreach (var item in TopNhaCungCap.Take(10))
                    {
                        table.Cell().Element(CellStyle).Text(item.STT.ToString());
                        table.Cell().Element(CellStyle).Text(item.TenNhaCungCap);
                        table.Cell().Element(CellStyle).Text($"{item.SoPhieuNhap:N0}");
                        table.Cell().Element(CellStyle).Text($"{item.TongGiaTri:N0} VNĐ");
                    }
                });

                // Top sản phẩm nhập
                content.Item().Text("TOP SẢN PHẨM NHẬP").FontSize(14).Bold().FontColor(Colors.Blue.Medium);

                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(30);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyle).Text("STT").Bold();
                        header.Cell().Element(CellStyle).Text("Tên sản phẩm").Bold();
                        header.Cell().Element(CellStyle).Text("SL nhập").Bold();
                        header.Cell().Element(CellStyle).Text("Giá trị").Bold();
                    });

                    foreach (var item in ThongKeSanPham.Take(15))
                    {
                        table.Cell().Element(CellStyle).Text(item.STT.ToString());
                        table.Cell().Element(CellStyle).Text(item.TenSanPham);
                        table.Cell().Element(CellStyle).Text($"{item.SoLuongNhap:N0}");
                        table.Cell().Element(CellStyle).Text($"{item.GiaTri:N0} VNĐ");
                    }
                });

                // Style cho cell
                static IContainer CellStyle(IContainer container)
                {
                    return container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                   .PaddingVertical(4).PaddingHorizontal(8);
                }
            });
        }

        #endregion

        #endregion






    }
}
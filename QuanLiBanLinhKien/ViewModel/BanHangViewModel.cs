using QuanLiBanLinhKien.Models;
using QuanLiBanLinhKien.CustomModels;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using QuanLiBanLinhKien.ViewModel.Messages;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// Đại diện cho một mục trong giỏ hàng (có thể là sản phẩm hoặc dịch vụ).
    /// Lưu trữ thông tin về mã, tên, loại, giá, số lượng, tồn kho, hình ảnh, và phân biệt sản phẩm/dịch vụ.
    /// </summary>
    public class CartItem : BaseViewModel
    {
        // Mã sản phẩm (nếu là sản phẩm)
        public int? MaSanPham { get; set; }
        // Mã dịch vụ (nếu là dịch vụ)
        public int? MaDichVu { get; set; }
        // Tên sản phẩm/dịch vụ
        public string Name { get; set; } = "";
        // Loại sản phẩm/dịch vụ
        public string Type { get; set; } = "";
        // Giá bán
        public decimal Price { get; set; }
        // Số lượng trong giỏ hàng
        private int _quantity = 1;
        public int Quantity
        {
            get => _quantity;
            set { _quantity = value; OnPropertyChanged(); OnPropertyChanged(nameof(Total)); }
        }
        // Thành tiền = Giá * Số lượng
        public decimal Total => Price * Quantity;
        // Số lượng tồn kho (chỉ áp dụng cho sản phẩm)
        public int TonKho { get; set; }
        // Đường dẫn hình ảnh sản phẩm/dịch vụ
        public string? HinhAnh { get; set; }
        // Xác định đây là dịch vụ (true) hay sản phẩm (false)
        public bool IsService => MaDichVu.HasValue;
    }

    /// <summary>
    /// ViewModel chính cho chức năng bán hàng.
    /// Quản lý toàn bộ dữ liệu, logic và thao tác liên quan đến bán hàng, giỏ hàng, khách hàng, khuyến mãi, sản phẩm, dịch vụ.
    /// </summary>
    public partial class BanHangViewModel : BaseViewModel,
        IRecipient<ProductChangedMessage>,
        IRecipient<ServiceChangedMessage>,
        IRecipient<CustomerChangedMessage>,
        IRecipient<PromotionChangedMessage>
    {
        #region Singleton & Static Members

        /// <summary>
        /// Instance duy nhất của ViewModel (theo mẫu Singleton).
        /// Đảm bảo chỉ có một đối tượng BanHangViewModel trong suốt vòng đời ứng dụng.
        /// </summary>
        public static BanHangViewModel Instance { get; } = new BanHangViewModel();

        // Đối tượng đại diện cho "Tất cả" loại sản phẩm
        private static readonly LoaiSanPham AllProductType = new LoaiSanPham { MaLoaiSanPham = -1, TenLoaiSanPham = "Tất cả" };
        // Đối tượng đại diện cho "Tất cả" loại dịch vụ
        private static readonly LoaiDichVu AllServiceType = new LoaiDichVu { MaLoaiDichVu = -1, TenLoaiDichVu = "Tất cả" };

        #endregion

        #region Fields & Properties

        // Thông tin tên người dùng hiện tại (lấy từ CurrentUser)
        private string _currentUserName;
        public string CurrentUserName => string.IsNullOrEmpty(CurrentUser.UserName) ? "Chưa xác định" : CurrentUser.UserName;

        // Tên và mã loại khách lẻ (dùng khi khách không đăng ký)
        private string _tenLoaiKhachLe = "Khách lẻ";
        private int? _maLoaiKhachLe;

        // Danh sách sản phẩm và loại sản phẩm
        public ObservableCollection<SanPham> ProductList { get; set; } = new();
        public ObservableCollection<LoaiSanPham> ProductTypes { get; set; } = new();
        // Loại sản phẩm được chọn để lọc
        private LoaiSanPham? _selectedProductType;
        public LoaiSanPham? SelectedProductType
        {
            get => _selectedProductType;
            set { SetProperty(ref _selectedProductType, value); FilterProducts(); }
        }

        // Danh sách khách hàng và khách hàng được chọn
        public ObservableCollection<KhachHang> Customers { get; set; } = new();
        private KhachHang? _selectedCustomer;
        public KhachHang? SelectedCustomer
        {
            get => _selectedCustomer;
            set
            {
                if (SetProperty(ref _selectedCustomer, value))
                {
                    FilterPromotionsByCustomerType();
                }
            }
        }

        // Danh sách khuyến mãi và khuyến mãi được chọn
        public ObservableCollection<KhuyenMai> Promotions { get; set; } = new();
        public ObservableCollection<KhuyenMai> FilteredPromotions { get; set; } = new();
        private KhuyenMai? _selectedPromotion;
        public KhuyenMai? SelectedPromotion
        {
            get => _selectedPromotion;
            set
            {
                SetProperty(ref _selectedPromotion, value);
                OnPropertyChanged(nameof(DiscountAmount)); // ✅ THÊM DÒNG NÀY
                OnPropertyChanged(nameof(TotalAfterDiscount));
                OnPropertyChanged(nameof(Change));
            }
        }

        // Giỏ hàng (danh sách các CartItem)
        public ObservableCollection<CartItem> Cart { get; set; } = new();

        // Từ khóa tìm kiếm sản phẩm
        private string _searchProduct = "";
        public string SearchProduct
        {
            get => _searchProduct;
            set { SetProperty(ref _searchProduct, value); FilterProducts(); }
        }

        // Các thuộc tính tính toán: tổng tiền, giảm giá, tổng sau giảm, tiền khách đưa, tiền thối lại, điều kiện cho phép thanh toán
        public decimal SubTotal => Cart.Sum(x => x.Total); // Tổng tiền trước giảm giá
        public decimal DiscountAmount
        {
            get
            {
                if (SelectedPromotion != null && SelectedPromotion.PhanTraGiam.HasValue && SubTotal > 0)
                {
                    var discount = SubTotal * (decimal)SelectedPromotion.PhanTraGiam.Value / 100m;
                   
                    return Math.Round(discount, 0, MidpointRounding.AwayFromZero);
                }
                return 0;
            }
        }
        public decimal TotalAfterDiscount => SubTotal - DiscountAmount; // Tổng tiền sau giảm giá
        public decimal Total => TotalAfterDiscount; // Tổng tiền thực tế phải trả

        private decimal _customerPay;
        public decimal CustomerPay
        {
            get => _customerPay;
            set
            {
                SetProperty(ref _customerPay, value);
                OnPropertyChanged(nameof(Change));
                OnPropertyChanged(nameof(CanCheckout));
            }
        }
        public decimal Change => CustomerPay - TotalAfterDiscount; // Tiền thối lại cho khách
        public bool CanCheckout => CustomerPay > 0 && CustomerPay >= TotalAfterDiscount && Cart.Count > 0; // Điều kiện cho phép thanh toán

        // Danh sách dịch vụ và loại dịch vụ
        public ObservableCollection<DichVu> ServiceList { get; set; } = new();
        public ObservableCollection<LoaiDichVu> ServiceTypes { get; set; } = new();
        // Loại dịch vụ được chọn để lọc
        private LoaiDichVu? _selectedServiceType;
        public LoaiDichVu? SelectedServiceType
        {
            get => _selectedServiceType;
            set { SetProperty(ref _selectedServiceType, value); FilterServices(); }
        }
        // Từ khóa tìm kiếm dịch vụ
        private string _searchService = "";
        public string SearchService
        {
            get => _searchService;
            set { SetProperty(ref _searchService, value); FilterServices(); }
        }

        // Trạng thái popup xác nhận hóa đơn
        public bool IsConfirmPopupOpen
        {
            get => _isConfirmPopupOpen;
            set => SetProperty(ref _isConfirmPopupOpen, value);
        }
        private bool _isConfirmPopupOpen;

        // Mã hóa đơn vừa tạo (dùng để xem trước hoặc in hóa đơn)
        public int? LastCreatedInvoiceId { get; set; }

        // Tìm khách hàng theo số điện thoại
        private string _phoneInput;
        public string PhoneInput
        {
            get => _phoneInput;
            set
            {
                if (SetProperty(ref _phoneInput, value))
                {
                    LookupCustomerByPhone(_phoneInput);
                }
            }
        }
        // Tên khách hàng tìm được
        private string _foundCustomerName;
        public string FoundCustomerName
        {
            get => _foundCustomerName;
            set => SetProperty(ref _foundCustomerName, value);
        }
        // Loại khách hàng tìm được
        private string _foundCustomerType;
        public string FoundCustomerType
        {
            get => _foundCustomerType;
            set => SetProperty(ref _foundCustomerType, value);
        }

        #endregion

        #region Commands

        // Các lệnh (Command) cho các thao tác trên UI
        public ICommand AddToCartCommand { get; }
        public ICommand RemoveFromCartCommand { get; }
        public ICommand IncreaseQuantityCommand { get; }
        public ICommand DecreaseQuantityCommand { get; }
        public ICommand CreateInvoiceCommand { get; }
        public ICommand ShowPreviewInvoiceCommand { get; }
        public ICommand AddServiceToCartCommand { get; }
        public ICommand SearchServiceCommand { get; }
        public ICommand SearchProductCommand { get; }
        public ICommand ShowConfirmPopupCommand { get; }
        public ICommand ConfirmInvoiceCommand { get; }
        public ICommand CancelConfirmCommand { get; }

        #endregion

        #region Constructor & Initialization

        /// <summary>
        /// Hàm khởi tạo ViewModel.
        /// Thực hiện load dữ liệu ban đầu, khởi tạo các command, đăng ký nhận message, và thiết lập các sự kiện.
        /// </summary>
        public BanHangViewModel()
        {
            // Load dữ liệu ban đầu
            LoadMaLoaiKhachLe();
            LoadProductTypes();
            LoadProducts();
            LoadCustomers();
            LoadPromotions();
            LoadServiceTypes();
            LoadServices();

            // Khởi tạo các command cho các thao tác trên UI
            AddToCartCommand = new RelayCommand<SanPham>(AddToCart);
            RemoveFromCartCommand = new RelayCommand<CartItem>(RemoveFromCart);
            IncreaseQuantityCommand = new RelayCommand<CartItem>(IncreaseQuantity);
            DecreaseQuantityCommand = new RelayCommand<CartItem>(DecreaseQuantity);
            CreateInvoiceCommand = new RelayCommand(CreateInvoice);
            AddServiceToCartCommand = new RelayCommand<DichVu>(AddServiceToCart);
            SearchServiceCommand = new RelayCommand(FilterServices);
            SearchProductCommand = new RelayCommand(FilterProducts);

            ShowConfirmPopupCommand = new RelayCommand(() => IsConfirmPopupOpen = true);
            ConfirmInvoiceCommand = new RelayCommand(ConfirmInvoice);
            CancelConfirmCommand = new RelayCommand(() => IsConfirmPopupOpen = false);
            ShowPreviewInvoiceCommand = new RelayCommand(OpenPreviewInvoice);

            // Khi giỏ hàng thay đổi thì cập nhật lại các thuộc tính liên quan
            Cart.CollectionChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(SubTotal));
                OnPropertyChanged(nameof(DiscountAmount)); 
                OnPropertyChanged(nameof(TotalAfterDiscount));
                OnPropertyChanged(nameof(Change));
            };

            // Đăng ký nhận các message để cập nhật dữ liệu khi có thay đổi từ nơi khác
            WeakReferenceMessenger.Default.Register<ProductChangedMessage>(this);
            WeakReferenceMessenger.Default.Register<ServiceChangedMessage>(this);
            WeakReferenceMessenger.Default.Register<CustomerChangedMessage>(this);
            WeakReferenceMessenger.Default.Register<PromotionChangedMessage>(this);
            WeakReferenceMessenger.Default.Register<TonKhoChangedMessage>(this, async (r, m) =>
            {
                await Task.Delay(100);
                LoadProducts();
                FilterProducts();
            });

            // Khi thông tin người dùng thay đổi thì cập nhật lại tên người dùng
            CurrentUser.UserChanged += (s, e) => OnPropertyChanged(nameof(CurrentUserName));
            OnPropertyChanged(nameof(CurrentUserName));
        }

        #endregion

        #region Data Loading Methods

        /// <summary>
        /// Lấy mã loại khách lẻ từ cơ sở dữ liệu.
        /// Dùng để xác định khách lẻ khi không chọn khách hàng cụ thể.
        /// </summary>
        private void LoadMaLoaiKhachLe()
        {
            using var db = new QuanLiLinhKienContext();
            var khachLe = db.LoaiKhachHangs.FirstOrDefault(lkh => lkh.TenLoaiKhachHang.Contains("lẻ"));
            if (khachLe != null)
            {
                _maLoaiKhachLe = khachLe.MaLoaiKhachHang;
                _tenLoaiKhachLe = khachLe.TenLoaiKhachHang ?? "Khách lẻ";
            }
        }

        /// <summary>
        /// Load danh sách loại sản phẩm từ DB.
        /// Thêm mục "Tất cả" vào đầu danh sách để lọc toàn bộ sản phẩm.
        /// </summary>
        private void LoadProductTypes()
        {
            using var db = new QuanLiLinhKienContext();
            var types = db.LoaiSanPhams.Where(l => l.IsDeleted == null || l.IsDeleted == false).ToList();
            types.Insert(0, AllProductType);
            ProductTypes = new ObservableCollection<LoaiSanPham>(types);
            OnPropertyChanged(nameof(ProductTypes));
            if (SelectedProductType == null)
                SelectedProductType = AllProductType;
        }

        /// <summary>
        /// Load danh sách sản phẩm còn tồn kho từ DB.
        /// Chỉ lấy sản phẩm còn tồn kho, có hình ảnh và mô tả.
        /// Giá bán lấy theo FIFO (lô nhập kho đầu tiên còn hàng).
        /// </summary>
        private void LoadProducts()
        {
            using var db = new QuanLiLinhKienContext();
            var products = db.SanPhams
                .Include(sp => sp.MaLoaiSanPhamNavigation)
                .Where(sp => (sp.IsDeleted == null || sp.IsDeleted == false)
                    && !string.IsNullOrEmpty(sp.HinhAnh)
                    && !string.IsNullOrEmpty(sp.MoTa))
                .ToList();

            var filteredProducts = new List<SanPham>();
            foreach (var sp in products)
            {
                // Tính tồn kho thực tế
                sp.TonKho = db.Khos
                    .Where(k => k.MaSanPham == sp.MaSanPham && (k.IsDeleted == null || k.IsDeleted == false))
                    .Sum(k => k.TonKho ?? 0);

                if (sp.TonKho > 0)
                {
                    // Lấy giá bán theo FIFO (lô nhập kho đầu tiên còn hàng)
                    var fifoChiTiet = db.ChiTietNhapKhos
                        .Where(ct => ct.MaSanPham == sp.MaSanPham && (ct.IsDeleted == false || ct.IsDeleted == null))
                        .OrderBy(ct => ct.MaNhapKho)
                        .ToList();

                    int soLuongDaBan = db.ChiTietHoaDons
                        .Where(ct => ct.MaSanPham == sp.MaSanPham && (ct.IsDeleted == false || ct.IsDeleted == null))
                        .Sum(ct => ct.SoLuong);

                    foreach (var lo in fifoChiTiet)
                    {
                        int soLuongLo = lo.SoLuong;
                        if (soLuongDaBan >= soLuongLo)
                        {
                            soLuongDaBan -= soLuongLo;
                            continue;
                        }
                        else
                        {
                            sp.GiaBan = lo.GiaBan;
                            break;
                        }
                    }
                    filteredProducts.Add(sp);
                }
            }
            ProductList = new ObservableCollection<SanPham>(filteredProducts);
            OnPropertyChanged(nameof(ProductList));
        }

        /// <summary>
        /// Lọc sản phẩm theo loại và từ khóa tìm kiếm.
        /// </summary>
        private void FilterProducts()
        {
            using var db = new QuanLiLinhKienContext();
            var query = db.SanPhams
                .Include(sp => sp.MaLoaiSanPhamNavigation)
                .Where(sp => (sp.IsDeleted == null || sp.IsDeleted == false)
                    && !string.IsNullOrEmpty(sp.HinhAnh)
                    && !string.IsNullOrEmpty(sp.MoTa));

            if (!string.IsNullOrWhiteSpace(SearchProduct))
                query = query.Where(sp => sp.TenSanPham.Contains(SearchProduct));

            if (SelectedProductType != null && SelectedProductType.MaLoaiSanPham != -1)
                query = query.Where(sp => sp.MaLoaiSanPham == SelectedProductType.MaLoaiSanPham);

            var products = query.ToList();
            var filteredProducts = new List<SanPham>();

            foreach (var sp in products)
            {
                // Tính tồn kho thực tế
                sp.TonKho = db.Khos
                    .Where(k => k.MaSanPham == sp.MaSanPham && (k.IsDeleted == null || k.IsDeleted == false))
                    .Sum(k => k.TonKho ?? 0);

                if (sp.TonKho > 0)
                {
                    // Lấy giá bán theo FIFO
                    var fifoChiTiet = db.ChiTietNhapKhos
                        .Where(ct => ct.MaSanPham == sp.MaSanPham && (ct.IsDeleted == false || ct.IsDeleted == null))
                        .OrderBy(ct => ct.MaNhapKho)
                        .ToList();

                    int soLuongDaBan = db.ChiTietHoaDons
                        .Where(ct => ct.MaSanPham == sp.MaSanPham && (ct.IsDeleted == false || ct.IsDeleted == null))
                        .Sum(ct => ct.SoLuong);

                    foreach (var lo in fifoChiTiet)
                    {
                        int soLuongLo = lo.SoLuong;
                        if (soLuongDaBan >= soLuongLo)
                        {
                            soLuongDaBan -= soLuongLo;
                            continue;
                        }
                        else
                        {
                            sp.GiaBan = lo.GiaBan;
                            break;
                        }
                    }
                    filteredProducts.Add(sp);
                }
            }
            ProductList = new ObservableCollection<SanPham>(filteredProducts);
            OnPropertyChanged(nameof(ProductList));
        }

        /// <summary>
        /// Load danh sách khách hàng từ DB.
        /// </summary>
        private void LoadCustomers()
        {
            using var db = new QuanLiLinhKienContext();
            Customers = new ObservableCollection<KhachHang>(
                db.KhachHangs
                    .Include(kh => kh.MaLoaiKhachHangNavigation)
                    .Where(kh => kh.IsDeleted == null || kh.IsDeleted == false)
                    .ToList()
            );
            OnPropertyChanged(nameof(Customers));
        }

        /// <summary>
        /// Load danh sách khuyến mãi đang áp dụng (theo ngày hiện tại).
        /// </summary>
        private void LoadPromotions()
        {
            using var db = new QuanLiLinhKienContext();
            var today = DateOnly.FromDateTime(DateTime.Today);
            Promotions = new ObservableCollection<KhuyenMai>(
                db.KhuyenMais
                    .Where(km =>
                        (km.IsDeleted == null || km.IsDeleted == false) &&
                        km.NgayBatDau <= today &&
                        km.NgayKetThuc >= today
                    )
                    .ToList()
            );
            OnPropertyChanged(nameof(Promotions));
            FilterPromotionsByCustomerType();
        }

        /// <summary>
        /// Load danh sách loại dịch vụ từ DB.
        /// Thêm mục "Tất cả" vào đầu danh sách để lọc toàn bộ dịch vụ.
        /// </summary>
        private void LoadServiceTypes()
        {
            using var db = new QuanLiLinhKienContext();
            var types = db.LoaiDichVus.Where(l => l.IsDeleted == null || l.IsDeleted == false).ToList();
            types.Insert(0, AllServiceType);
            ServiceTypes = new ObservableCollection<LoaiDichVu>(types);
            OnPropertyChanged(nameof(ServiceTypes));
            if (SelectedServiceType == null)
                SelectedServiceType = AllServiceType;
        }

        /// <summary>
        /// Load danh sách dịch vụ từ DB.
        /// </summary>
        private void LoadServices()
        {
            using var db = new QuanLiLinhKienContext();
            ServiceList = new ObservableCollection<DichVu>(
                db.DichVus.Where(dv => dv.IsDeleted == null || dv.IsDeleted == false).ToList()
            );
            OnPropertyChanged(nameof(ServiceList));
        }

        /// <summary>
        /// Lọc dịch vụ theo loại và từ khóa tìm kiếm.
        /// </summary>
        private void FilterServices()
        {
            using var db = new QuanLiLinhKienContext();
            var query = db.DichVus.Where(dv => dv.IsDeleted == null || dv.IsDeleted == false);

            if (!string.IsNullOrWhiteSpace(SearchService))
                query = query.Where(dv => dv.TenDichVu.Contains(SearchService));

            if (SelectedServiceType != null && SelectedServiceType.MaLoaiDichVu != -1)
                query = query.Where(dv => dv.MaLoaiDichVu == SelectedServiceType.MaLoaiDichVu);

            ServiceList = new ObservableCollection<DichVu>(query.ToList());
            OnPropertyChanged(nameof(ServiceList));
        }

        /// <summary>
        /// Lọc khuyến mãi theo loại khách hàng (áp dụng đúng đối tượng).
        /// </summary>
        private void FilterPromotionsByCustomerType()
        {
            int? maLoai = null;
            if (SelectedCustomer?.MaLoaiKhachHang != null)
            {
                maLoai = SelectedCustomer.MaLoaiKhachHang.Value;
            }
            else
            {
                maLoai = _maLoaiKhachLe;
            }

            if (maLoai == null)
            {
                FilteredPromotions = new ObservableCollection<KhuyenMai>();
                OnPropertyChanged(nameof(FilteredPromotions));
                return;
            }

            // ✅ SỬA: Chỉ hiển thị khuyến mãi dành riêng cho loại khách hàng đó
            FilteredPromotions = new ObservableCollection<KhuyenMai>(
                Promotions.Where(km =>
                    km.MaLoaiKhachHang == maLoai // Chỉ lấy khuyến mãi dành riêng cho loại khách này
                )
            );
            OnPropertyChanged(nameof(FilteredPromotions));
        }

        #endregion

        #region Cart Operations

        /// <summary>
        /// Thêm sản phẩm vào giỏ hàng.
        /// Nếu sản phẩm đã có trong giỏ thì tăng số lượng, kiểm tra tồn kho.
        /// Nếu chưa có thì thêm mới.
        /// </summary>
        private void AddToCart(SanPham? product)
        {
            if (product == null) return;
            using var db = new QuanLiLinhKienContext();
            int tonKho = db.Khos.Where(k => k.MaSanPham == product.MaSanPham && (k.IsDeleted == null || k.IsDeleted == false)).Sum(k => k.TonKho ?? 0);

            var item = Cart.FirstOrDefault(x => x.MaSanPham == product.MaSanPham && !x.IsService);
            if (item != null)
            {
                if (item.Quantity < tonKho)
                    item.Quantity++;
            }
            else
            {
                Cart.Add(new CartItem
                {
                    MaSanPham = product.MaSanPham,
                    Name = product.TenSanPham ?? "",
                    Type = product.MaLoaiSanPhamNavigation?.TenLoaiSanPham ?? "",
                    Price = product.GiaBan ?? 0,
                    Quantity = 1,
                    TonKho = tonKho,
                    HinhAnh = product.HinhAnh
                });
            }
            OnPropertyChanged(nameof(Cart));
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(DiscountAmount)); 
            OnPropertyChanged(nameof(TotalAfterDiscount));
            OnPropertyChanged(nameof(Change));
        }

        /// <summary>
        /// Thêm dịch vụ vào giỏ hàng.
        /// Nếu dịch vụ đã có thì tăng số lượng, nếu chưa có thì thêm mới.
        /// </summary>
        private void AddServiceToCart(DichVu? service)
        {
            if (service == null) return;

            var item = Cart.FirstOrDefault(x => x.MaDichVu == service.MaDichVu && x.IsService);
            if (item != null)
            {
                item.Quantity++;
            }
            else
            {
                Cart.Add(new CartItem
                {
                    MaDichVu = service.MaDichVu,
                    Name = service.TenDichVu ?? "",
                    Type = service.MaLoaiDichVuNavigation?.TenLoaiDichVu ?? "",
                    Price = service.DonGia ?? 0,
                    Quantity = 1,
                    TonKho = 0,
                    HinhAnh = null
                });
            }
            OnPropertyChanged(nameof(Cart));
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(DiscountAmount)); 
            OnPropertyChanged(nameof(TotalAfterDiscount));
            OnPropertyChanged(nameof(Change));
        }

        /// <summary>
        /// Xóa một mục khỏi giỏ hàng.
        /// </summary>
        private void RemoveFromCart(CartItem? item)
        {
            if (item == null) return;
            Cart.Remove(item);
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(DiscountAmount)); 
            OnPropertyChanged(nameof(TotalAfterDiscount));
            OnPropertyChanged(nameof(Change));
        }

        /// <summary>
        /// Tăng số lượng một mục trong giỏ hàng (kiểm tra tồn kho nếu là sản phẩm).
        /// </summary>
        private void IncreaseQuantity(CartItem? item)
        {
            if (item == null) return;
            if (item.IsService || item.Quantity < item.TonKho)
                item.Quantity++;
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(DiscountAmount)); 
            OnPropertyChanged(nameof(TotalAfterDiscount));
            OnPropertyChanged(nameof(Change));
        }

        /// <summary>
        /// Giảm số lượng một mục trong giỏ hàng (không giảm dưới 1).
        /// </summary>
        private void DecreaseQuantity(CartItem? item)
        {
            if (item == null) return;
            if (item.Quantity > 1)
                item.Quantity--;
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(DiscountAmount)); 
            OnPropertyChanged(nameof(TotalAfterDiscount));
            OnPropertyChanged(nameof(Change));
        }

        #endregion

        #region Invoice Operations

        /// <summary>
        /// Tạo hóa đơn và lưu vào DB.
        /// Kiểm tra điều kiện, lưu hóa đơn, chi tiết hóa đơn, cập nhật kho, cập nhật khách hàng, gửi message cập nhật.
        /// </summary>
        private void CreateInvoice()
        {
            OnPropertyChanged(nameof(CurrentUserName));
            if (CurrentUser.UserId == null || CurrentUser.UserId == 0)
            {
                MessageBox.Show("Người dùng chưa đăng nhập!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (Cart.Count == 0)
            {
                MessageBox.Show("Giỏ hàng trống!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (CustomerPay < TotalAfterDiscount)
            {
                MessageBox.Show("Tiền khách đưa chưa đủ!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                int maHoaDon = LuuHoaDonVaChiTiet();
                if (maHoaDon > 0)
                {
                    LastCreatedInvoiceId = maHoaDon;
                    IsConfirmPopupOpen = false;
                    MessageBox.Show("Tạo hóa đơn thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    HienThiXemTruocHoaDon(maHoaDon);
                    WeakReferenceMessenger.Default.Send(new TonKhoChangedMessage());
                    WeakReferenceMessenger.Default.Send(new InvoiceChangedMessage(maHoaDon));
                    ResetGioHangSauThanhToan();
                }
                else
                {
                    MessageBox.Show("Không thể tạo hóa đơn. Vui lòng thử lại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tạo hóa đơn: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Lưu hóa đơn và chi tiết vào DB, xử lý trừ kho, cập nhật thông tin khách hàng.
        /// </summary>
        private int LuuHoaDonVaChiTiet()
        {
            using var db = new QuanLiLinhKienContext();
            using var transaction = db.Database.BeginTransaction();

            try
            {
                if (CurrentUser.UserId == null || CurrentUser.UserId <= 0)
                    throw new Exception("Không xác định được nhân viên bán hàng");

                // ✅ THÊM: Cập nhật thông tin khách hàng TRƯỚC khi tạo hóa đơn
                KhachHang? currentCustomer = null;
                if (SelectedCustomer != null)
                {
                    currentCustomer = db.KhachHangs
                        .Include(kh => kh.MaLoaiKhachHangNavigation)
                        .FirstOrDefault(kh => kh.MaKhachHang == SelectedCustomer.MaKhachHang);
                
                    if (currentCustomer != null)
                    {
                        currentCustomer.SoLanMua = (currentCustomer.SoLanMua ?? 0) + 1;
                        var chiTietHoaDon = Cart.Select(x => new ChiTietHoaDonVM
                        {
                            MaSanPham = x.MaSanPham,
                            MaDichVu = x.MaDichVu,
                            SoLuong = x.Quantity,
                            DonGia = x.Price,
                            ThanhTien = x.Total,
                            IsService = x.IsService
                        }).ToList();
                
                        // ✅ Cập nhật loại khách hàng TRƯỚC khi lưu hóa đơn
                        CapNhatLoaiKhachHang(currentCustomer, db, chiTietHoaDon);
                        db.SaveChanges(); // ✅ Lưu thay đổi khách hàng trước
                    }
                }

                // Tạo mới hóa đơn
                var hoaDon = new HoaDon
                {
                    NgayLapHoaDon = DateTime.Now,
                    MaKhachHang = SelectedCustomer?.MaKhachHang,
                    MaNhanVien = CurrentUser.UserId,
                    TongTien = SubTotal, // <-- ĐÚNG: tổng tiền trước giảm giá
                    MaKhuyenMai = SelectedPromotion?.MaKhuyenMai,
                    TrangThai = "Đã thanh toán",
                    GhiChu = $"Hóa đơn bán hàng ngày {DateTime.Now:dd/MM/yyyy HH:mm}",
                    IsDeleted = false,
                    KhachDua = CustomerPay
                };

                db.HoaDons.Add(hoaDon);
                db.SaveChanges();

                // Lưu chi tiết hóa đơn cho sản phẩm (trừ kho theo FIFO)
                foreach (var item in Cart.Where(i => !i.IsService))
                {
                    if (item.MaSanPham.HasValue)
                    {
                        var chiTietNhapKhos = db.ChiTietNhapKhos
                            .Where(ct => ct.MaSanPham == item.MaSanPham && (ct.IsDeleted == false || ct.IsDeleted == null))
                            .OrderBy(ct => ct.MaNhapKho)
                            .ToList();

                        int soLuongConLai = 0;
                        foreach (var ct in chiTietNhapKhos)
                        {
                            int soLuongDaBan = db.ChiTietHoaDons
                                .Where(cthd => cthd.MaChiTietNhapKho == ct.MaChiTietNhapKho && (cthd.IsDeleted == false || cthd.IsDeleted == null))
                                .Sum(cthd => cthd.SoLuong);
                            int conLaiTrongLo = ct.SoLuong - soLuongDaBan;
                            soLuongConLai += conLaiTrongLo > 0 ? conLaiTrongLo : 0;
                        }
                        if (soLuongConLai < item.Quantity)
                            throw new Exception($"Sản phẩm '{item.Name}' không đủ số lượng trong kho (Còn {soLuongConLai}, cần {item.Quantity})");

                        int soLuongCanGiam = item.Quantity;
                        foreach (var chiTietNhapKho in chiTietNhapKhos)
                        {
                            int soLuongDaBan = db.ChiTietHoaDons
                                .Where(cthd => cthd.MaChiTietNhapKho == chiTietNhapKho.MaChiTietNhapKho && (cthd.IsDeleted == false || cthd.IsDeleted == null))
                                .Sum(cthd => cthd.SoLuong);
                            int conLaiTrongLo = chiTietNhapKho.SoLuong - soLuongDaBan;
                            if (conLaiTrongLo <= 0) continue;
                            int soLuongTruTuLo = Math.Min(conLaiTrongLo, soLuongCanGiam);

                            var chiTiet = new ChiTietHoaDon
                            {
                                MaHoaDon = hoaDon.MaHoaDon,
                                MaSanPham = item.MaSanPham.Value,
                                MaChiTietNhapKho = chiTietNhapKho.MaChiTietNhapKho,
                                SoLuong = soLuongTruTuLo,
                                GiaBan = chiTietNhapKho.GiaBan,
                                ThanhTien = chiTietNhapKho.GiaBan * soLuongTruTuLo,
                                IsDeleted = false
                            };
                            db.ChiTietHoaDons.Add(chiTiet);

                            var khoItem = db.Khos
                                .FirstOrDefault(k => k.MaSanPham == item.MaSanPham && (k.IsDeleted == null || k.IsDeleted == false));
                            if (khoItem != null)
                                khoItem.TonKho -= soLuongTruTuLo;

                            soLuongCanGiam -= soLuongTruTuLo;
                            if (soLuongCanGiam <= 0) break;
                        }
                    }
                }

                // Lưu chi tiết hóa đơn cho dịch vụ
                foreach (var item in Cart.Where(i => i.IsService))
                {
                    if (item.MaDichVu.HasValue)
                    {
                        var chiTietDichVu = new ChiTietHoaDon_DichVu
                        {
                            MaHoaDon = hoaDon.MaHoaDon,
                            MaDichVu = item.MaDichVu.Value,
                            SoLuong = item.Quantity,
                            DonGia = item.Price,
                            IsDeleted = false
                        };
                        db.ChiTietHoaDon_DichVus.Add(chiTietDichVu);
                    }
                }

                db.SaveChanges();
                transaction.Commit();
                return hoaDon.MaHoaDon;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Hiển thị form xem trước hóa đơn đã tạo (dùng sau khi tạo hóa đơn thành công).
        /// </summary>
        private void HienThiXemTruocHoaDon(int maHoaDon)
        {
            using var db = new QuanLiLinhKienContext();
            try
            {
                var hoaDon = db.HoaDons
                    .Include(h => h.MaKhachHangNavigation)
                    .ThenInclude(kh => kh.MaLoaiKhachHangNavigation) // ✅ THÊM DÒNG NÀY
                    .FirstOrDefault(h => h.MaHoaDon == maHoaDon);
                    
                if (hoaDon == null)
                {
                    MessageBox.Show($"Không tìm thấy hóa đơn với mã {maHoaDon}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Lấy chi tiết sản phẩm trong hóa đơn
                var chiTietSanPham = db.ChiTietHoaDons
                    .Where(c => c.MaHoaDon == maHoaDon)
                    .ToList()
                    .Select(c =>
                    {
                        var tenSanPham = db.SanPhams.FirstOrDefault(sp => sp.MaSanPham == c.MaSanPham)?.TenSanPham ?? "";
                        return new ChiTietHoaDonVM
                        {
                            MaSanPham = c.MaSanPham,
                            Ten = tenSanPham,
                            SoLuong = c.SoLuong,
                            DonGia = c.GiaBan,
                            ThanhTien = c.ThanhTien != 0 ? c.ThanhTien : (c.GiaBan * c.SoLuong),
                            IsService = false
                        };
                    }).ToList();

                // Lấy chi tiết dịch vụ trong hóa đơn
                var chiTietDichVu = db.ChiTietHoaDon_DichVus
                    .Where(c => c.MaHoaDon == maHoaDon)
                    .ToList()
                    .Select(c =>
                    {
                        var tenDichVu = db.DichVus.FirstOrDefault(dv => dv.MaDichVu == c.MaDichVu)?.TenDichVu ?? "";
                        return new ChiTietHoaDonVM
                        {
                            MaDichVu = c.MaDichVu,
                            Ten = tenDichVu,
                            SoLuong = c.SoLuong,
                            DonGia = c.DonGia,
                            ThanhTien = c.DonGia * c.SoLuong,
                            IsService = true
                        };
                    }).ToList();

                var danhSachChiTiet = new List<ChiTietHoaDonVM>();
                danhSachChiTiet.AddRange(chiTietSanPham);
                danhSachChiTiet.AddRange(chiTietDichVu);

                if (danhSachChiTiet.Count == 0)
                {
                    MessageBox.Show("Hóa đơn không có chi tiết nào!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                // ✅ SỬA: Xác định tên khách hàng và loại khách hàng
                string tenKhachHang;
                string sdtKhachHang = "";
        
                if (hoaDon.MaKhachHang.HasValue && hoaDon.MaKhachHangNavigation != null)
                {
                    tenKhachHang = hoaDon.MaKhachHangNavigation.HoTenKhachHang ?? _tenLoaiKhachLe;
                    sdtKhachHang = hoaDon.MaKhachHangNavigation.SoDienThoai ?? "";
                }
                else
                {
                    // ✅ SỬA: Nếu không có khách hàng trong DB, lấy từ ViewModel hiện tại
                    tenKhachHang = string.IsNullOrEmpty(FoundCustomerName) ? _tenLoaiKhachLe : FoundCustomerName;
                    sdtKhachHang = PhoneInput ?? "";
                }

                // Tạo ViewModel cho form xem trước hóa đơn
                var vm = new XemTruocHoaDonViewModel
                {
                    MaHoaDon = maHoaDon,
                    ChiTietHoaDon = danhSachChiTiet,
                    TenKhachHang = tenKhachHang, 
                    SdtKhachHang = sdtKhachHang,  
                    NgayLap = hoaDon.NgayLapHoaDon,
                    NguoiLap = GetInvoiceCreatorName(maHoaDon),
                    TongTien = hoaDon.TongTien ?? 0,  
                    KhuyenMai = DiscountAmount,       
                    KhachDua = CustomerPay,
                    TienThoiLai = Change,
                    MaKhachHang = hoaDon.MaKhachHang,
                    MaNhanVien = hoaDon.MaNhanVien,
                    MaKhuyenMai = hoaDon.MaKhuyenMai
                };

                // Hiển thị cửa sổ xem trước hóa đơn
                var win = new XemTruocHoaDon { DataContext = vm };
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi hiển thị hóa đơn: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Reset giỏ hàng và các trường liên quan sau khi thanh toán thành công.
        /// </summary>
        private void ResetGioHangSauThanhToan()
        {
            Cart.Clear();
            CustomerPay = 0;
            SelectedPromotion = null;
            SelectedCustomer = null;
            PhoneInput = "";
            FoundCustomerName = "";
            FoundCustomerType = _tenLoaiKhachLe;

            OnPropertyChanged(nameof(PhoneInput));
            OnPropertyChanged(nameof(FoundCustomerName));
            OnPropertyChanged(nameof(FoundCustomerType));
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(DiscountAmount));
            OnPropertyChanged(nameof(TotalAfterDiscount));
            OnPropertyChanged(nameof(Change));
        }

        /// <summary>
        /// Xác nhận tạo hóa đơn (gọi CreateInvoice).
        /// </summary>
        private void ConfirmInvoice()
        {
            CreateInvoice();
        }

        /// <summary>
        /// Xem trước hóa đơn trước khi tạo (dùng để kiểm tra lại thông tin trước khi thanh toán).
        /// </summary>
        private void OpenPreviewInvoice()
        {
            if (Cart.Count == 0)
            {
                MessageBox.Show("Giỏ hàng trống!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (CustomerPay <= 0)
            {
                MessageBox.Show("Vui lòng nhập số tiền khách đưa!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (CustomerPay < TotalAfterDiscount)
            {
                MessageBox.Show("Tiền khách đưa chưa đủ!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ✅ DEBUG: Kiểm tra số lượng items trong Cart
            System.Diagnostics.Debug.WriteLine($"Cart count: {Cart.Count}");
            foreach (var item in Cart)
            {
                System.Diagnostics.Debug.WriteLine($"Cart item: {item.Name}, Qty: {item.Quantity}, Price: {item.Price}");
            }

            // ✅ CHUYỂN ĐỔI TẤT CẢ ITEMS TỪ CART
            var chiTietHoaDonList = Cart.Select(x => new ChiTietHoaDonVM
            {
                MaSanPham = x.MaSanPham,
                MaDichVu = x.MaDichVu,
                Ten = x.Name,
                SoLuong = x.Quantity,
                DonGia = x.Price,
                ThanhTien = x.Total,
                IsService = x.IsService
            }).ToList();

            // ✅ DEBUG: Kiểm tra số lượng items đã chuyển đổi
            System.Diagnostics.Debug.WriteLine($"ChiTietHoaDon count: {chiTietHoaDonList.Count}");

            var vm = new XemTruocHoaDonViewModel
            {
                MaHoaDon = null,
                ChiTietHoaDon = chiTietHoaDonList, // ✅ ĐẢM BẢO TRUYỀN ĐÚNG DANH SÁCH
                TenKhachHang = string.IsNullOrEmpty(FoundCustomerName) ? _tenLoaiKhachLe : FoundCustomerName,
                NgayLap = DateTime.Now,
                NguoiLap = CurrentUserName,
                TongTien = SubTotal,
                KhuyenMai = DiscountAmount,
                KhachDua = CustomerPay,
                TienThoiLai = Change,
                MaKhachHang = SelectedCustomer?.MaKhachHang,
                MaNhanVien = CurrentUser.UserId,
                MaKhuyenMai = SelectedPromotion?.MaKhuyenMai,
                SdtKhachHang = SelectedCustomer?.SoDienThoai ?? "",
                OnInvoiceExported = null
            };

            // ✅ DEBUG: Kiểm tra ViewModel
            System.Diagnostics.Debug.WriteLine($"ViewModel ChiTietHoaDon count: {vm.ChiTietHoaDon?.Count}");

            // ✅ TẠO CỬA SỔ MỚI VỚI DATACONTEXT RIÊNG
            var win = new XemTruocHoaDon();
            win.DataContext = vm; // ✅ SET DATACONTEXT TRỰC TIẾP
            win.ShowDialog();
        }

        #endregion

        #region Customer Lookup & Update

        /// <summary>
        /// Tìm kiếm khách hàng theo số điện thoại, cập nhật UI và lọc khuyến mãi phù hợp.
        /// </summary>
        private void LookupCustomerByPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone) || phone.Length < 8)
            {
                FoundCustomerName = "";
                FoundCustomerType = _tenLoaiKhachLe;
                SelectedCustomer = null;
                FilterPromotionsByCustomerType();
                return;
            }

            using (var db = new QuanLiLinhKienContext())
            {
                var customer = db.KhachHangs
                    .Include(kh => kh.MaLoaiKhachHangNavigation)
                    .FirstOrDefault(kh => kh.SoDienThoai == phone &&
                                         (kh.IsDeleted == null || kh.IsDeleted == false));

                if (customer != null)
                {
                    FoundCustomerName = customer.HoTenKhachHang ?? "";
                    FoundCustomerType = customer.MaLoaiKhachHangNavigation?.TenLoaiKhachHang ?? _tenLoaiKhachLe;

                    var existingCustomer = Customers.FirstOrDefault(c => c.MaKhachHang == customer.MaKhachHang);
                    if (existingCustomer != null)
                    {
                        existingCustomer.MaLoaiKhachHang = customer.MaLoaiKhachHang;
                        existingCustomer.MaLoaiKhachHangNavigation = customer.MaLoaiKhachHangNavigation;
                        SelectedCustomer = existingCustomer;
                    }
                    else
                    {
                        SelectedCustomer = customer;
                    }
                }
                else
                {
                    FoundCustomerName = "";
                    FoundCustomerType = _tenLoaiKhachLe;
                    SelectedCustomer = null;
                }
            }
            FilterPromotionsByCustomerType();
        }

        /// <summary>
        /// Cập nhật loại khách hàng - CHỈ DỰA TRÊN DOANH SỐ
        /// </summary>
        private void CapNhatLoaiKhachHang(KhachHang khach, QuanLiLinhKienContext db, List<CustomModels.ChiTietHoaDonVM> chiTietHoaDon)
        {
            if (khach == null) return;

            // Tính tổng doanh số của khách hàng (bao gồm đơn hàng hiện tại)
            decimal tongDoanhSo = db.HoaDons
                .Where(h => h.MaKhachHang == khach.MaKhachHang && (h.IsDeleted == null || h.IsDeleted == false))
                .Sum(h => h.TongTien ?? 0);

            decimal giaTriHienTai = chiTietHoaDon.Sum(x => x.ThanhTien ?? 0);
            tongDoanhSo += giaTriHienTai;

            // Cập nhật số lần mua (chỉ để thống kê, không dùng để phân loại)
            khach.SoLanMua = (khach.SoLanMua ?? 0) + 1;

            // ✅ LOGIC PHÂN LOẠI MỚI: CHỈ DỰA TRÊN DOANH SỐ
            int? oldLoaiKhachHang = khach.MaLoaiKhachHang;

            if (tongDoanhSo >= 100000000) // >= 100 triệu
            {
                var loaiSi = db.LoaiKhachHangs
                    .AsNoTracking()
                    .FirstOrDefault(l => l.TenLoaiKhachHang != null && l.TenLoaiKhachHang.ToLower().Contains("sỉ"));
                if (loaiSi != null)
                    khach.MaLoaiKhachHang = loaiSi.MaLoaiKhachHang;
            }
            else if (tongDoanhSo >= 50000000) // >= 50 triệu
            {
                var loaiVip = db.LoaiKhachHangs
                    .AsNoTracking()
                    .FirstOrDefault(l => l.TenLoaiKhachHang != null && l.TenLoaiKhachHang.ToLower().Contains("vip"));
                if (loaiVip != null)
                    khach.MaLoaiKhachHang = loaiVip.MaLoaiKhachHang;
            }
            else if (tongDoanhSo >= 10000000) // >= 10 triệu
            {
                var loaiThanThiet = db.LoaiKhachHangs
                    .AsNoTracking()
                    .FirstOrDefault(l => l.TenLoaiKhachHang != null && l.TenLoaiKhachHang.ToLower().Contains("thân thiết"));
                if (loaiThanThiet != null)
                    khach.MaLoaiKhachHang = loaiThanThiet.MaLoaiKhachHang;
            }
            else // < 10 triệu
            {
                var loaiMoi = db.LoaiKhachHangs
                    .AsNoTracking()
                    .FirstOrDefault(l => l.TenLoaiKhachHang != null && l.TenLoaiKhachHang.ToLower().Contains("mới"));
                if (loaiMoi != null)
                    khach.MaLoaiKhachHang = loaiMoi.MaLoaiKhachHang;
            }

            // ✅ THÊM: Cập nhật lại thông tin trong ViewModel nếu loại khách hàng thay đổi
            if (oldLoaiKhachHang != khach.MaLoaiKhachHang)
            {
                var newLoaiKhachHang = db.LoaiKhachHangs
                    .FirstOrDefault(l => l.MaLoaiKhachHang == khach.MaLoaiKhachHang);
                if (newLoaiKhachHang != null)
                {
                    FoundCustomerType = newLoaiKhachHang.TenLoaiKhachHang ?? _tenLoaiKhachLe;
                    khach.MaLoaiKhachHangNavigation = newLoaiKhachHang;
                }
            }
        }
        #endregion

        #region Messenger Receive Implementations

        // Nhận message khi có thay đổi về sản phẩm, dịch vụ, khách hàng, khuyến mãi để reload dữ liệu
        public void Receive(ProductChangedMessage message)
        {
            LoadProducts();
        }

        public void Receive(ServiceChangedMessage message)
        {
            LoadServices();
        }

        public void Receive(CustomerChangedMessage message)
        {
            LoadCustomers();
        }

        public void Receive(PromotionChangedMessage message)
        {
            LoadPromotions();
            FilterPromotionsByCustomerType();
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Lấy tên nhân viên lập hóa đơn dựa vào mã hóa đơn.
        /// </summary>
        public string GetInvoiceCreatorName(int maHoaDon)
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var hoaDon = db.HoaDons
                    .Include(hd => hd.MaNhanVienNavigation)
                    .FirstOrDefault(hd => hd.MaHoaDon == maHoaDon);

                return hoaDon?.MaNhanVienNavigation?.HoTenNhanVien ?? "";
            }
        }

        #endregion
    }
}
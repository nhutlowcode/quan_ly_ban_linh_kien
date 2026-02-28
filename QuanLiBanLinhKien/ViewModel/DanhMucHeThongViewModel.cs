using QuanLiBanLinhKien.Models;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel quản lý danh mục hệ thống: Loại sản phẩm và Đơn vị tính.
    /// Hỗ trợ thêm, sửa, xóa, làm mới, kiểm tra trùng lặp và validate dữ liệu.
    /// </summary>
    public class DanhMucHeThongViewModel : BaseViewModel, IDataErrorInfo
    {
        #region Fields (Biến thành viên lưu trạng thái)

        // Lưu loại sản phẩm đang được chọn trên giao diện
        private LoaiSanPham _selectedLoaiSanPham;
        // Lưu tên loại sản phẩm khi nhập/thay đổi
        private string _tenLoaiSanPham;
        // Lưu mô tả loại sản phẩm khi nhập/thay đổi
        private string _moTa;

        // Lưu đơn vị tính đang được chọn trên giao diện
        private DonViTinh _selectedUnit;
        // Lưu tên đơn vị tính khi nhập/thay đổi
        private string _tenDonVi;

        #endregion

        #region Properties (Thuộc tính cho binding UI)

        // Danh sách loại sản phẩm hiển thị trên giao diện
        public ObservableCollection<LoaiSanPham> DanhSachLoaiSanPham { get; set; }

        // Loại sản phẩm được chọn trên giao diện (khi click vào 1 dòng)
        public LoaiSanPham SelectedLoaiSanPham
        {
            get => _selectedLoaiSanPham;
            set
            {
                _selectedLoaiSanPham = value;
                OnPropertyChanged();
                // Khi chọn 1 loại sản phẩm, tự động đổ dữ liệu vào ô nhập
                if (value != null)
                {
                    TenLoaiSanPham = value.TenLoaiSanPham;
                    MoTa = value.MoTa;
                }
                else
                {
                    TenLoaiSanPham = string.Empty;
                    MoTa = string.Empty;
                }
            }
        }

        // Tên loại sản phẩm nhập trên giao diện (dùng cho thêm/sửa)
        public string TenLoaiSanPham
        {
            get => _tenLoaiSanPham;
            set { _tenLoaiSanPham = value; OnPropertyChanged(); }
        }

        // Mô tả loại sản phẩm nhập trên giao diện (dùng cho thêm/sửa)
        public string MoTa
        {
            get => _moTa;
            set { _moTa = value; OnPropertyChanged(); }
        }

        // Danh sách đơn vị tính hiển thị trên giao diện
        public ObservableCollection<DonViTinh> UnitList { get; set; }

        // Đơn vị tính được chọn trên giao diện (khi click vào 1 dòng)
        public DonViTinh SelectedUnit
        {
            get => _selectedUnit;
            set
            {
                _selectedUnit = value;
                OnPropertyChanged();
                // Khi chọn 1 đơn vị tính, tự động đổ dữ liệu vào ô nhập
                if (value != null)
                {
                    TenDonVi = value.TenDonVi;
                }
                else
                {
                    TenDonVi = string.Empty;
                }
            }
        }

        // Tên đơn vị tính nhập trên giao diện (dùng cho thêm/sửa)
        public string TenDonVi
        {
            get => _tenDonVi;
            set { _tenDonVi = value; OnPropertyChanged(); }
        }

        #endregion

        #region Commands (Lệnh thao tác cho UI)

        // Các lệnh thao tác với loại sản phẩm
        public ICommand AddLoaiSanPhamCommand { get; }      // Thêm mới loại sản phẩm
        public ICommand EditLoaiSanPhamCommand { get; }     // Sửa loại sản phẩm
        public ICommand DeleteLoaiSanPhamCommand { get; }   // Xóa loại sản phẩm
        public ICommand RestarLoaiSanPhamCommand { get; }   // Làm mới form loại sản phẩm

        // Các lệnh thao tác với đơn vị tính
        public ICommand AddCommand { get; }                 // Thêm mới đơn vị tính
        public ICommand EditCommand { get; }                // Sửa đơn vị tính
        public ICommand DeleteCommand { get; }              // Xóa đơn vị tính
        public ICommand RestarDonViCommand { get; }         // Làm mới form đơn vị tính

        #endregion

        #region Constructor (Khởi tạo ViewModel, load dữ liệu, khởi tạo command)

        /// <summary>
        /// Hàm khởi tạo: nạp dữ liệu ban đầu và gán các command cho các nút trên giao diện.
        /// </summary>
        public DanhMucHeThongViewModel()
        {
            // Khởi tạo danh sách và nạp dữ liệu loại sản phẩm
            DanhSachLoaiSanPham = new ObservableCollection<LoaiSanPham>();
            LoadLoaiSanPham();

            // Khởi tạo danh sách và nạp dữ liệu đơn vị tính
            UnitList = new ObservableCollection<DonViTinh>();
            LoadDonVi();

            // Gán các command cho loại sản phẩm
            AddLoaiSanPhamCommand = new RelayCommand<object>(AddLoaiSanPham, CanAddLoaiSanPham);
            EditLoaiSanPhamCommand = new RelayCommand<object>(EditLoaiSanPham, CanEditLoaiSanPham);
            DeleteLoaiSanPhamCommand = new RelayCommand<object>(DeleteLoaiSanPham, CanDeleteLoaiSanPham);
            RestarLoaiSanPhamCommand = new RelayCommand<object>(RestarLoaiSanPham);

            // Gán các command cho đơn vị tính
            AddCommand = new RelayCommand<object>(AddDonVi, CanAddDonVi);
            EditCommand = new RelayCommand<object>(EditDonVi, CanEditDonVi);
            DeleteCommand = new RelayCommand<object>(DeleteDonVi, CanDeleteDonVi);
            RestarDonViCommand = new RelayCommand<object>(RestarDonVi);
        }

        #endregion

        #region Data Loading Methods (Nạp dữ liệu từ DB)

        /// <summary>
        /// Nạp danh sách loại sản phẩm từ database (chỉ lấy những loại chưa bị xóa).
        /// </summary>
        private void LoadLoaiSanPham()
        {
            DanhSachLoaiSanPham.Clear();
            var list = DataProvider.Ins.Db.LoaiSanPhams
                .Where(x => x.IsDeleted == false || x.IsDeleted == null)
                .ToList();
            foreach (var item in list)
                DanhSachLoaiSanPham.Add(item);
        }

        /// <summary>
        /// Nạp danh sách đơn vị tính từ database (chỉ lấy những đơn vị chưa bị xóa).
        /// </summary>
        private void LoadDonVi()
        {
            UnitList.Clear();
            var list = DataProvider.Ins.Db.DonViTinhs
                .Where(x => x.IsDeleted == false || x.IsDeleted == null)
                .ToList();
            foreach (var item in list)
                UnitList.Add(item);
        }

        #endregion

        #region Command CanExecute Methods (Điều kiện cho phép thực hiện lệnh)

        /// <summary>
        /// Kiểm tra điều kiện cho phép thêm loại sản phẩm mới:
        /// - Không được chọn loại sản phẩm nào (chỉ thêm khi không sửa)
        /// - Tên loại sản phẩm không được để trống
        /// - Không trùng tên với loại sản phẩm đã có
        /// </summary>
        private bool CanAddLoaiSanPham(object obj)
        {
            if (SelectedLoaiSanPham != null)
                return false;
            if (string.IsNullOrWhiteSpace(TenLoaiSanPham))
                return false;
            var tenMoi = TenLoaiSanPham.Trim().ToLower();
            bool isDuplicate = DataProvider.Ins.Db.LoaiSanPhams
                .Any(x =>
                    (x.IsDeleted == false || x.IsDeleted == null)
                    && x.TenLoaiSanPham.Trim().ToLower() == tenMoi
                );
            if (isDuplicate)
                return false;
            return true;
        }

        /// <summary>
        /// Kiểm tra điều kiện cho phép thêm đơn vị tính mới:
        /// - Không được chọn đơn vị nào (chỉ thêm khi không sửa)
        /// - Tên đơn vị không được để trống
        /// - Không trùng tên với đơn vị đã có
        /// </summary>
        private bool CanAddDonVi(object obj)
        {
            if (SelectedUnit != null)
                return false;
            if (string.IsNullOrWhiteSpace(TenDonVi))
                return false;
            var tenMoi = TenDonVi.Trim().ToLower();
            bool isDuplicate = DataProvider.Ins.Db.DonViTinhs
                .Any(x => (x.IsDeleted == false || x.IsDeleted == null)
                    && x.TenDonVi.Trim().ToLower() == tenMoi);
            if (isDuplicate)
                return false;
            return true;
        }

        /// <summary>
        /// Cho phép sửa loại sản phẩm khi đã chọn và tên không rỗng.
        /// </summary>
        private bool CanEditLoaiSanPham(object obj)
        {
            return SelectedLoaiSanPham != null && !string.IsNullOrWhiteSpace(TenLoaiSanPham);
        }

        /// <summary>
        /// Cho phép sửa đơn vị tính khi đã chọn và tên không rỗng.
        /// </summary>
        private bool CanEditDonVi(object obj)
        {
            return SelectedUnit != null && !string.IsNullOrWhiteSpace(TenDonVi);
        }

        /// <summary>
        /// Cho phép xóa loại sản phẩm khi đã chọn.
        /// </summary>
        private bool CanDeleteLoaiSanPham(object obj)
        {
            return SelectedLoaiSanPham != null;
        }

        /// <summary>
        /// Cho phép xóa đơn vị tính khi đã chọn.
        /// </summary>
        private bool CanDeleteDonVi(object obj)
        {
            return SelectedUnit != null;
        }

        #endregion

        #region Command Execute Methods (Thực thi lệnh khi người dùng thao tác)

        /// <summary>
        /// Thêm loại sản phẩm mới vào database.
        /// Sau khi thêm, gửi thông báo cập nhật, nạp lại danh sách và làm mới form.
        /// </summary>
        private void AddLoaiSanPham(object obj)
        {
            var loai = new LoaiSanPham
            {
                TenLoaiSanPham = TenLoaiSanPham.Trim(),
                MoTa = MoTa,
                IsDeleted = false
            };
            DataProvider.Ins.Db.LoaiSanPhams.Add(loai);
            DataProvider.Ins.Db.SaveChanges();
            WeakReferenceMessenger.Default.Send(new DanhMucChangedMessage("LoaiSanPham"));
            LoadLoaiSanPham();
            RestarLoaiSanPham(null);
        }

        /// <summary>
        /// Thêm đơn vị tính mới vào database.
        /// Sau khi thêm, gửi thông báo cập nhật, nạp lại danh sách và làm mới form.
        /// </summary>
        private void AddDonVi(object obj)
        {
            var donVi = new DonViTinh
            {
                TenDonVi = TenDonVi.Trim(),
                IsDeleted = false
            };
            DataProvider.Ins.Db.DonViTinhs.Add(donVi);
            DataProvider.Ins.Db.SaveChanges();
            WeakReferenceMessenger.Default.Send(new DanhMucChangedMessage("DonViTinh"));
            LoadDonVi();
            RestarDonVi(null);
        }

        /// <summary>
        /// Sửa thông tin loại sản phẩm đã chọn.
        /// Sau khi sửa, gửi thông báo cập nhật, nạp lại danh sách và giữ lại dòng đang chọn.
        /// </summary>
        private void EditLoaiSanPham(object obj)
        {
            if (SelectedLoaiSanPham == null) return;
            var loai = DataProvider.Ins.Db.LoaiSanPhams.FirstOrDefault(x => x.MaLoaiSanPham == SelectedLoaiSanPham.MaLoaiSanPham);
            if (loai != null)
            {
                loai.TenLoaiSanPham = TenLoaiSanPham.Trim();
                loai.MoTa = MoTa;
                DataProvider.Ins.Db.SaveChanges();
                WeakReferenceMessenger.Default.Send(new DanhMucChangedMessage("LoaiSanPham"));
                LoadLoaiSanPham();
                SelectedLoaiSanPham = DanhSachLoaiSanPham.FirstOrDefault(x => x.MaLoaiSanPham == loai.MaLoaiSanPham);
            }
        }

        /// <summary>
        /// Sửa thông tin đơn vị tính đã chọn.
        /// Sau khi sửa, gửi thông báo cập nhật, nạp lại danh sách và giữ lại dòng đang chọn.
        /// </summary>
        private void EditDonVi(object obj)
        {
            if (SelectedUnit == null) return;
            var donVi = DataProvider.Ins.Db.DonViTinhs.FirstOrDefault(x => x.MaDonVi == SelectedUnit.MaDonVi);
            if (donVi != null)
            {
                donVi.TenDonVi = TenDonVi.Trim();
                DataProvider.Ins.Db.SaveChanges();
                WeakReferenceMessenger.Default.Send(new DanhMucChangedMessage("DonViTinh"));
                LoadDonVi();
                SelectedUnit = UnitList.FirstOrDefault(x => x.MaDonVi == donVi.MaDonVi);
            }
        }

        /// <summary>
        /// Xóa mềm loại sản phẩm đã chọn (không xóa khỏi DB mà chỉ đánh dấu IsDeleted = true).
        /// Sau khi xóa, gửi thông báo cập nhật, nạp lại danh sách và làm mới form.
        /// </summary>
        private void DeleteLoaiSanPham(object obj)
        {
            if (SelectedLoaiSanPham == null) return;
            var loai = DataProvider.Ins.Db.LoaiSanPhams.FirstOrDefault(x => x.MaLoaiSanPham == SelectedLoaiSanPham.MaLoaiSanPham);
            if (loai != null)
            {
                loai.IsDeleted = true;
                DataProvider.Ins.Db.SaveChanges();
                WeakReferenceMessenger.Default.Send(new DanhMucChangedMessage("LoaiSanPham"));
                LoadLoaiSanPham();
                RestarLoaiSanPham(null);
            }
        }

        /// <summary>
        /// Xóa mềm đơn vị tính đã chọn (không xóa khỏi DB mà chỉ đánh dấu IsDeleted = true).
        /// Sau khi xóa, gửi thông báo cập nhật, nạp lại danh sách và làm mới form.
        /// </summary>
        private void DeleteDonVi(object obj)
        {
            if (SelectedUnit == null) return;
            var donVi = DataProvider.Ins.Db.DonViTinhs.FirstOrDefault(x => x.MaDonVi == SelectedUnit.MaDonVi);
            if (donVi != null)
            {
                donVi.IsDeleted = true;
                DataProvider.Ins.Db.SaveChanges();
                WeakReferenceMessenger.Default.Send(new DanhMucChangedMessage("DonViTinh"));
                LoadDonVi();
                RestarDonVi(null);
            }
        }

        /// <summary>
        /// Làm mới form loại sản phẩm: bỏ chọn và xóa dữ liệu nhập.
        /// </summary>
        private void RestarLoaiSanPham(object obj)
        {
            SelectedLoaiSanPham = null;
        }

        /// <summary>
        /// Làm mới form đơn vị tính: bỏ chọn và xóa dữ liệu nhập.
        /// </summary>
        private void RestarDonVi(object obj)
        {
            SelectedUnit = null;
        }

        #endregion

        #region Validation (Kiểm tra trùng lặp khi nhập liệu)

        // Không sử dụng thuộc tính Error
        public string Error => null;

        /// <summary>
        /// Kiểm tra trùng tên loại sản phẩm và đơn vị tính khi nhập liệu.
        /// Nếu trùng sẽ trả về chuỗi báo lỗi để hiển thị trên giao diện.
        /// </summary>
        public string this[string columnName]
        {
            get
            {
                if (columnName == nameof(TenLoaiSanPham))
                {
                    var tenMoi = TenLoaiSanPham?.Trim().ToLower();
                    if (!string.IsNullOrWhiteSpace(tenMoi))
                    {
                        bool isDuplicate = DataProvider.Ins.Db.LoaiSanPhams
                            .Any(x =>
                                (x.IsDeleted == false || x.IsDeleted == null)
                                && x.TenLoaiSanPham.Trim().ToLower() == tenMoi
                                && (SelectedLoaiSanPham == null || x.MaLoaiSanPham != SelectedLoaiSanPham.MaLoaiSanPham)
                            );
                        if (isDuplicate)
                            return "Tên loại sản phẩm đã tồn tại";
                    }
                }

                if (columnName == nameof(TenDonVi))
                {
                    var tenMoi = TenDonVi?.Trim().ToLower();
                    if (!string.IsNullOrWhiteSpace(tenMoi))
                    {
                        bool isDuplicate = DataProvider.Ins.Db.DonViTinhs
                            .Any(x =>
                                (x.IsDeleted == false || x.IsDeleted == null)
                                && x.TenDonVi.Trim().ToLower() == tenMoi
                                && (SelectedUnit == null || x.MaDonVi != SelectedUnit.MaDonVi)
                            );
                        if (isDuplicate)
                            return "Tên đơn vị đã tồn tại";
                    }
                }
                return null;
            }
        }

        #endregion
    }
}
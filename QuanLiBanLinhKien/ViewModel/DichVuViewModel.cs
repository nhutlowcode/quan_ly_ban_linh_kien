using QuanLiBanLinhKien.Models;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// Lớp hiển thị thông tin dịch vụ cho UI (không liên kết trực tiếp với entity DB).
    /// </summary>
    public class DichVuDisplay
    {
        public int MaDichVu { get; set; }
        public string TenDichVu { get; set; } = string.Empty;
        public string LoaiDichVu { get; set; } = string.Empty;
        public decimal? DonGia { get; set; }
        public string MoTa { get; set; } = string.Empty;
    }

    /// <summary>
    /// Lớp hiển thị thông tin loại dịch vụ cho UI.
    /// </summary>
    public class LoaiDichVuDisplay
    {
        public int MaLoaiDichVu { get; set; }
        public string TenLoaiDichVu { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
    }

    /// <summary>
    /// ViewModel quản lý nghiệp vụ dịch vụ và loại dịch vụ.
    /// Hỗ trợ các thao tác CRUD, binding dữ liệu, validation, và command cho UI.
    /// </summary>
    public class DichVuViewModel : BaseViewModel, IDataErrorInfo
    {
        #region Fields & Properties

        // =========================
        // Dữ liệu dịch vụ
        // =========================

        // Danh sách dịch vụ hiển thị trên UI
        private ObservableCollection<DichVuDisplay> _danhSachDichVu;
        public ObservableCollection<DichVuDisplay> DanhSachDichVu
        {
            get => _danhSachDichVu;
            set { _danhSachDichVu = value; OnPropertyChanged(); }
        }

        // Dịch vụ được chọn trên UI
        private DichVuDisplay _selectedDichVu;
        public DichVuDisplay SelectedDichVu
        {
            get => _selectedDichVu;
            set
            {
                _selectedDichVu = value;
                OnPropertyChanged();
                SyncDichVuSelection();
            }
        }

        // Các trường nhập liệu cho dịch vụ
        private string _tenDichVu;
        public string TenDichVu
        {
            get => _tenDichVu;
            set { _tenDichVu = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsDuplicateTenDichVu)); }
        }

        private string _donGia;
        public string DonGia
        {
            get => _donGia;
            set { _donGia = value; OnPropertyChanged(); }
        }

        private string _moTa;
        public string MoTa
        {
            get => _moTa;
            set { _moTa = value; OnPropertyChanged(); }
        }

        // Loại dịch vụ được chọn khi thêm/sửa dịch vụ
        private LoaiDichVuDisplay _selectedLoaiDichVu;
        public LoaiDichVuDisplay SelectedLoaiDichVu
        {
            get => _selectedLoaiDichVu;
            set
            {
                _selectedLoaiDichVu = value;
                OnPropertyChanged();
                if (_selectedLoaiDichVu != null)
                {
                    LoaiDichVu = _selectedLoaiDichVu.TenLoaiDichVu;
                }
            }
        }

        // Tên loại dịch vụ (dùng cho binding)
        private string _loaiDichVu;
        public string LoaiDichVu
        {
            get => _loaiDichVu;
            set { _loaiDichVu = value; OnPropertyChanged(); }
        }

        // =========================
        // Dữ liệu loại dịch vụ
        // =========================

        // Danh sách loại dịch vụ hiển thị trên UI
        private ObservableCollection<LoaiDichVuDisplay> _danhSachLoaiDichVu;
        public ObservableCollection<LoaiDichVuDisplay> DanhSachLoaiDichVu
        {
            get => _danhSachLoaiDichVu;
            set { _danhSachLoaiDichVu = value; OnPropertyChanged(); }
        }

        // Loại dịch vụ được chọn trên UI (dùng cho sửa/xóa)
        private LoaiDichVuDisplay _selectedLoaiDichVuList;
        public LoaiDichVuDisplay SelectedLoaiDichVuList
        {
            get => _selectedLoaiDichVuList;
            set
            {
                _selectedLoaiDichVuList = value;
                OnPropertyChanged();
                SyncLoaiDichVuSelection();
            }
        }

        // Các trường nhập liệu cho loại dịch vụ
        private string _tenLoaiDichVu;
        public string TenLoaiDichVu
        {
            get => _tenLoaiDichVu;
            set
            {
                _tenLoaiDichVu = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsDuplicateTenLoaiDichVu));
            }
        }

        private string _moTaLoaiDichVu;
        public string MoTaLoaiDichVu
        {
            get => _moTaLoaiDichVu;
            set { _moTaLoaiDichVu = value; OnPropertyChanged(); }
        }

        #endregion

        #region Commands

        // Command cho dịch vụ
        public ICommand AddCommand { get; set; }
        public ICommand EditCommand { get; set; }
        public ICommand DeleteCommand { get; set; }
        public ICommand RestarDichVuCommand { get; set; }

        // Command cho loại dịch vụ
        public ICommand AddLoaiDichVuCommand { get; set; }
        public ICommand EditLoaiDichVuCommand { get; set; }
        public ICommand DeleteLoaiDichVuCommand { get; set; }
        public ICommand RestarLoaiDichVuCommand { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// Khởi tạo ViewModel, load dữ liệu và khởi tạo các command.
        /// </summary>
        public DichVuViewModel()
        {
            LoadDichVu();
            LoadLoaiDichVu();

            // Khởi tạo command cho dịch vụ
            AddCommand = new RelayCommand<object>(p => AddDichVu(), p => CanAddDichVu);
            EditCommand = new RelayCommand<object>(p => EditDichVu(), p => CanEditDichVu);
            DeleteCommand = new RelayCommand<object>(p => DeleteDichVu(), p => CanDeleteDichVu);
            RestarDichVuCommand = new RelayCommand<object>(p => RestarDichVu(), p => true);

            // Khởi tạo command cho loại dịch vụ
            AddLoaiDichVuCommand = new RelayCommand<object>(p => AddLoaiDichVu(), p => CanAddLoaiDichVu);
            EditLoaiDichVuCommand = new RelayCommand<object>(p => EditLoaiDichVu(), p => CanEditLoaiDichVu);
            DeleteLoaiDichVuCommand = new RelayCommand<object>(p => DeleteLoaiDichVu(), p => CanDeleteLoaiDichVu);
            RestarLoaiDichVuCommand = new RelayCommand<object>(p => RestarLoaiDichVu(), p => true);
        }

        #endregion

        #region Data Loading

        /// <summary>
        /// Load danh sách dịch vụ từ DB, chỉ lấy dịch vụ chưa bị xóa mềm.
        /// </summary>
        private void LoadDichVu()
        {
            DanhSachDichVu = new ObservableCollection<DichVuDisplay>(
                DataProvider.Ins.Db.DichVus
                    .Where(dv => dv.IsDeleted == false || dv.IsDeleted == null)
                    .Select(dv => new DichVuDisplay
                    {
                        MaDichVu = dv.MaDichVu,
                        TenDichVu = dv.TenDichVu ?? string.Empty,
                        LoaiDichVu = dv.MaLoaiDichVuNavigation != null ? dv.MaLoaiDichVuNavigation.TenLoaiDichVu ?? string.Empty : string.Empty,
                        DonGia = dv.DonGia,
                        MoTa = dv.MoTa ?? string.Empty
                    }).ToList()
            );
        }

        /// <summary>
        /// Load danh sách loại dịch vụ từ DB.
        /// </summary>
        private void LoadLoaiDichVu()
        {
            DanhSachLoaiDichVu = new ObservableCollection<LoaiDichVuDisplay>(
                DataProvider.Ins.Db.LoaiDichVus
                    .Select(ldv => new LoaiDichVuDisplay
                    {
                        MaLoaiDichVu = ldv.MaLoaiDichVu,
                        TenLoaiDichVu = ldv.TenLoaiDichVu ?? string.Empty,
                        MoTa = ldv.MoTa ?? string.Empty
                    }).ToList()
            );
        }

        #endregion

        #region Selection Sync

        /// <summary>
        /// Khi chọn một dịch vụ trên UI, đồng bộ dữ liệu lên các trường nhập liệu.
        /// </summary>
        private void SyncDichVuSelection()
        {
            if (SelectedDichVu != null)
            {
                TenDichVu = SelectedDichVu.TenDichVu;
                DonGia = SelectedDichVu.DonGia?.ToString() ?? string.Empty;
                MoTa = SelectedDichVu.MoTa;
                SelectedLoaiDichVu = DanhSachLoaiDichVu.FirstOrDefault(ldv => ldv.TenLoaiDichVu == SelectedDichVu.LoaiDichVu);
            }
            else
            {
                TenDichVu = string.Empty;
                DonGia = string.Empty;
                MoTa = string.Empty;
                SelectedLoaiDichVu = null;
            }
        }

        /// <summary>
        /// Khi chọn một loại dịch vụ trên UI, đồng bộ dữ liệu lên các trường nhập liệu.
        /// </summary>
        private void SyncLoaiDichVuSelection()
        {
            if (SelectedLoaiDichVuList != null)
            {
                TenLoaiDichVu = SelectedLoaiDichVuList.TenLoaiDichVu;
                MoTaLoaiDichVu = SelectedLoaiDichVuList.MoTa;
            }
            else
            {
                TenLoaiDichVu = string.Empty;
                MoTaLoaiDichVu = string.Empty;
            }
        }

        #endregion

        #region CRUD Dịch vụ

        /// <summary>
        /// Thêm mới dịch vụ vào DB.
        /// </summary>
        private void AddDichVu()
        {
            if (SelectedLoaiDichVu == null) return;
            if (!decimal.TryParse(DonGia, out var donGiaValue)) return;
            var dichVu = new DichVu
            {
                TenDichVu = TenDichVu.Trim(),
                MaLoaiDichVu = SelectedLoaiDichVu.MaLoaiDichVu,
                DonGia = donGiaValue,
                MoTa = MoTa,
                IsDeleted = false
            };
            DataProvider.Ins.Db.DichVus.Add(dichVu);
            DataProvider.Ins.Db.SaveChanges();
            WeakReferenceMessenger.Default.Send(new ServiceChangedMessage("Changed"));
            LoadDichVu();
            RestarDichVu();
        }

        /// <summary>
        /// Sửa thông tin dịch vụ đã chọn.
        /// </summary>
        private void EditDichVu()
        {
            if (SelectedDichVu == null || SelectedLoaiDichVu == null) return;
            var dv = DataProvider.Ins.Db.DichVus.FirstOrDefault(x => x.MaDichVu == SelectedDichVu.MaDichVu);
            if (dv != null)
            {
                dv.TenDichVu = TenDichVu.Trim();
                dv.MaLoaiDichVu = SelectedLoaiDichVu.MaLoaiDichVu;
                if (decimal.TryParse(DonGia, out var donGiaValue))
                    dv.DonGia = donGiaValue;
                dv.MoTa = MoTa;
                DataProvider.Ins.Db.SaveChanges();
                WeakReferenceMessenger.Default.Send(new ServiceChangedMessage("Changed"));
                LoadDichVu();
                SelectedDichVu = DanhSachDichVu.FirstOrDefault(d => d.MaDichVu == dv.MaDichVu);
            }
        }

        /// <summary>
        /// Xóa mềm dịch vụ đã chọn (IsDeleted = true).
        /// </summary>
        private void DeleteDichVu()
        {
            if (SelectedDichVu == null) return;
            var dv = DataProvider.Ins.Db.DichVus.FirstOrDefault(x => x.MaDichVu == SelectedDichVu.MaDichVu);
            if (dv != null)
            {
                dv.IsDeleted = true;
                DataProvider.Ins.Db.SaveChanges();
                WeakReferenceMessenger.Default.Send(new ServiceChangedMessage("Changed"));
                LoadDichVu();
                RestarDichVu();
            }
        }

        /// <summary>
        /// Đặt lại các trường nhập liệu dịch vụ về trạng thái mặc định.
        /// </summary>
        private void RestarDichVu()
        {
            SelectedDichVu = null;
            TenDichVu = string.Empty;
            DonGia = string.Empty;
            MoTa = string.Empty;
            SelectedLoaiDichVu = null;
        }

        #endregion

        #region CRUD Loại dịch vụ

        /// <summary>
        /// Thêm mới loại dịch vụ vào DB.
        /// </summary>
        private void AddLoaiDichVu()
        {
            var loai = new LoaiDichVu
            {
                TenLoaiDichVu = TenLoaiDichVu.Trim(),
                MoTa = MoTaLoaiDichVu
            };
            DataProvider.Ins.Db.LoaiDichVus.Add(loai);
            DataProvider.Ins.Db.SaveChanges();
            WeakReferenceMessenger.Default.Send(new ServiceChangedMessage("Changed"));
            LoadLoaiDichVu();
            RestarLoaiDichVu();
        }

        /// <summary>
        /// Sửa thông tin loại dịch vụ đã chọn.
        /// </summary>
        private void EditLoaiDichVu()
        {
            if (SelectedLoaiDichVuList == null) return;
            var loai = DataProvider.Ins.Db.LoaiDichVus.FirstOrDefault(x => x.MaLoaiDichVu == SelectedLoaiDichVuList.MaLoaiDichVu);
            if (loai != null)
            {
                loai.TenLoaiDichVu = TenLoaiDichVu.Trim();
                loai.MoTa = MoTaLoaiDichVu;
                DataProvider.Ins.Db.SaveChanges();
                WeakReferenceMessenger.Default.Send(new ServiceChangedMessage("Changed"));
                LoadLoaiDichVu();
                SelectedLoaiDichVuList = DanhSachLoaiDichVu.FirstOrDefault(l => l.MaLoaiDichVu == loai.MaLoaiDichVu);
            }
        }

        /// <summary>
        /// Xóa loại dịch vụ đã chọn khỏi DB.
        /// </summary>
        private void DeleteLoaiDichVu()
        {
            if (SelectedLoaiDichVuList == null) return;
            var loai = DataProvider.Ins.Db.LoaiDichVus.FirstOrDefault(x => x.MaLoaiDichVu == SelectedLoaiDichVuList.MaLoaiDichVu);
            if (loai != null)
            {
                DataProvider.Ins.Db.LoaiDichVus.Remove(loai);
                DataProvider.Ins.Db.SaveChanges();
                WeakReferenceMessenger.Default.Send(new ServiceChangedMessage("Changed"));
                LoadLoaiDichVu();
                RestarLoaiDichVu();
            }
        }

        /// <summary>
        /// Đặt lại các trường nhập liệu loại dịch vụ về trạng thái mặc định.
        /// </summary>
        private void RestarLoaiDichVu()
        {
            SelectedLoaiDichVuList = null;
            // Các property khác sẽ được set về rỗng trong SyncLoaiDichVuSelection
        }

        #endregion

        #region CanExecute Logic

        // Điều kiện cho phép thêm dịch vụ
        public bool CanAddDichVu =>
            SelectedDichVu == null
            && !string.IsNullOrWhiteSpace(TenDichVu)
            && !string.IsNullOrWhiteSpace(DonGia)
            && decimal.TryParse(DonGia, out _)
            && SelectedLoaiDichVu != null
            && !IsDuplicateTenDichVu;

        // Điều kiện cho phép sửa dịch vụ
        public bool CanEditDichVu =>
            SelectedDichVu != null
            && !string.IsNullOrWhiteSpace(TenDichVu)
            && !string.IsNullOrWhiteSpace(DonGia)
            && decimal.TryParse(DonGia, out _)
            && SelectedLoaiDichVu != null
            && !IsDuplicateTenDichVu;

        // Điều kiện cho phép xóa dịch vụ
        public bool CanDeleteDichVu =>
            SelectedDichVu != null;

        // Điều kiện cho phép thêm loại dịch vụ
        public bool CanAddLoaiDichVu =>
            SelectedLoaiDichVuList == null
            && !string.IsNullOrWhiteSpace(TenLoaiDichVu)
            && !IsDuplicateTenLoaiDichVu;

        // Điều kiện cho phép sửa loại dịch vụ
        public bool CanEditLoaiDichVu =>
            SelectedLoaiDichVuList != null
            && !string.IsNullOrWhiteSpace(TenLoaiDichVu)
            && !IsDuplicateTenLoaiDichVu;

        // Điều kiện cho phép xóa loại dịch vụ
        public bool CanDeleteLoaiDichVu =>
            SelectedLoaiDichVuList != null;

        #endregion

        #region Validation

        /// <summary>
        /// Validation cho các trường nhập liệu (IDataErrorInfo).
        /// </summary>
        public string this[string columnName]
        {
            get
            {
                switch (columnName)
                {
                    case nameof(TenDichVu):
                        if (!string.IsNullOrWhiteSpace(TenDichVu))
                        {
                            var isDuplicate = DataProvider.Ins.Db.DichVus.Any(x =>
                                x.TenDichVu.Trim().ToLower() == TenDichVu.Trim().ToLower()
                                && (x.IsDeleted == false || x.IsDeleted == null)
                                && (SelectedDichVu == null || x.MaDichVu != SelectedDichVu.MaDichVu));
                            if (isDuplicate)
                                return "Tên dịch vụ đã tồn tại!";
                        }
                        break;
                    case nameof(TenLoaiDichVu):
                        if (!string.IsNullOrWhiteSpace(TenLoaiDichVu))
                        {
                            // Nếu đang sửa và không đổi tên thì không báo lỗi
                            if (SelectedLoaiDichVuList != null && TenLoaiDichVu.Trim().ToLower() == SelectedLoaiDichVuList.TenLoaiDichVu.Trim().ToLower())
                                return null;
                            // Nếu trùng với bất kỳ tên nào khác thì báo lỗi
                            var isDuplicate = DataProvider.Ins.Db.LoaiDichVus.Any(x =>
                                x.TenLoaiDichVu.Trim().ToLower() == TenLoaiDichVu.Trim().ToLower()
                                && (x.IsDeleted == false || x.IsDeleted == null)
                                && (SelectedLoaiDichVuList == null || x.MaLoaiDichVu != SelectedLoaiDichVuList.MaLoaiDichVu));
                            if (isDuplicate)
                                return "Tên loại dịch vụ đã tồn tại!";
                        }
                        break;
                }
                return null;
            }
        }

        public string Error => null;

        /// <summary>
        /// Kiểm tra tên dịch vụ có bị trùng không (dùng cho CanExecute và UI).
        /// </summary>
        public bool IsDuplicateTenDichVu
        {
            get
            {
                if (string.IsNullOrWhiteSpace(TenDichVu)) return false;
                if (SelectedDichVu != null && TenDichVu.Trim().ToLower() == SelectedDichVu.TenDichVu.Trim().ToLower())
                    return false;
                return DataProvider.Ins.Db.DichVus.Any(x =>
                    x.TenDichVu.Trim().ToLower() == TenDichVu.Trim().ToLower()
                    && (x.IsDeleted == false || x.IsDeleted == null));
            }
        }

        /// <summary>
        /// Kiểm tra tên loại dịch vụ có bị trùng không (dùng cho CanExecute và UI).
        /// </summary>
        public bool IsDuplicateTenLoaiDichVu
        {
            get
            {
                if (string.IsNullOrWhiteSpace(TenLoaiDichVu)) return false;
                if (SelectedLoaiDichVuList != null && TenLoaiDichVu.Trim().ToLower() == SelectedLoaiDichVuList.TenLoaiDichVu.Trim().ToLower())
                    return false;
                return DataProvider.Ins.Db.LoaiDichVus.Any(x =>
                    x.TenLoaiDichVu.Trim().ToLower() == TenLoaiDichVu.Trim().ToLower()
                    && (x.IsDeleted == false || x.IsDeleted == null)
                    && (SelectedLoaiDichVuList == null || x.MaLoaiDichVu != SelectedLoaiDichVuList.MaLoaiDichVu));
            }
        }

        #endregion
    }
}
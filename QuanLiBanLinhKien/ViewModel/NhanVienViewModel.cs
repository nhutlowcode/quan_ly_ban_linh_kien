using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using QuanLiBanLinhKien.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace QuanLiBanLinhKien.ViewModel
{
    /// <summary>
    /// ViewModel quản lý nghiệp vụ nhân viên: thêm, sửa, xóa, lọc, tìm kiếm, binding popup, chọn ảnh, phân vai trò.
    /// </summary>
    public class NhanVienViewModel : BaseViewModel, IDataErrorInfo
    {
        #region ================== Validation Tracking ==================

        // Theo dõi các field đã được tương tác để chỉ validate khi cần
        private HashSet<string> _touchedFields = new HashSet<string>();
        private HashSet<string> _editTouchedFields = new HashSet<string>();

        #endregion

        #region ================== Danh sách nhân viên & vai trò ==================

        // Danh sách nhân viên hiển thị trên UI (sau khi lọc)
        private ObservableCollection<NhanVien> _nhanViens;
        public ObservableCollection<NhanVien> NhanViens
        {
            get => _nhanViens;
            set => SetProperty(ref _nhanViens, value);
        }

        // Danh sách nhân viên đầy đủ (chưa lọc, dùng cho filter)
        private List<NhanVien> _allNhanViens = new List<NhanVien>();

        // Danh sách vai trò (dùng cho filter và form thêm/sửa)
        private ObservableCollection<VaiTro> _vaiTros;
        public ObservableCollection<VaiTro> VaiTros
        {
            get => _vaiTros;
            set => SetProperty(ref _vaiTros, value);
        }

        // Thêm thuộc tính mới cho danh sách vai trò thực tế (không có "Tất cả vai trò")
        private ObservableCollection<VaiTro> _actualVaiTros;
        public ObservableCollection<VaiTro> ActualVaiTros
        {
            get => _actualVaiTros;
            set => SetProperty(ref _actualVaiTros, value);
        }

        #endregion

        #region ================== Thêm/sửa nhân viên (popup) ==================

        // Model nhân viên mới hoặc đang sửa (dùng cho binding popup)
        private NhanVien _newNhanVien = new NhanVien();
        public NhanVien NewNhanVien
        {
            get => _newNhanVien;
            set
            {
                if (SetProperty(ref _newNhanVien, value))
                {
                    // Reset touched fields khi khởi tạo form
                    _touchedFields.Clear();
                    _editTouchedFields.Clear();

                    // Thông báo thay đổi cho các proxy property
                    OnPropertyChanged(nameof(NewNhanVien_HoTenNhanVien));
                    OnPropertyChanged(nameof(NewNhanVien_SoDienThoai));
                    OnPropertyChanged(nameof(NewNhanVien_Email));
                    OnPropertyChanged(nameof(NewNhanVien_DiaChi));
                }
            }
        }

        // Ngày sinh dạng DateTime? để binding với DatePicker
        private DateTime? _ngaySinhDateTime;
        public DateTime? NgaySinhDateTime
        {
            get => _ngaySinhDateTime;
            set
            {
                if (SetProperty(ref _ngaySinhDateTime, value))
                {
                    NewNhanVien.NgaySinh = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
                }
            }
        }

        // Thuộc tính điều khiển popup thêm/sửa
        private Visibility _addPopupVisibility = Visibility.Collapsed;
        public Visibility AddPopupVisibility
        {
            get => _addPopupVisibility;
            set => SetProperty(ref _addPopupVisibility, value);
        }

        private Visibility _editPopupVisibility = Visibility.Collapsed;
        public Visibility EditPopupVisibility
        {
            get => _editPopupVisibility;
            set => SetProperty(ref _editPopupVisibility, value);
        }

        // Chế độ chỉnh sửa (true: sửa, false: thêm)
        private bool _isEditMode;
        public bool IsEditMode
        {
            get => _isEditMode;
            set => SetProperty(ref _isEditMode, value);
        }

        #endregion

        #region ================== Thuộc tính điều khiển giao diện & filter ==================

        // Nhân viên được chọn trên UI (DataGrid)
        private NhanVien _selectedNhanVien;
        public NhanVien SelectedNhanVien
        {
            get => _selectedNhanVien;
            set => SetProperty(ref _selectedNhanVien, value);
        }

        // Từ khóa tìm kiếm (theo tên hoặc SĐT)
        private string _searchText;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    FilterNhanViens();
                }
            }
        }

        // Vai trò được chọn để lọc
        private object _selectedVaiTroFilter;
        public object SelectedVaiTroFilter
        {
            get => _selectedVaiTroFilter;
            set
            {
                if (SetProperty(ref _selectedVaiTroFilter, value))
                {
                    FilterNhanViens();
                }
            }
        }

        #endregion

        #region ================== Command cho UI ==================

        public ICommand AddNhanVienCommand { get; }
        public ICommand ShowAddPopupCommand { get; }
        public ICommand CloseAddPopupCommand { get; }
        public ICommand ChonAnhCommand { get; }
        public ICommand ShowEditPopupCommand { get; }
        public ICommand UpdateNhanVienCommand { get; }
        public ICommand CloseEditPopupCommand { get; }
        public ICommand DeleteNhanVienCommand { get; }
        public ICommand ClearSearchCommand { get; }

        #endregion

        #region ================== Khởi tạo ViewModel ==================

        /// <summary>
        /// Khởi tạo ViewModel, load dữ liệu, khởi tạo command.
        /// </summary>
        public NhanVienViewModel()
        {
            LoadNhanViens();
            LoadVaiTros();
            SelectedVaiTroFilter = VaiTros?.FirstOrDefault();

            // Command thêm nhân viên
            AddNhanVienCommand = new RelayCommand(AddNhanVien, CanAddNhanVien);

            // Command mở popup thêm
            ShowAddPopupCommand = new RelayCommand(() =>
            {
                NewNhanVien = new NhanVien();
                NgaySinhDateTime = null;
                _touchedFields.Clear(); // Reset touched fields
                AddPopupVisibility = Visibility.Visible;
                IsEditMode = false;
            });

            // Command đóng popup thêm
            CloseAddPopupCommand = new RelayCommand(() => AddPopupVisibility = Visibility.Collapsed);

            // Command chọn ảnh
            ChonAnhCommand = new RelayCommand(ChonAnh);

            // Command mở popup sửa
            ShowEditPopupCommand = new RelayCommand(() =>
            {
                if (SelectedNhanVien == null) return;
                // Copy dữ liệu sang NewNhanVien để binding
                NewNhanVien = new NhanVien
                {
                    MaNhanVien = SelectedNhanVien.MaNhanVien,
                    HoTenNhanVien = SelectedNhanVien.HoTenNhanVien,
                    MaVaiTro = SelectedNhanVien.MaVaiTro,
                    SoDienThoai = SelectedNhanVien.SoDienThoai,
                    Email = SelectedNhanVien.Email,
                    DiaChi = SelectedNhanVien.DiaChi,
                    NgaySinh = SelectedNhanVien.NgaySinh,
                    GioiTinh = SelectedNhanVien.GioiTinh,
                    Anh = SelectedNhanVien.Anh
                };
                NgaySinhDateTime = SelectedNhanVien.NgaySinh?.ToDateTime(TimeOnly.MinValue);
                _editTouchedFields.Clear(); // Reset touched fields cho edit
                EditPopupVisibility = Visibility.Visible;
                IsEditMode = true;
            }, () => SelectedNhanVien != null);

            // Command cập nhật nhân viên
            UpdateNhanVienCommand = new RelayCommand(UpdateNhanVien, CanUpdateNhanVien);

            // Command đóng popup sửa
            CloseEditPopupCommand = new RelayCommand(() => EditPopupVisibility = Visibility.Collapsed);

            // Command xóa nhân viên
            DeleteNhanVienCommand = new RelayCommand(DeleteNhanVien, () => SelectedNhanVien != null);

            // Command xóa filter tìm kiếm
            ClearSearchCommand = new RelayCommand(() =>
            {
                SearchText = string.Empty;
                SelectedVaiTroFilter = VaiTros?.FirstOrDefault();
                FilterNhanViens();
            });
        }

        #endregion

        #region ================== Load dữ liệu từ DB ==================

        /// <summary>
        /// Tải danh sách nhân viên từ DB, bao gồm navigation property VaiTro.
        /// </summary>
        private void LoadNhanViens()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var list = db.NhanViens
                    .Include(nv => nv.MaVaiTroNavigation)
                    .Where(nv => nv.IsDeleted == null || nv.IsDeleted == false)
                    .AsNoTracking()
                    .ToList();

                // Chuyển đường dẫn ảnh sang tuyệt đối để binding cho Image
                foreach (var nv in list)
                {
                    nv.Anh = GetAbsoluteImagePath(nv.Anh);
                }

                _allNhanViens = list;
                FilterNhanViens();
            }
        }

        /// <summary>
        /// Tải danh sách vai trò từ DB, thêm mục "Tất cả vai trò" vào đầu.
        /// </summary>
        private void LoadVaiTros()
        {
            using (var db = new QuanLiLinhKienContext())
            {
                var list = db.VaiTros.Where(vt => vt.IsDeleted == null || vt.IsDeleted == false).ToList();

                // Tạo danh sách cho thêm/sửa nhân viên (không có "Tất cả vai trò")
                ActualVaiTros = new ObservableCollection<VaiTro>(list);

                // Danh sách cho filter (có thêm "Tất cả vai trò")
                list.Insert(0, new VaiTro { MaVaiTro = 0, TenVaiTro = "Tất cả vai trò" });
                VaiTros = new ObservableCollection<VaiTro>(list);
            }
        }

        #endregion

        #region ================== Validation Methods ==================

        private bool CanAddNhanVien()
        {
            return string.IsNullOrWhiteSpace(this[nameof(NewNhanVien_HoTenNhanVien)]) &&
                   string.IsNullOrWhiteSpace(this[nameof(NewNhanVien_SoDienThoai)]) &&
                   string.IsNullOrWhiteSpace(this[nameof(NewNhanVien_Email)]) &&
                   string.IsNullOrWhiteSpace(this[nameof(NewNhanVien_DiaChi)]) &&
                   !string.IsNullOrWhiteSpace(NewNhanVien_HoTenNhanVien) &&
                   !string.IsNullOrWhiteSpace(NewNhanVien_SoDienThoai) &&
                   !string.IsNullOrWhiteSpace(NewNhanVien_Email);
        }

        private bool CanUpdateNhanVien()
        {
            return string.IsNullOrWhiteSpace(this[nameof(NewNhanVien_HoTenNhanVien)]) &&
                   string.IsNullOrWhiteSpace(this[nameof(NewNhanVien_SoDienThoai)]) &&
                   string.IsNullOrWhiteSpace(this[nameof(NewNhanVien_Email)]) &&
                   string.IsNullOrWhiteSpace(this[nameof(NewNhanVien_DiaChi)]) &&
                   !string.IsNullOrWhiteSpace(NewNhanVien_HoTenNhanVien) &&
                   !string.IsNullOrWhiteSpace(NewNhanVien_SoDienThoai) &&
                   !string.IsNullOrWhiteSpace(NewNhanVien_Email);
        }

        #endregion

        #region ================== Thêm/sửa/xóa nhân viên ==================

        /// <summary>
        /// Chọn ảnh cho nhân viên, copy vào thư mục Images của ứng dụng.
        /// </summary>
        private void ChonAnh()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Image files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
                Title = "Chọn ảnh nhân viên"
            };
            if (dlg.ShowDialog() == true)
            {
                string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                if (!Directory.Exists(imagesDir))
                    Directory.CreateDirectory(imagesDir);

                string fileName = Path.GetFileName(dlg.FileName);
                string destPath = Path.Combine(imagesDir, fileName);

                if (!File.Exists(destPath))
                    File.Copy(dlg.FileName, destPath);

                // Gán đường dẫn tuyệt đối cho property Anh để binding trực tiếp cho Image
                NewNhanVien.Anh = destPath;
                OnPropertyChanged(nameof(NewNhanVien));
                OnPropertyChanged(nameof(NewNhanVien.Anh));
            }
        }

        /// <summary>
        /// Thêm nhân viên mới vào DB, kiểm tra trùng email/SĐT, xử lý ảnh.
        /// </summary>
        private void AddNhanVien()
        {
            // Kiểm tra hợp lệ dữ liệu nhập
            if (string.IsNullOrWhiteSpace(NewNhanVien.HoTenNhanVien) ||
                string.IsNullOrWhiteSpace(NewNhanVien.GioiTinh) ||
                NewNhanVien.NgaySinh == null ||
                string.IsNullOrWhiteSpace(NewNhanVien.SoDienThoai) ||
                string.IsNullOrWhiteSpace(NewNhanVien.Email) ||
                string.IsNullOrWhiteSpace(NewNhanVien.DiaChi) ||
                NewNhanVien.MaVaiTro == null || NewNhanVien.MaVaiTro == 0 ||
                string.IsNullOrWhiteSpace(NewNhanVien.Anh))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    // Kiểm tra trùng email hoặc số điện thoại
                    bool isDuplicate = db.NhanViens.Any(nv =>
                        (nv.Email == NewNhanVien.Email || nv.SoDienThoai == NewNhanVien.SoDienThoai)
                        && (nv.IsDeleted == null || nv.IsDeleted == false));
                    if (isDuplicate)
                    {
                        MessageBox.Show("Email hoặc số điện thoại đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // Lưu đường dẫn ảnh dạng tương đối vào DB
                    if (!string.IsNullOrEmpty(NewNhanVien.Anh))
                    {
                        string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                        if (NewNhanVien.Anh.StartsWith(imagesFolder))
                        {
                            NewNhanVien.Anh = $"Images/{Path.GetFileName(NewNhanVien.Anh)}";
                        }
                    }
                    db.NhanViens.Add(NewNhanVien);
                    db.SaveChanges();

                    // Lấy lại nhân viên vừa thêm (bao gồm navigation property)
                    var addedNhanVien = db.NhanViens
                        .Include(nv => nv.MaVaiTroNavigation)
                        .AsNoTracking()
                        .FirstOrDefault(nv => nv.SoDienThoai == NewNhanVien.SoDienThoai && nv.Email == NewNhanVien.Email);

                    if (addedNhanVien != null)
                    {
                        // Chuyển sang đường dẫn tuyệt đối để binding cho Image
                        string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                        if (!string.IsNullOrEmpty(addedNhanVien.Anh) && !Path.IsPathRooted(addedNhanVien.Anh))
                        {
                            addedNhanVien.Anh = Path.Combine(imagesFolder, Path.GetFileName(addedNhanVien.Anh));
                        }
                        NhanViens.Add(addedNhanVien);
                    }
                }

                // Reset form
                NewNhanVien = new NhanVien();
                MessageBox.Show("Thêm nhân viên thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                AddPopupVisibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thêm nhân viên: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Cập nhật thông tin nhân viên vào DB, kiểm tra hợp lệ, xử lý ảnh.
        /// </summary>
        private void UpdateNhanVien()
        {
            if (NewNhanVien == null || NewNhanVien.MaNhanVien == 0)
                return;

            // Kiểm tra hợp lệ dữ liệu nhập
            if (string.IsNullOrWhiteSpace(NewNhanVien.HoTenNhanVien) ||
                string.IsNullOrWhiteSpace(NewNhanVien.GioiTinh) ||
                NewNhanVien.NgaySinh == null ||
                string.IsNullOrWhiteSpace(NewNhanVien.SoDienThoai) ||
                string.IsNullOrWhiteSpace(NewNhanVien.Email) ||
                string.IsNullOrWhiteSpace(NewNhanVien.DiaChi) ||
                NewNhanVien.MaVaiTro == null || NewNhanVien.MaVaiTro == 0 ||
                string.IsNullOrWhiteSpace(NewNhanVien.Anh))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var nv = db.NhanViens.FirstOrDefault(x => x.MaNhanVien == NewNhanVien.MaNhanVien);
                    if (nv != null)
                    {
                        // Kiểm tra trùng email/SĐT với nhân viên khác
                        bool isDuplicate = db.NhanViens
                            .Where(x => x.IsDeleted == null || x.IsDeleted == false)
                            .Any(x => x.MaNhanVien != NewNhanVien.MaNhanVien &&
                                      (x.SoDienThoai == NewNhanVien.SoDienThoai || x.Email == NewNhanVien.Email));
                        if (isDuplicate)
                        {
                            MessageBox.Show("Số điện thoại hoặc email đã tồn tại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        nv.HoTenNhanVien = NewNhanVien.HoTenNhanVien;
                        nv.GioiTinh = NewNhanVien.GioiTinh;
                        nv.NgaySinh = NewNhanVien.NgaySinh;
                        nv.SoDienThoai = NewNhanVien.SoDienThoai;
                        nv.Email = NewNhanVien.Email;
                        nv.DiaChi = NewNhanVien.DiaChi;
                        nv.MaVaiTro = NewNhanVien.MaVaiTro;
                        // Xử lý ảnh
                        if (!string.IsNullOrEmpty(NewNhanVien.Anh))
                        {
                            string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                            if (NewNhanVien.Anh.StartsWith(imagesFolder))
                            {
                                nv.Anh = "Images/" + Path.GetFileName(NewNhanVien.Anh);
                            }
                            else
                            {
                                nv.Anh = NewNhanVien.Anh;
                            }
                        }
                        db.SaveChanges();

                        // Sau khi cập nhật vào DB và lấy lại thông tin mới:
                        var updated = NhanViens.FirstOrDefault(x => x.MaNhanVien == nv.MaNhanVien);
                        if (updated != null)
                        {
                            int index = NhanViens.IndexOf(updated);
                            NhanViens.RemoveAt(index);

                            // Lấy lại nhân viên vừa cập nhật từ DB (bao gồm navigation property)
                            using (var dbReload = new QuanLiLinhKienContext())
                            {
                                var reloaded = dbReload.NhanViens
                                    .Include(n => n.MaVaiTroNavigation)
                                    .AsNoTracking()
                                    .FirstOrDefault(n => n.MaNhanVien == nv.MaNhanVien);

                                if (reloaded != null)
                                {
                                    // Đảm bảo đường dẫn ảnh là tuyệt đối
                                    reloaded.Anh = GetAbsoluteImagePath(reloaded.Anh);

                                    NhanViens.Insert(index, reloaded);

                                    // Cập nhật lại NewNhanVien.Anh để popup sửa hiển thị ảnh mới
                                    NewNhanVien.Anh = reloaded.Anh;
                                    OnPropertyChanged(nameof(NewNhanVien));
                                    OnPropertyChanged(nameof(NewNhanVien.Anh));
                                }
                            }
                        }
                    }
                }
                MessageBox.Show("Cập nhật nhân viên thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                EditPopupVisibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi cập nhật nhân viên: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Xóa mềm nhân viên (IsDeleted = true), cập nhật lại danh sách.
        /// </summary>
        private void DeleteNhanVien()
        {
            if (SelectedNhanVien == null)
                return;

            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa nhân viên \"{SelectedNhanVien.HoTenNhanVien}\" không?",
                "Xác nhận xóa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new QuanLiLinhKienContext())
                {
                    var nv = db.NhanViens.FirstOrDefault(x => x.MaNhanVien == SelectedNhanVien.MaNhanVien);
                    if (nv != null)
                    {
                        nv.IsDeleted = true;
                        db.SaveChanges();
                    }
                }
                NhanViens.Remove(SelectedNhanVien);
                LoadNhanViens();
                MessageBox.Show("Xóa nhân viên thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi xóa nhân viên: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region ================== Lọc & tìm kiếm nhân viên ==================

        /// <summary>
        /// Lọc danh sách nhân viên theo vai trò và từ khóa tìm kiếm.
        /// </summary>
        private void FilterNhanViens()
        {
            IEnumerable<NhanVien> filtered = _allNhanViens;

            // Lọc theo vai trò
            if (SelectedVaiTroFilter is VaiTro vaiTro && vaiTro.MaVaiTro != 0)
            {
                filtered = filtered.Where(nv => nv.MaVaiTro == vaiTro.MaVaiTro);
            }

            // Lọc theo tên hoặc SĐT
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var lower = SearchText.ToLower();
                filtered = filtered.Where(nv =>
                    (!string.IsNullOrEmpty(nv.HoTenNhanVien) && nv.HoTenNhanVien.ToLower().Contains(lower)) ||
                    (!string.IsNullOrEmpty(nv.SoDienThoai) && nv.SoDienThoai.Contains(SearchText))
                );
            }

            NhanViens = new ObservableCollection<NhanVien>(filtered);
        }

        #endregion

        #region ================== Xử lý đường dẫn ảnh ==================

        /// <summary>
        /// Chuyển đường dẫn ảnh sang tuyệt đối để binding cho Image.
        /// </summary>
        private string? GetAbsoluteImagePath(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
                return null;
            if (Path.IsPathRooted(imagePath))
                return imagePath;

            // Ưu tiên tìm trong thư mục Images
            string fileName = Path.GetFileName(imagePath);
            string imagesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", fileName);
            if (File.Exists(imagesPath))
                return imagesPath;

            // Nếu không, ghép như cũ
            string relativePath = imagePath.TrimStart('/', '\\');
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);
        }

        #endregion

        #region ================== IDataErrorInfo ==================

        /// <summary>
        /// Validation cho các trường nhập liệu
        /// </summary>
        public string this[string columnName]
        {
            get
            {
                switch (columnName)
                {
                    case nameof(NewNhanVien_HoTenNhanVien):
                        if (IsEditMode && !_editTouchedFields.Contains(columnName)) return null;
                        if (!IsEditMode && !_touchedFields.Contains(columnName)) return null;
                        if (string.IsNullOrWhiteSpace(NewNhanVien_HoTenNhanVien))
                            return "Vui lòng nhập họ tên nhân viên.";
                        if (NewNhanVien_HoTenNhanVien.Length > 100)
                            return "Họ tên tối đa 100 ký tự.";
                        break;
                    case nameof(NewNhanVien_SoDienThoai):
                        if (IsEditMode && !_editTouchedFields.Contains(columnName)) return null;
                        if (!IsEditMode && !_touchedFields.Contains(columnName)) return null;
                        if (string.IsNullOrWhiteSpace(NewNhanVien_SoDienThoai))
                            return "Vui lòng nhập số điện thoại.";
                        if (NewNhanVien_SoDienThoai.Length > 15)
                            return "Số điện thoại tối đa 15 ký tự.";
                        if (!string.IsNullOrWhiteSpace(NewNhanVien_SoDienThoai) &&
                            !System.Text.RegularExpressions.Regex.IsMatch(NewNhanVien_SoDienThoai, @"^0\d{9}$"))
                            return "Số điện thoại không hợp lệ. Định dạng: 0xxxxxxxxx";
                        break;
                    case nameof(NewNhanVien_Email):
                        if (IsEditMode && !_editTouchedFields.Contains(columnName)) return null;
                        if (!IsEditMode && !_touchedFields.Contains(columnName)) return null;
                        if (string.IsNullOrWhiteSpace(NewNhanVien_Email))
                            return "Vui lòng nhập email.";
                        if (NewNhanVien_Email.Length > 100)
                            return "Email tối đa 100 ký tự.";
                        if (!string.IsNullOrWhiteSpace(NewNhanVien_Email) &&
                            !System.Text.RegularExpressions.Regex.IsMatch(NewNhanVien_Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                            return "Email không hợp lệ.";
                        break;
                    case nameof(NewNhanVien_DiaChi):
                        if (IsEditMode && !_editTouchedFields.Contains(columnName)) return null;
                        if (!IsEditMode && !_touchedFields.Contains(columnName)) return null;
                        if (!string.IsNullOrWhiteSpace(NewNhanVien_DiaChi) && NewNhanVien_DiaChi.Length > 255)
                            return "Địa chỉ tối đa 255 ký tự.";
                        break;
                }
                return null;
            }
        }

        public string Error => null;

        #endregion

        #region ================== Proxy Properties for Validation ==================

        public string NewNhanVien_HoTenNhanVien
        {
            get => NewNhanVien?.HoTenNhanVien ?? string.Empty;
            set
            {
                if (NewNhanVien != null)
                {
                    if (IsEditMode)
                        _editTouchedFields.Add(nameof(NewNhanVien_HoTenNhanVien));
                    else
                        _touchedFields.Add(nameof(NewNhanVien_HoTenNhanVien));

                    NewNhanVien.HoTenNhanVien = value;
                    OnPropertyChanged(nameof(NewNhanVien_HoTenNhanVien));
                    ((RelayCommand)AddNhanVienCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)UpdateNhanVienCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string NewNhanVien_SoDienThoai
        {
            get => NewNhanVien?.SoDienThoai ?? string.Empty;
            set
            {
                if (NewNhanVien != null)
                {
                    if (IsEditMode)
                        _editTouchedFields.Add(nameof(NewNhanVien_SoDienThoai));
                    else
                        _touchedFields.Add(nameof(NewNhanVien_SoDienThoai));

                    NewNhanVien.SoDienThoai = value;
                    OnPropertyChanged(nameof(NewNhanVien_SoDienThoai));
                    ((RelayCommand)AddNhanVienCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)UpdateNhanVienCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string NewNhanVien_Email
        {
            get => NewNhanVien?.Email ?? string.Empty;
            set
            {
                if (NewNhanVien != null)
                {
                    if (IsEditMode)
                        _editTouchedFields.Add(nameof(NewNhanVien_Email));
                    else
                        _touchedFields.Add(nameof(NewNhanVien_Email));

                    NewNhanVien.Email = value;
                    OnPropertyChanged(nameof(NewNhanVien_Email));
                    ((RelayCommand)AddNhanVienCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)UpdateNhanVienCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public string NewNhanVien_DiaChi
        {
            get => NewNhanVien?.DiaChi ?? string.Empty;
            set
            {
                if (NewNhanVien != null)
                {
                    if (IsEditMode)
                        _editTouchedFields.Add(nameof(NewNhanVien_DiaChi));
                    else
                        _touchedFields.Add(nameof(NewNhanVien_DiaChi));

                    NewNhanVien.DiaChi = value;
                    OnPropertyChanged(nameof(NewNhanVien_DiaChi));
                    ((RelayCommand)AddNhanVienCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)UpdateNhanVienCommand).RaiseCanExecuteChanged();
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// Converter: bool -> Visibility (dùng cho binding hiển thị)
    /// </summary>
}
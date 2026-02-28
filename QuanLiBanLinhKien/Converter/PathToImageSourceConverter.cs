using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Uri
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.IO;                    // Cung cấp các lớp xử lý file và đường dẫn
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding
using System.Windows.Media.Imaging; // Chứa lớp BitmapImage để hiển thị hình ảnh

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi từ đường dẫn file hình ảnh sang đối tượng ImageSource
    // để hiển thị trong các control WPF như Image
    public class PathToImageSourceConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ đường dẫn file sang ImageSource
        // - value: đường dẫn file hình ảnh (string)
        // - targetType: kiểu dữ liệu đích (thường là ImageSource)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu giá trị đầu vào là chuỗi đường dẫn hợp lệ
            if (value is string path && !string.IsNullOrEmpty(path))
            {
                // Kiểm tra nếu là đường dẫn tuyệt đối và file tồn tại
                if (File.Exists(path))
                    // Tạo BitmapImage từ đường dẫn tuyệt đối
                    return new BitmapImage(new Uri(path, UriKind.Absolute));

                // Nếu không tìm thấy file, xử lý như đường dẫn tương đối
                // Kết hợp với đường dẫn thư mục gốc của ứng dụng
                string abs = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path.TrimStart('/', '\\'));

                // Kiểm tra lại nếu file tồn tại sau khi chuyển đổi
                if (File.Exists(abs))
                    // Tạo BitmapImage từ đường dẫn đã chuyển đổi
                    return new BitmapImage(new Uri(abs, UriKind.Absolute));
            }
            // Trả về null nếu không tìm thấy file hoặc đường dẫn không hợp lệ
            return null;
        }

        // Phương thức chuyển đổi ngược từ ImageSource sang đường dẫn file
        // Không được triển khai vì thường không cần thiết
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
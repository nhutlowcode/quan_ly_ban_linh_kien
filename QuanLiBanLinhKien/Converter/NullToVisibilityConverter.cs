using System;                       // Cung cấp các kiểu dữ liệu cơ bản và ngoại lệ
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.Windows;               // Chứa enum Visibility và các lớp cơ bản của WPF
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi giữa giá trị null/empty và trạng thái hiển thị
    public class NullToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ giá trị (có thể null) sang Visibility
        // - value: giá trị cần kiểm tra null/empty
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số tùy chọn ("Invert" để đảo ngược logic)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra xem có cần đảo ngược logic không
            bool invert = parameter as string == "Invert";

            // Kiểm tra nếu giá trị là null hoặc chuỗi rỗng
            bool isNull = value == null || string.IsNullOrEmpty(value.ToString());

            // Xử lý dựa trên tham số invert
            if (invert)
                // Nếu đảo ngược: null -> ẩn, không null -> hiện
                return isNull ? Visibility.Collapsed : Visibility.Visible;
            else
                // Mặc định: null -> hiện, không null -> ẩn
                return isNull ? Visibility.Visible : Visibility.Collapsed;
        }

        // Phương thức chuyển đổi ngược từ Visibility sang giá trị
        // Không được triển khai vì không thể xác định giá trị gốc
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.Windows;               // Chứa enum Visibility (Visible, Collapsed, Hidden)
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi từ chuỗi sang trạng thái hiển thị
    // Hiển thị phần tử khi chuỗi có nội dung, ẩn phần tử khi chuỗi trống
    public class StringToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ chuỗi sang Visibility
        // - value: chuỗi cần kiểm tra
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu giá trị đầu vào là kiểu chuỗi
            if (value is string stringValue)
            {
                // Nếu chuỗi có nội dung (không rỗng, null, hoặc chỉ có khoảng trắng) thì hiển thị
                // Ngược lại thì ẩn đi
                return !string.IsNullOrWhiteSpace(stringValue) ? Visibility.Visible : Visibility.Collapsed;
            }
            // Mặc định ẩn nếu không phải chuỗi
            return Visibility.Collapsed;
        }

        // Phương thức chuyển đổi ngược từ Visibility sang chuỗi
        // Không được triển khai vì thường không cần thiết
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
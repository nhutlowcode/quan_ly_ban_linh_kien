using System;                       // Cung cấp các kiểu dữ liệu cơ bản và ngoại lệ
using System.Globalization;         // Hỗ trợ xử lý thông tin văn hóa và định dạng
using System.Windows;               // Chứa enum Visibility (Visible, Collapsed, Hidden)
using System.Windows.Data;          // Chứa giao diện IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi giá trị Boolean sang Visibility với logic ngược
    // (true -> Collapsed, false -> Visible)
    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ Boolean sang Visibility
        // - value: giá trị Boolean đầu vào
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số bổ sung (không sử dụng trong converter này)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu value là kiểu bool
            if (value is bool boolValue)
            {
                // Đảo ngược logic thông thường:
                // - Nếu true: trả về Collapsed (ẩn phần tử)
                // - Nếu false: trả về Visible (hiển thị phần tử)
                return boolValue ? Visibility.Collapsed : Visibility.Visible;
            }

            // Nếu không phải bool, mặc định trả về Collapsed (ẩn phần tử)
            return Visibility.Collapsed;
        }

        // Phương thức chuyển đổi ngược từ Visibility sang Boolean
        // Không được triển khai trong converter này
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Thông báo rằng phương thức này không được hỗ trợ
            throw new NotImplementedException();
        }
    }
}
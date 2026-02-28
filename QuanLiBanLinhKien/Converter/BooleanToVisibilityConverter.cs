using System;                       // Cung cấp các lớp cơ bản của .NET
using System.Globalization;         // Hỗ trợ xử lý thông tin văn hóa và định dạng
using System.Windows;               // Cung cấp các lớp cơ bản của WPF
using System.Windows.Data;          // Chứa các lớp hỗ trợ data binding trong WPF

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi giữa kiểu Boolean và Visibility
    public class BooleanToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ Boolean sang Visibility
        // - value: giá trị Boolean đầu vào
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số bổ sung (không sử dụng ở đây)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu value là kiểu bool và có giá trị true
            bool flag = value is bool b && b;
            // Trả về Visible nếu true, ngược lại trả về Collapsed
            return flag ? Visibility.Visible : Visibility.Collapsed;
        }

        // Phương thức chuyển đổi ngược từ Visibility sang Boolean
        // - value: giá trị Visibility đầu vào
        // - targetType: kiểu dữ liệu đích (Boolean)
        // - parameter: tham số bổ sung (không sử dụng ở đây)
        // - culture: thông tin văn hóa
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu value là Visibility và bằng Visible
            // Trả về true nếu là Visible, ngược lại là false
            return value is Visibility v && v == Visibility.Visible;
        }
    }
}
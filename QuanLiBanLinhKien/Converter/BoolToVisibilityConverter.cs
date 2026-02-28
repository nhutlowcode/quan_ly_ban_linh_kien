using System;                       // Cung cấp các kiểu dữ liệu cơ bản và ngoại lệ
using System.Globalization;         // Hỗ trợ làm việc với các định dạng văn hóa khác nhau
using System.Windows;               // Chứa các lớp cơ sở của WPF, bao gồm Visibility
using System.Windows.Data;          // Chứa các interface binding dữ liệu như IValueConverter

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter dùng để chuyển đổi giá trị Boolean thành giá trị Visibility trong WPF
    public class BoolToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ Boolean sang Visibility
        // - value: giá trị nguồn (Boolean) cần chuyển đổi
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số bổ sung (không được sử dụng trong converter này)
        // - culture: thông tin về văn hóa và ngôn ngữ
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu value là kiểu bool và có giá trị true
            if (value is bool b && b)
                return Visibility.Visible;    // Nếu true thì hiển thị phần tử
            return Visibility.Collapsed;      // Nếu false hoặc không phải bool thì ẩn phần tử
        }

        // Phương thức chuyển đổi ngược từ Visibility sang Boolean
        // Trong converter này, phương thức không được triển khai
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Phát sinh ngoại lệ thông báo rằng phương thức chưa được triển khai
            // Điều này có nghĩa là converter này chỉ hỗ trợ chuyển đổi một chiều
            throw new NotImplementedException();
        }
    }
}
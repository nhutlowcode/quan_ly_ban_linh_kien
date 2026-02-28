using System;                       // Cung cấp các kiểu dữ liệu cơ bản và ngoại lệ
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.Windows;               // Chứa enum Visibility và các lớp cơ bản của WPF
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Comment: Converter để chuyển đổi bool thành Visibility
    // Nhưng không có code triển khai, có thể đã bị xóa hoặc chưa được phát triển


    // Converter: Chuyển đổi chuỗi rỗng/null thành trạng thái hiển thị
    // Được sử dụng để ẩn các phần tử UI khi không có dữ liệu
    public class NullOrEmptyStringToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ chuỗi sang Visibility
        // - value: chuỗi cần kiểm tra
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu giá trị đầu vào là string
            if (value is string s)
            {
                // Nếu chuỗi null, rỗng hoặc chỉ chứa khoảng trắng -> ẩn (Collapsed)
                // Ngược lại, nếu chuỗi có nội dung -> hiển thị (Visible)
                return string.IsNullOrWhiteSpace(s) ? Visibility.Collapsed : Visibility.Visible;
            }
            // Nếu giá trị không phải chuỗi, mặc định ẩn đi
            return Visibility.Collapsed;
        }

        // Phương thức chuyển đổi ngược không được triển khai
        // vì trong trường hợp này chỉ cần chuyển đổi một chiều
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
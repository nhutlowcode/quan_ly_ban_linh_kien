using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Windows;               // Chứa enum Visibility (Visible, Collapsed, Hidden)
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi chuỗi rỗng/null thành Visibility.Visible
    // Thường dùng để hiển thị thông báo "Không có dữ liệu" khi chuỗi rỗng
    public class StringEmptyToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ chuỗi sang Visibility
        // - value: chuỗi cần kiểm tra
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            // Nếu chuỗi null hoặc rỗng thì trả về Visible, ngược lại trả về Collapsed
            // Hiển thị placeholder khi không có dữ liệu
            return string.IsNullOrEmpty(value as string) ? Visibility.Visible : Visibility.Collapsed;
        }

        // Phương thức chuyển đổi ngược từ Visibility sang chuỗi
        // Không được triển khai vì không cần thiết trong trường hợp này
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Lớp converter chuyển đổi giá trị null thành Visibility.Visible
    // Tương tự StringEmptyToVisibilityConverter nhưng chỉ kiểm tra null
    public class NullValueToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ đối tượng sang Visibility
        // - value: đối tượng cần kiểm tra null
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            // Nếu giá trị là null thì trả về Visible, ngược lại trả về Collapsed
            // Hiển thị placeholder khi đối tượng không tồn tại
            return value == null ? Visibility.Visible : Visibility.Collapsed;
        }

        // Phương thức chuyển đổi ngược từ Visibility sang đối tượng
        // Không được triển khai vì không thể xác định đối tượng gốc
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
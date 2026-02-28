using System;                       // Cung cấp các kiểu dữ liệu cơ bản
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.Windows.Data;          // Chứa IValueConverter và Binding.DoNothing

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter so sánh hai chuỗi và trả về giá trị boolean
    // Thường dùng để kiểm tra các tùy chọn, lựa chọn RadioButton, v.v.
    public class StringEqualityToBoolConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ chuỗi sang boolean
        // - value: giá trị cần so sánh (từ binding source)
        // - parameter: giá trị cần so sánh với (thường được truyền vào từ XAML)
        // - targetType: kiểu dữ liệu đích (boolean)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Trả về true nếu cả hai giá trị không null và bằng nhau khi chuyển thành chuỗi
            // Ví dụ: RadioButton được chọn khi giá trị của nó khớp với giá trị hiện tại
            return value != null && parameter != null && value.ToString() == parameter.ToString();
        }

        // Phương thức chuyển đổi ngược từ boolean sang chuỗi
        // Sử dụng cho two-way binding
        // - value: giá trị boolean (ví dụ: RadioButton.IsChecked)
        // - parameter: giá trị cần trả về nếu boolean là true
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Nếu value là true, trả về parameter
            // Nếu value là false, không thay đổi binding source (DoNothing)
            // Hữu ích khi nhiều RadioButton được binding vào cùng một source
            return value != null && (bool)value ? parameter : Binding.DoNothing;
        }
    }
}
using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding
using System.Windows.Media;         // Chứa các lớp màu sắc và brush trong WPF

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi giá trị số thành màu sắc tương ứng
    // Dùng để trực quan hóa số liệu: dương -> xanh, âm -> đỏ
    public class NumberToColorConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ giá trị số sang màu sắc
        // - value: giá trị số cần chuyển đổi
        // - targetType: kiểu dữ liệu đích (Brush)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu giá trị đầu vào là kiểu double
            if (value is double doubleValue)
            {
                if (doubleValue > 0)
                    // Giá trị dương: trả về màu xanh lá (#4CAF50)
                    return new SolidColorBrush(Color.FromRgb(76, 175, 80));
                else if (doubleValue < 0)
                    // Giá trị âm: trả về màu đỏ (#F44336)
                    return new SolidColorBrush(Color.FromRgb(244, 67, 54));
            }
            // Giá trị bằng 0 hoặc không phải số: trả về màu xám (#616161)
            return new SolidColorBrush(Color.FromRgb(97, 97, 97));
        }

        // Phương thức chuyển đổi ngược từ màu sắc sang giá trị số
        // Không được triển khai vì việc xác định giá trị số từ màu sắc không rõ ràng
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
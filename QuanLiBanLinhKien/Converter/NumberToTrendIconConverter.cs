using System;                            // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Globalization;              // Cung cấp thông tin về văn hóa và định dạng
using System.Windows.Data;               // Chứa interface IValueConverter cho data binding
using MaterialDesignThemes.Wpf;          // Cung cấp các biểu tượng Material Design

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi giá trị số thành biểu tượng xu hướng
    // Sử dụng các icon từ thư viện Material Design
    public class NumberToTrendIconConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ giá trị số sang biểu tượng xu hướng
        // - value: giá trị số cần chuyển đổi
        // - targetType: kiểu dữ liệu đích (PackIconKind)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu giá trị đầu vào là kiểu double
            if (value is double doubleValue)
            {
                if (doubleValue > 0)
                    // Giá trị dương: hiển thị biểu tượng xu hướng tăng (mũi tên lên)
                    return PackIconKind.TrendingUp;
                else if (doubleValue < 0)
                    // Giá trị âm: hiển thị biểu tượng xu hướng giảm (mũi tên xuống)
                    return PackIconKind.TrendingDown;
            }
            // Giá trị bằng 0 hoặc không phải số: hiển thị biểu tượng trung tính (đường ngang)
            return PackIconKind.TrendingNeutral;
        }

        // Phương thức chuyển đổi ngược từ biểu tượng sang giá trị số
        // Không được triển khai vì việc xác định giá trị số từ biểu tượng không cần thiết
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.Windows;               // Chứa enum Visibility (Visible, Collapsed, Hidden)
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi từ số lượng 0 sang trạng thái hiển thị
    // Hiển thị phần tử khi số lượng là 0, ẩn phần tử khi số lượng khác 0
    public class ZeroCountToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ số lượng sang Visibility
        // - value: giá trị số lượng cần kiểm tra
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu giá trị là số nguyên và bằng 0
            if (value is int count && count == 0)
                return Visibility.Visible;    // Hiển thị phần tử nếu số lượng là 0
            return Visibility.Collapsed;      // Ẩn phần tử nếu số lượng khác 0 hoặc không phải số nguyên
        }

        // Phương thức chuyển đổi ngược từ Visibility sang số lượng
        // Không được triển khai vì thường không cần thiết
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
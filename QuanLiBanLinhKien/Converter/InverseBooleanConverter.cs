using System;                       // Cung cấp các kiểu dữ liệu cơ bản và lớp Exception
using System.Globalization;         // Cung cấp lớp CultureInfo cho xử lý đa ngôn ngữ
using System.Windows.Data;          // Chứa interface IValueConverter cần thiết cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter dùng để đảo ngược giá trị Boolean (true thành false và ngược lại)
    public class InverseBooleanConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ giá trị nguồn sang giá trị đích
        // - value: giá trị nguồn cần chuyển đổi (kiểu Boolean)
        // - targetType: kiểu dữ liệu đích (thường cũng là Boolean)
        // - parameter: tham số bổ sung (không dùng trong converter này)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu value là kiểu bool
            if (value is bool boolValue)
                return !boolValue;   // Trả về giá trị đảo ngược (true -> false, false -> true)
            return false;           // Nếu không phải bool, trả về false làm giá trị mặc định
        }

        // Phương thức chuyển đổi ngược từ giá trị đích về giá trị nguồn
        // Cũng thực hiện đảo ngược Boolean tương tự như phương thức Convert
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu value là kiểu bool
            if (value is bool boolValue)
                return !boolValue;   // Trả về giá trị đảo ngược
            return false;           // Giá trị mặc định nếu không phải bool
        }
    }
}
using System;                       // Cung cấp các kiểu dữ liệu và lớp cơ bản của .NET
using System.Collections;           // Chứa giao diện IEnumerable và các lớp liên quan đến collection
using System.Globalization;         // Hỗ trợ xử lý thông tin văn hóa và định dạng
using System.Linq;                  // Cung cấp các phương thức mở rộng LINQ như Any()
using System.Windows;               // Cung cấp lớp Visibility và các lớp cơ bản WPF khác
using System.Windows.Data;          // Chứa giao diện IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi từ tình trạng collection trống/không trống sang Visibility
    public class EmptyCollectionToVisibilityConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ collection/số lượng sang trạng thái hiển thị
        // - value: giá trị đầu vào (collection hoặc số nguyên)
        // - targetType: kiểu dữ liệu đích (Visibility)
        // - parameter: tham số tùy chọn ("Invert" để đảo ngược logic)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra xem có cần đảo ngược logic không
            bool invert = parameter as string == "Invert";
            bool isEmpty = true;

            // Kiểm tra nếu đầu vào là số nguyên (đại diện cho số lượng phần tử)
            if (value is int count)
            {
                isEmpty = count <= 0;  // Trống nếu số lượng <= 0
            }
            // Kiểm tra nếu đầu vào là một collection
            else if (value is IEnumerable collection)
            {
                isEmpty = !collection.Cast<object>().Any();  // Kiểm tra collection có phần tử nào không
            }

            // Xử lý kết quả dựa trên tham số invert
            if (invert)
                // Nếu đảo ngược: collection trống -> ẩn, không trống -> hiện
                return isEmpty ? Visibility.Collapsed : Visibility.Visible;
            else
                // Mặc định: collection trống -> hiện, không trống -> ẩn
                return isEmpty ? Visibility.Visible : Visibility.Collapsed;
        }

        // Phương thức chuyển đổi ngược (không được triển khai)
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Phương thức này không được hỗ trợ trong converter này
            throw new NotImplementedException();
        }
    }
}
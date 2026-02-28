using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Globalization;         // Cung cấp các lớp định dạng và chuyển đổi văn hóa
using System.Windows.Data;          // Chứa interface IValueConverter cho binding dữ liệu

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter dùng để chuyển đổi từ chỉ số (index) sang số hiển thị
    // Cho phép cộng thêm một giá trị offset tùy chỉnh
    public class NumberConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ chỉ số sang chuỗi số
        // - value: giá trị số nguyên cần chuyển đổi
        // - targetType: kiểu dữ liệu đích (thường là string)
        // - parameter: giá trị offset cần cộng thêm (tùy chọn)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Nếu value là số nguyên và có parameter là chuỗi có thể chuyển thành số nguyên
            if (value is int index && parameter is string offset && int.TryParse(offset, out int offsetValue))
            {
                // Cộng giá trị index với offset và chuyển thành chuỗi
                return (index + offsetValue).ToString();
            }

            // Nếu không có parameter hoặc parameter không hợp lệ:
            // - Nếu value là số nguyên: cộng thêm 1 (chuyển từ index 0-based sang 1-based)
            // - Nếu value không phải số nguyên: trả về "1" làm giá trị mặc định
            return (value is int i) ? (i + 1).ToString() : "1";
        }

        // Phương thức chuyển đổi ngược từ chuỗi số về chỉ số
        // Không được triển khai vì thường không cần thiết trong ngữ cảnh hiển thị số thứ tự
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
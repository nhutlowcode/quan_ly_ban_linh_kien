using System;                       // Cung cấp các kiểu dữ liệu cơ bản
using System.Globalization;         // Cung cấp CultureInfo để định dạng số theo ngôn ngữ và vùng
using System.Windows.Data;          // Cung cấp interface IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi giữa giá trị số và chuỗi định dạng tiền tệ
    // Ví dụ: 1000000 <-> 1,000,000
    public class MoneyFormatConverter : IValueConverter
    {
        // Chuyển đổi từ giá trị số sang chuỗi định dạng tiền tệ có dấu phân cách hàng nghìn
        // - value: giá trị số cần định dạng
        // - targetType: kiểu dữ liệu đích (thường là string)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa để định dạng số
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return string.Empty;  // Trả về chuỗi rỗng nếu giá trị là null

            // Thử chuyển đổi giá trị thành decimal
            if (decimal.TryParse(value.ToString(), out var number))
                return number.ToString("N0", culture);  // Định dạng số với dấu phân cách hàng nghìn (1,234,567)
                                                        // N0: số không có phần thập phân

            // Nếu không thể chuyển thành số, trả về giá trị nguyên bản dưới dạng chuỗi
            return value.ToString();
        }

        // Chuyển đổi ngược từ chuỗi định dạng tiền tệ sang giá trị số
        // - value: chuỗi định dạng tiền tệ (ví dụ: "1,000,000")
        // - targetType: kiểu dữ liệu đích (thường là decimal hoặc double)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Loại bỏ tất cả dấu phẩy trong chuỗi
            // Xử lý an toàn khi value là null bằng cách sử dụng null conditional operator (?.)
            var str = value?.ToString()?.Replace(",", "") ?? "";

            // Thử chuyển đổi chuỗi thành decimal
            if (decimal.TryParse(str, out var number))
                return number;  // Trả về giá trị số nếu chuyển đổi thành công

            // Trả về 0 nếu không thể chuyển đổi
            return 0;
        }
    }
}
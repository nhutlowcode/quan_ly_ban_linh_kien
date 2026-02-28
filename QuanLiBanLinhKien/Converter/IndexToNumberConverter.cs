using System;                       // Cung cấp các kiểu dữ liệu cơ bản và ngoại lệ
using System.Globalization;         // Hỗ trợ xử lý thông tin văn hóa và định dạng
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi từ chỉ số (index) sang số thứ tự hiển thị
    // Ví dụ: index 0 -> "1", index 1 -> "2", ...
    public class IndexToNumberConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ chỉ số (index) sang chuỗi số thứ tự
        // - value: giá trị chỉ số (index) cần chuyển đổi
        // - targetType: kiểu dữ liệu đích (thường là string)
        // - parameter: tham số bổ sung (không sử dụng trong converter này)
        // - culture: thông tin văn hóa (định dạng số, ngày tháng, ...)
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu value là kiểu int
            if (value is int index)
            {
                // Tăng index lên 1 và chuyển thành chuỗi
                // (vì index thường bắt đầu từ 0, nhưng số thứ tự hiển thị bắt đầu từ 1)
                return (index + 1).ToString();
            }
            // Nếu value không phải int, trả về "1" làm giá trị mặc định
            return "1";
        }

        // Phương thức chuyển đổi ngược từ chuỗi số thứ tự sang chỉ số
        // Không được triển khai vì thường không cần thiết trong ngữ cảnh hiển thị số thứ tự
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Báo lỗi nếu có code nào đó cố gắng sử dụng phương thức này
            throw new NotImplementedException();
        }
    }

    // Ghi chú: Các converter khác nên được tách ra files riêng
    // để tuân theo nguyên tắc Single Responsibility Principle
}
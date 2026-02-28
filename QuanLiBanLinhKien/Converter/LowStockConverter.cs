using System;                       // Cung cấp các kiểu dữ liệu cơ bản và lớp Exception
using System.Globalization;         // Cung cấp lớp CultureInfo cho xử lý đa ngôn ngữ
using System.Windows.Data;          // Chứa interface IValueConverter cần thiết cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter kiểm tra xem hàng tồn kho có ở mức thấp hay không
    // Định nghĩa "hàng tồn kho thấp" là khi số lượng > 0 và <= 5
    public class LowStockConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ số lượng tồn kho sang giá trị boolean
        // - value: giá trị số lượng tồn kho
        // - targetType: kiểu dữ liệu đích (thường là boolean)
        // - parameter: tham số bổ sung (không sử dụng trong converter này)
        // - culture: thông tin văn hóa và định dạng
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu giá trị đầu vào là kiểu int
            if (value is int tonKho)
            {
                // Trả về true nếu tồn kho > 0 và <= 5 (hàng tồn kho thấp)
                // Trả về false nếu tồn kho = 0 (hết hàng) hoặc > 5 (tồn kho đủ)
                return tonKho > 0 && tonKho <= 5;
            }
            // Trả về false nếu không phải kiểu int hoặc null
            return false;
        }

        // Phương thức chuyển đổi ngược từ boolean sang số lượng tồn kho
        // Không được triển khai vì không cần thiết trong trường hợp này
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Báo lỗi nếu có code nào đó cố gắng sử dụng phương thức này
            throw new NotImplementedException();
        }
    }
}
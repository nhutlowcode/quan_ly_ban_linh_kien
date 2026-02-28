using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Globalization;         // Cung cấp lớp CultureInfo cho xử lý đa ngôn ngữ
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi giữa tình trạng null/not null và giá trị boolean
    // Dùng để kiểm tra sự tồn tại của một đối tượng
    public class NotNullToBoolConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ đối tượng sang giá trị boolean
        // - value: đối tượng cần kiểm tra null
        // - targetType: kiểu dữ liệu đích (boolean)
        // - parameter: tham số tùy chọn ("Invert" để đảo ngược kết quả)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra xem có cần đảo ngược kết quả không
            bool invert = parameter as string == "Invert";

            // Kiểm tra đối tượng có giá trị (không phải null)
            bool isNotNull = value != null;

            // Trả về kết quả tùy thuộc vào tham số invert
            // - Nếu không đảo ngược: null -> false, not null -> true
            // - Nếu đảo ngược: null -> true, not null -> false
            return invert ? !isNotNull : isNotNull;
        }

        // Phương thức chuyển đổi ngược (không được triển khai)
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Phương thức này không được hỗ trợ vì không thể chuyển đổi
            // từ boolean ngược về đối tượng gốc
            throw new NotImplementedException();
        }
    }
}
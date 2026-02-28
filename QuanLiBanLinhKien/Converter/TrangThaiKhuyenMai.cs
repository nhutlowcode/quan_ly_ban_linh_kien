using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding
using System.Windows.Media;         // Chứa các lớp màu sắc và brush trong WPF

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi từ chuỗi trạng thái khuyến mãi sang màu sắc tương ứng
    // Giúp trực quan hóa các trạng thái khác nhau bằng màu sắc
    public class TrangThaiToColorConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ chuỗi trạng thái sang đối tượng Brush
        // - value: chuỗi trạng thái khuyến mãi
        // - targetType: kiểu dữ liệu đích (thường là Brush)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu giá trị đầu vào là kiểu chuỗi
            if (value is string trangThai)
            {
                // Chọn màu sắc dựa trên trạng thái khuyến mãi
                switch (trangThai)
                {
                    case "Đang diễn ra":
                        return new SolidColorBrush(Color.FromRgb(52, 168, 83)); // Màu xanh lá - khuyến mãi đang hoạt động
                    case "Sắp diễn ra":
                        return new SolidColorBrush(Color.FromRgb(26, 115, 232)); // Màu xanh dương - khuyến mãi sắp bắt đầu
                    case "Đã kết thúc":
                        return new SolidColorBrush(Color.FromRgb(95, 99, 104)); // Màu xám - khuyến mãi đã hết hạn
                    default:
                        return new SolidColorBrush(Color.FromRgb(234, 67, 53)); // Màu đỏ - trạng thái lỗi hoặc không xác định
                }
            }
            // Trả về màu xám làm giá trị mặc định nếu không phải chuỗi
            return new SolidColorBrush(Color.FromRgb(95, 99, 104)); // Màu xám mặc định
        }

        // Phương thức chuyển đổi ngược từ màu sắc sang chuỗi trạng thái
        // Không được triển khai vì không cần thiết trong trường hợp này
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
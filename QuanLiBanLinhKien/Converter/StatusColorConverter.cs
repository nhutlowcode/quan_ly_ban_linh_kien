using System;                       // Cung cấp các kiểu dữ liệu cơ bản và Exception
using System.Globalization;         // Cung cấp thông tin về văn hóa và định dạng
using System.Windows.Data;          // Chứa interface IValueConverter cho data binding
using System.Windows.Media;         // Chứa các lớp màu sắc như Color và SolidColorBrush

namespace QuanLiBanLinhKien.Converter
{
    // Lớp converter chuyển đổi chuỗi trạng thái thành màu sắc tương ứng
    // Giúp trực quan hóa các trạng thái khác nhau bằng màu sắc
    public class StatusColorConverter : IValueConverter
    {
        // Phương thức chuyển đổi từ chuỗi trạng thái sang đối tượng Brush
        // - value: chuỗi trạng thái đầu vào
        // - targetType: kiểu dữ liệu đích (thường là Brush)
        // - parameter: tham số bổ sung (không sử dụng)
        // - culture: thông tin văn hóa
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Lấy giá trị trạng thái từ đầu vào, nếu null thì mặc định là "Đã thanh toán"
            string status = (value as string) ?? "Đã thanh toán";

            // Sử dụng switch expression (C# 8.0+) để chọn màu dựa trên trạng thái
            return status switch
            {
                "Đã thanh toán" => new SolidColorBrush(Color.FromRgb(76, 175, 80)),  // Xanh lá - Đã hoàn thành
                "Chờ thanh toán" => new SolidColorBrush(Color.FromRgb(33, 150, 243)), // Xanh dương - Đang xử lý
                "Đã hủy" => new SolidColorBrush(Color.FromRgb(244, 67, 54)),         // Đỏ - Đã hủy/lỗi
                _ => new SolidColorBrush(Color.FromRgb(158, 158, 158))               // Xám - Trạng thái khác
            };
        }

        // Phương thức chuyển đổi ngược từ màu sắc sang chuỗi trạng thái
        // Không được triển khai vì không cần thiết trong trường hợp này
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
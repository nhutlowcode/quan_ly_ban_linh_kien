using QuanLiBanLinhKien.Models;          // Sử dụng các model trong ứng dụng
using System;                            // Sử dụng các kiểu dữ liệu cơ bản
using System.Collections.ObjectModel;    // Sử dụng ObservableCollection
using System.Globalization;              // Xử lý các vấn đề liên quan đến văn hóa
using System.Linq;                       // Sử dụng các phương thức LINQ
using System.Windows;                    // Sử dụng các lớp WPF cơ bản
using System.Windows.Data;               // Giao diện IValueConverter
using System.Windows.Media;              // Xử lý màu sắc và đồ họa

namespace QuanLiBanLinhKien.Converter
{
    // Converter này chuyển đổi giá trị null thành Visible, ngược lại thành Collapsed
    // Hữu ích để hiển thị thông báo "Không có dữ liệu" khi dữ liệu rỗng
    public class NullToVisibilityConverter2 : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Nếu giá trị là null thì hiện phần tử, ngược lại thì ẩn
            return value == null ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Ngược lại với NullToVisibilityConverter, converter này hiển thị khi giá trị không null
    // Thường dùng để hiển thị dữ liệu chính khi có dữ liệu
    public class NotNullToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Nếu giá trị không null thì hiện phần tử, ngược lại thì ẩn
            return value != null ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Chuyển tên đầy đủ thành chữ cái viết tắt
    // VD: "Nguyễn Văn A" -> "NA", "Trần B" -> "TB"
    public class NameInitialsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Kiểm tra nếu tên rỗng hoặc null
            if (value == null || !(value is string name) || string.IsNullOrWhiteSpace(name))
                return "?";

            // Tách tên thành các phần
            var parts = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return "?";

            // Nếu chỉ có một từ, lấy chữ cái đầu
            if (parts.Length == 1)
                return parts[0].Substring(0, 1).ToUpper();

            // Lấy chữ cái đầu của từ đầu tiên và từ cuối cùng
            return (parts.First().Substring(0, 1) + parts.Last().Substring(0, 1)).ToUpper();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Chuyển đổi loại khách hàng thành màu sắc tương ứng
    public class CustomerTypeColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Trả về màu xám nếu không có loại khách hàng
            if (value == null || !(value is string customerType))
                return new SolidColorBrush(Colors.Gray);

            // Trả về màu sắc tương ứng với từng loại khách hàng
            switch (customerType.ToLower().Trim())
            {
                case "khách hàng mới":
                    return new SolidColorBrush(Color.FromRgb(0x21, 0x96, 0xF3)); // Xanh dương
                case "khách hàng thường":
                    return new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50)); // Xanh lá
                case "khách hàng thân thiết":
                    return new SolidColorBrush(Color.FromRgb(0xFF, 0x98, 0x00)); // Cam
                case "khách hàng vip":
                    return new SolidColorBrush(Color.FromRgb(0xE9, 0x1E, 0x63)); // Hồng
                case "khách lẻ":
                    return new SolidColorBrush(Color.FromRgb(0x9E, 0x9E, 0x9E)); // Xám
                default:
                    return new SolidColorBrush(Color.FromRgb(0x9C, 0x27, 0xB0)); // Tím
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Chuyển đổi giá trị Boolean thành chuỗi "Hệ thống" hoặc "Tùy chỉnh"
    public class SystemTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return "Tùy chỉnh";

            bool isSystemType = (bool)value;
            return isSystemType ? "Hệ thống" : "Tùy chỉnh";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Chuyển đổi loại hệ thống thành màu sắc tương ứng
    public class SystemTypeColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return new SolidColorBrush(Colors.Black);

            // Kiểm tra nếu là Boolean
            if (value is bool isSystemType)
            {
                return isSystemType
                    ? new SolidColorBrush(Color.FromRgb(0x00, 0x96, 0x88)) // Xanh ngọc cho loại hệ thống
                    : new SolidColorBrush(Color.FromRgb(0x75, 0x75, 0x75)); // Xám đậm cho loại tùy chỉnh
            }

            // Nếu là String, xử lý theo giá trị chuỗi
            if (value is string strValue)
            {
                if (string.IsNullOrEmpty(strValue))
                    return new SolidColorBrush(Colors.Gray);

                // Xử lý các chuỗi có thể là "true", "false", "system", "custom", v.v.
                if (strValue.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                    strValue.Equals("system", StringComparison.OrdinalIgnoreCase))
                    return new SolidColorBrush(Color.FromRgb(0x00, 0x96, 0x88));
                else
                    return new SolidColorBrush(Color.FromRgb(0x75, 0x75, 0x75));
            }

            // Mặc định
            return new SolidColorBrush(Colors.Gray);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Tính tổng số lượng sản phẩm từ danh sách hóa đơn
    public class SumProductsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ObservableCollection<HoaDon> hoaDons)
            {
                int total = 0;
                foreach (var hoaDon in hoaDons)
                {
                    if (hoaDon.ChiTietHoaDons != null)
                    {
                        // Tính tổng số lượng sản phẩm trong tất cả chi tiết hóa đơn
                        total += hoaDon.ChiTietHoaDons.Sum(ct => ct.SoLuong);
                    }
                }
                return total;
            }
            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Tính tổng tiền từ danh sách hóa đơn
    public class SumTotalConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ObservableCollection<HoaDon> hoaDons)
            {
                decimal total = 0;
                foreach (var hoaDon in hoaDons)
                {
                    // Cộng dồn tổng tiền của tất cả hóa đơn
                    total += hoaDon.TongTien ?? 0;
                }
                return total;
            }
            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Chuyển đổi trạng thái hóa đơn thành màu sắc tương ứng
    public class InvoiceStatusColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string status)
            {
                switch (status?.ToLower())
                {
                    case "đã thanh toán":
                        return new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50)); // Xanh lá - Đã thanh toán
                    case "chờ thanh toán":
                        return new SolidColorBrush(Color.FromRgb(0xFF, 0x98, 0x00)); // Cam - Chờ thanh toán
                    case "đã hủy":
                        return new SolidColorBrush(Color.FromRgb(0xF4, 0x43, 0x36)); // Đỏ - Đã hủy
                    default:
                        return new SolidColorBrush(Color.FromRgb(0x9E, 0x9E, 0x9E)); // Xám - Trạng thái khác
                }
            }
            return new SolidColorBrush(Color.FromRgb(0x9E, 0x9E, 0x9E)); // Xám mặc định
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        
    }
}
using System;
using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace QuanLiBanLinhKien
{
    public class ItemIndexConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length >= 2 && values[1] is IList list && values[0] != null)
            {
                int index = list.IndexOf(values[0]);
                return (index + 1).ToString();
            }
            return "1";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
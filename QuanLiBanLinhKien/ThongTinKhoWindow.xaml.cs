using System.Windows;

namespace QuanLiBanLinhKien
{
    /// <summary>
    /// Interaction logic for ThongTinKhoWindow.xaml
    /// </summary>
    public partial class ThongTinKhoWindow : Window
    {
        public ThongTinKhoWindow()
        {
            InitializeComponent();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

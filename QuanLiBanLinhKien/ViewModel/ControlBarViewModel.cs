using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace QuanLiBanLinhKien.ViewModel
{
    public class ControlBarViewModel : BaseViewModel
    {
        #region commands
        public ICommand CloseWindowCommand { get; set; }
        public ICommand MaximizeWindowCommand { get; set; }
        public ICommand MinimizeWindowCommand { get; set; }
        public ICommand MouseMoveWindowCommand { get; set; }
        #endregion

        public ControlBarViewModel()
        {
            CloseWindowCommand = new RelayCommand<UserControl>((p) =>
            {
                Window window = Window.GetWindow(p);
                if (window != null)
                {
                    window.Close();
                }
            },
                (p) => p != null);

            MaximizeWindowCommand = new RelayCommand<UserControl>((p) =>
            {
                Window window = Window.GetWindow(p);
                if (window != null)
                {
                    if (window.WindowState == WindowState.Maximized)
                    {
                        window.WindowState = WindowState.Normal;
                    }
                    else
                    {
                        window.WindowState = WindowState.Maximized;
                    }
                }
            },
                (p) => {
                    Window window = Window.GetWindow(p);
                    // CanExecute logic


                    if (window == null || window.Name == "Login")
                        return false;

                    return true;
                });

            MinimizeWindowCommand = new RelayCommand<UserControl>((p) =>
            {
                Window window = Window.GetWindow(p);
                if (window != null)
                {
                    if (window.WindowState != WindowState.Minimized)
                    {
                        window.WindowState = WindowState.Minimized;
                    }
                    else
                    {
                        window.WindowState = WindowState.Normal;
                    }
                }
            },
                (p) => p != null);

            MouseMoveWindowCommand = new RelayCommand<UserControl>((p) =>
            {
                Window window = Window.GetWindow(p);
                if (window != null)
                {
                    window.DragMove();
                }
            },
                (p) => p != null);
        }
    }
}

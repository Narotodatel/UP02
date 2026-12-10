using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using UP02.Pages;

namespace UP02
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // Храним текущего авторизованного пользователя (null — если гость или не вошел)
        public static Users CurrentUser { get; set; }

        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new AuthPage());
        }

        // Обновляем отображение ФИО и кнопки выхода при каждом переходе между страницами
        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            if (e.Content is AuthPage)
            {
                FullNameTextBlock.Text = string.Empty;
                LogoutButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                LogoutButton.Visibility = Visibility.Visible;
                FullNameTextBlock.Text = CurrentUser != null ? CurrentUser.FullName : "Гость";
            }
        }

        // Выход из учетной записи на экран авторизации
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            CurrentUser = null;
            MainFrame.Navigate(new AuthPage());
        }
    }
}

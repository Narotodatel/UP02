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

namespace UP02.Pages
{
    /// <summary>
    /// Логика взаимодействия для OrdersPage.xaml
    /// </summary>
    public partial class OrdersPage : Page
    {
        private Users _currentUser;
        // Ссылка на открытое окно редактирования для защиты от дублирования
        private static OrderEditWindow _editWindow;

        public OrdersPage(Users user)
        {
            InitializeComponent();
            _currentUser = user;

            if (_currentUser != null)
            {
                TxtUserFio.Text = _currentUser.FullName;

                if (_currentUser.Roles != null && _currentUser.Roles.RoleName == "Администратор")
                {
                    AdminPanel.Visibility = Visibility.Visible;
                }
                else
                {
                    AdminPanel.Visibility = Visibility.Collapsed;
                }
            }

            LoadOrders();
        }

        public void LoadOrders()
        {
            try
            {
                var orders = Core.Context.Orders
                .Include("OrderStatuses")
                .Include("PickupPoints")
                .Include("OrderItems.Products")
                .OrderByDescending(o => o.OrderDate)
                .ToList();

                ListViewOrders.ItemsSource = orders;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки списка заказов: {ex.Message}",
                                "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Page_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (Visibility == Visibility.Visible)
            {
                LoadOrders();
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
        }

        private void BtnAddOrder_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void ListViewOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_currentUser?.Roles?.RoleName != "Администратор")
                return;

            if (ListViewOrders.SelectedItem is Orders selectedOrder)
            {
                OpenEditWindow(selectedOrder);
            }
        }

        private void OpenEditWindow(Orders order)
        {
            if (_editWindow != null && _editWindow.IsLoaded)
            {
                MessageBox.Show("Окно добавления или редактирования заказа уже открыто. Закройте его перед открытием нового.",
                                "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                _editWindow.Activate();
                return;
            }

            _editWindow = new OrderEditWindow(order);
            _editWindow.Closed += (s, args) =>
            {
                _editWindow = null;
                LoadOrders();
            };
            _editWindow.Show();
        }

        private void BtnDeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!(ListViewOrders.SelectedItem is Orders selectedOrder))
            {
                MessageBox.Show("Выберите заказ из списка для удаления.",
                                "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"Вы действительно хотите безвозвратно удалить заказ №{selectedOrder.OrderNumber}?",
                                         "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    var items = Core.Context.OrderItems.Where(oi => oi.OrderId == selectedOrder.OrderId).ToList();
                    foreach (var item in items)
                    {
                        Core.Context.OrderItems.Remove(item);
                    }

                    Core.Context.Orders.Remove(selectedOrder);
                    Core.Context.SaveChanges();

                    MessageBox.Show("Заказ успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadOrders();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось удалить заказ. Подробности: {ex.Message}",
                                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}

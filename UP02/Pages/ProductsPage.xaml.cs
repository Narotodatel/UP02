using System;
using System.IO;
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

namespace UP02.Pages
{
    /// <summary>
    /// Логика взаимодействия для ProductsPage.xaml
    /// </summary>
    public partial class ProductsPage : Page
    {
        public ProductsPage()
        {
            InitializeComponent();
            ConfigureAccessByRole();
        }

        private void ConfigureAccessByRole()
        {
            var user = MainWindow.CurrentUser;

            if (user == null || user.RoleId == 3)
            {
                FilterPanel.Visibility = Visibility.Collapsed;
                OrdersButton.Visibility = Visibility.Collapsed;
                AddProductButton.Visibility = Visibility.Collapsed;
                DeleteProductButton.Visibility = Visibility.Collapsed;
            }
            else if (user.RoleId == 2)
            {
                FilterPanel.Visibility = Visibility.Visible;
                OrdersButton.Visibility = Visibility.Visible;
            }

            else if (user.RoleId == 1)
            {
                FilterPanel.Visibility = Visibility.Visible;
                OrdersButton.Visibility = Visibility.Visible;
                AddProductButton.Visibility = Visibility.Visible;
                DeleteProductButton.Visibility = Visibility.Visible;
            }
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateProductsList();
        }

        private void FilterControls_Changed(object sender, EventArgs e)
        {
            if (IsLoaded)
            {
                UpdateProductsList();
            }
        }

        public void UpdateProductsList()
        {
            try
            {
                IEnumerable<Products> products = Core.Context.Products.ToList();

                string searchText = SearchTextBox?.Text?.Trim().ToLower() ?? string.Empty;
                if (!string.IsNullOrEmpty(searchText))
                {
                    string[] searchWords = searchText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                    products = products.Where(p =>
                    {
                        string combinedFields = string.Join(" ",
                            p.Article,
                            p.ProductName,
                            p.Description,
                            p.Categories?.CategoryName,
                            p.Manufacturers?.ManufacturerName,
                            p.Suppliers?.SupplierName,
                            p.Units?.UnitName).ToLower();

                        return searchWords.All(word => combinedFields.Contains(word));
                    });
                }

                if (DiscountFilterComboBox != null)
                {
                    switch (DiscountFilterComboBox.SelectedIndex)
                    {
                        case 1:
                            products = products.Where(p => p.Discount >= 0 && p.Discount < 12);
                            break;
                        case 2:
                            products = products.Where(p => p.Discount >= 12 && p.Discount < 19);
                            break;
                        case 3:
                            products = products.Where(p => p.Discount >= 19);
                            break;
                    }
                }

                if (SortComboBox != null)
                {
                    switch (SortComboBox.SelectedIndex)
                    {
                        case 1:
                            products = products.OrderBy(p => p.StockQuantity);
                            break;
                        case 2:
                            products = products.OrderByDescending(p => p.StockQuantity);
                            break;
                        case 3:
                            products = products.OrderBy(p => p.FinalPrice);
                            break;
                        case 4:
                            products = products.OrderByDescending(p => p.FinalPrice);
                            break;
                        case 5:
                            products = products.OrderBy(p => p.Discount);
                            break;
                        case 6:
                            products = products.OrderByDescending(p => p.Discount);
                            break;
                    }
                }

                ProductsListBox.ItemsSource = products.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось загрузить список товаров:\n{ex.Message}",
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            ProductEditWindow.OpenWindow(null, UpdateProductsList);
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (MainWindow.CurrentUser?.RoleId != 1)
            {
                return;
            }

            if (ProductsListBox.SelectedItem is Products selectedProduct)
            {
                ProductEditWindow.OpenWindow(selectedProduct, UpdateProductsList);
            }
        }

        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(ProductsListBox.SelectedItem is Products selectedProduct))
            {
                MessageBox.Show(
                    "Выберите товар в списке для удаления.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (selectedProduct.OrderItems.Any())
            {
                MessageBox.Show(
                    $"Товар «{selectedProduct.ProductName}» присутствует в заказах и не может быть удален.",
                    "Удаление запрещено",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            var confirm = MessageBox.Show(
                $"Вы действительно хотите безвозвратно удалить товар «{selectedProduct.ProductName}»?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm == MessageBoxResult.Yes)
            {
                try
                {
                    string oldImage = selectedProduct.ImagePath;

                    Core.Context.Products.Remove(selectedProduct);
                    Core.Context.SaveChanges();

                    if (!string.IsNullOrWhiteSpace(oldImage) &&
                        !Core.Context.Products.Any(p => p.ImagePath == oldImage))
                    {
                        string imageFullPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", oldImage);
                        if (File.Exists(imageFullPath))
                        {
                            File.Delete(imageFullPath);
                        }
                    }

                    UpdateProductsList();
                    MessageBox.Show("Товар успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Ошибка при удалении товара:\n{ex.Message}",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrdersPage(MainWindow.CurrentUser));
        }
    }
}

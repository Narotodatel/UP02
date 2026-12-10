using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
using System.Windows.Shapes;

namespace UP02.Pages
{
    /// <summary>
    /// Логика взаимодействия для ProductEditWindow.xaml
    /// </summary>
    public partial class ProductEditWindow : Window
    {
        // Флаг защиты от одновременного открытия нескольких окон редактирования
        private static bool _isOpen = false;

        private readonly Products _currentProduct;
        private readonly Action _onSavedCallback;
        private string _selectedSourceImagePath;

        private ProductEditWindow(Products product, Action onSavedCallback)
        {
            InitializeComponent();
            _currentProduct = product;
            _onSavedCallback = onSavedCallback;

            LoadComboBoxes();
            LoadProductData();
        }

        // Единственная точка входа для открытия окна (реализует защиту от дублирования)
        public static void OpenWindow(Products product, Action onSavedCallback)
        {
            if (_isOpen)
            {
                MessageBox.Show(
                    "Окно добавления или редактирования товара уже открыто. Завершите работу с ним перед открытием нового.",
                    "Действие заблокировано",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            _isOpen = true;
            var window = new ProductEditWindow(product, onSavedCallback);
            window.Show();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            _isOpen = false;
        }

        // Загрузка справочников в выпадающие списки
        private void LoadComboBoxes()
        {
            CategoryComboBox.ItemsSource = Core.Context.Categories.ToList();
            ManufacturerComboBox.ItemsSource = Core.Context.Manufacturers.ToList();
            SupplierComboBox.ItemsSource = Core.Context.Suppliers.ToList();
            UnitComboBox.ItemsSource = Core.Context.Units.ToList();
        }

        // Заполнение полей при редактировании или инициализация при добавлении
        private void LoadProductData()
        {
            if (_currentProduct == null)
            {
                Title = "Добавление нового товара";
                IdPanel.Visibility = Visibility.Collapsed;
                ProductImage.Source = new BitmapImage(new Uri("pack://application:,,,/Resources/picture.png"));
                DiscountTextBox.Text = "0";
                StockTextBox.Text = "0";
            }
            else
            {
                Title = $"Редактирование товара №{_currentProduct.ProductId}";
                IdPanel.Visibility = Visibility.Visible;
                IdTextBox.Text = _currentProduct.ProductId.ToString();

                ArticleTextBox.Text = _currentProduct.Article;
                NameTextBox.Text = _currentProduct.ProductName;
                CategoryComboBox.SelectedValue = _currentProduct.CategoryId;
                ManufacturerComboBox.SelectedValue = _currentProduct.ManufacturerId;
                SupplierComboBox.SelectedValue = _currentProduct.SupplierId;
                UnitComboBox.SelectedValue = _currentProduct.UnitId;
                PriceTextBox.Text = _currentProduct.Price.ToString("0.##");
                StockTextBox.Text = _currentProduct.StockQuantity.ToString();
                DiscountTextBox.Text = _currentProduct.Discount.ToString("0.##");
                DescriptionTextBox.Text = _currentProduct.Description;

                LoadImagePreview(_currentProduct.FullImagePath);
            }
        }

        // Отображение превью изображения без блокировки файла на диске
        private void LoadImagePreview(string path)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = path.StartsWith("/Resources")
                    ? new Uri("pack://application:,,," + path)
                    : new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                ProductImage.Source = bitmap;
            }
            catch
            {
                ProductImage.Source = new BitmapImage(new Uri("pack://application:,,,/Resources/picture.png"));
            }
        }

        // Выбор нового изображения с диска
        private void SelectImageButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите изображение товара",
                Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };

            if (dialog.ShowDialog() == true)
            {
                _selectedSourceImagePath = dialog.FileName;
                LoadImagePreview(_selectedSourceImagePath);
            }
        }

        // Масштабирование и сохранение фото размером 300x200 пикселей в папку Images
        private string SaveResizedImage(string sourcePath)
        {
            string imagesDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            if (!Directory.Exists(imagesDir))
            {
                Directory.CreateDirectory(imagesDir);
            }

            string newFileName = $"{Guid.NewGuid()}.jpg";
            string destPath = System.IO.Path.Combine(imagesDir, newFileName);

            var sourceBitmap = new BitmapImage();
            sourceBitmap.BeginInit();
            sourceBitmap.CacheOption = BitmapCacheOption.OnLoad;
            sourceBitmap.UriSource = new Uri(sourcePath, UriKind.Absolute);
            sourceBitmap.EndInit();

            // Ограничение размера фото: 300x200 пикселей
            var resizedVisual = new DrawingVisual();
            using (DrawingContext dc = resizedVisual.RenderOpen())
            {
                dc.DrawImage(sourceBitmap, new Rect(0, 0, 300, 200));
            }

            var renderBitmap = new RenderTargetBitmap(300, 200, 96, 96, PixelFormats.Pbgra32);
            renderBitmap.Render(resizedVisual);

            var encoder = new JpegBitmapEncoder { QualityLevel = 90 };
            encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

            using (var fileStream = new FileStream(destPath, FileMode.Create))
            {
                encoder.Save(fileStream);
            }

            return newFileName;
        }

        // Валидация полей и сохранение в БД
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleTextBox.Text.Trim();
            string name = NameTextBox.Text.Trim();

            if (string.IsNullOrEmpty(article) || string.IsNullOrEmpty(name))
            {
                MessageBox.Show(
                    "Поля «Артикул» и «Наименование товара» обязательны для заполнения.",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (CategoryComboBox.SelectedValue == null ||
                ManufacturerComboBox.SelectedValue == null ||
                SupplierComboBox.SelectedValue == null ||
                UnitComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите категорию, производителя, поставщика и единицу измерения из выпадающих списков.",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Проверка цены (поддержка точки и запятой, запрет отрицательных значений)
            string priceRaw = PriceTextBox.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(priceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price) || price < 0)
            {
                MessageBox.Show(
                    "Укажите корректную неотрицательную стоимость товара (например: 15000 или 15000.50).",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Проверка остатка на складе (целое неотрицательное число)
            if (!int.TryParse(StockTextBox.Text.Trim(), out int stock) || stock < 0)
            {
                MessageBox.Show(
                    "Количество на складе должно быть целым неотрицательным числом.",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Проверка скидки
            string discountRaw = DiscountTextBox.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(discountRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show(
                    "Размер действующей скидки должен быть числом от 0 до 100%.",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Проверка уникальности артикула
                int currentId = _currentProduct?.ProductId ?? 0;
                if (Core.Context.Products.Any(p => p.Article == article && p.ProductId != currentId))
                {
                    MessageBox.Show(
                        $"Товар с артикулом «{article}» уже существует в базе данных.",
                        "Ошибка уникальности",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                Products targetProduct = _currentProduct;
                if (targetProduct == null)
                {
                    targetProduct = new Products();
                    Core.Context.Products.Add(targetProduct);
                }
                targetProduct.Article = article;
                targetProduct.ProductName = name;
                targetProduct.CategoryId = (int)CategoryComboBox.SelectedValue;
                targetProduct.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
                targetProduct.SupplierId = (int)SupplierComboBox.SelectedValue;
                targetProduct.UnitId = (int)UnitComboBox.SelectedValue;
                targetProduct.Price = Math.Round(price, 2);
                targetProduct.StockQuantity = stock;
                targetProduct.Discount = Math.Round(discount, 2);
                targetProduct.Description = DescriptionTextBox.Text.Trim();
                // Если выбрано новое изображение — сохраняем его (300x200) и удаляем старое
                if (!string.IsNullOrEmpty(_selectedSourceImagePath))
                {
                    string oldFileName = targetProduct.ImagePath;
                    string savedFileName = SaveResizedImage(_selectedSourceImagePath);
                    targetProduct.ImagePath = savedFileName;
                    if (!string.IsNullOrWhiteSpace(oldFileName) &&
                    !Core.Context.Products.Any(p => p.ImagePath == oldFileName && p.ProductId != targetProduct.ProductId))
                    {
                        string oldFullPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", oldFileName);
                        if (File.Exists(oldFullPath))
                        {
                            File.Delete(oldFullPath);
                        }
                    }
                }
                Core.Context.SaveChanges();
                _onSavedCallback?.Invoke();
                MessageBox.Show("Данные товара успешно сохранены.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                $"Ошибка при сохранении товара:\n{ex.Message}",
                "Ошибка базы данных",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            }
        }
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}

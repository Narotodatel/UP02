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
using System.Windows.Shapes;

namespace UP02.Pages
{
    /// <summary>
    /// Логика взаимодействия для OrderEditWindow.xaml
    /// </summary>
    public partial class OrderEditWindow : Window
    {
        private Orders _currentOrder;
        private bool _isEditMode;

        public OrderEditWindow(Orders order)
        {
            InitializeComponent();
            LoadComboBoxes();

            if (order != null)
            {
                _currentOrder = order;
                _isEditMode = true;
                Title = $"Редактирование заказа №{order.OrderNumber}";
                FillOrderData();
            }
            else
            {
                _currentOrder = new Orders();
                _isEditMode = false;
                Title = "Добавление нового заказа";

                int nextNumber = Core.Context.Orders.Any()
                    ? Core.Context.Orders.Max(o => o.OrderNumber) + 1
                    : 1;
                TxtOrderNumber.Text = nextNumber.ToString();
                DpOrderDate.SelectedDate = DateTime.Today;
                DpDeliveryDate.SelectedDate = DateTime.Today.AddDays(3);
            }
        }

        private void LoadComboBoxes()
        {
            CmbStatus.ItemsSource = Core.Context.OrderStatuses.ToList();
            CmbPickupPoint.ItemsSource = Core.Context.PickupPoints.ToList();
        }

        private void FillOrderData()
        {
            TxtOrderNumber.Text = _currentOrder.OrderNumber.ToString();
            CmbStatus.SelectedValue = _currentOrder.StatusId;
            CmbPickupPoint.SelectedValue = _currentOrder.PickupPointId;
            DpOrderDate.SelectedDate = _currentOrder.OrderDate;
            DpDeliveryDate.SelectedDate = _currentOrder.DeliveryDate;

            if (_currentOrder.OrderItems != null && _currentOrder.OrderItems.Any())
            {
                var itemsList = _currentOrder.OrderItems
                    .Select(oi => $"{oi.Products.Article}, {oi.Quantity}");
                TxtOrderArticles.Text = string.Join(", ", itemsList);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtOrderNumber.Text.Trim(), out int orderNumber) || orderNumber <= 0)
            {
                MessageBox.Show("Введите корректный положительный номер заказа.",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Проверка уникальности номера заказа (в БД стоит ограничение UNIQUE)
            bool numberExists = Core.Context.Orders.Any(o => o.OrderNumber == orderNumber && o.OrderId != _currentOrder.OrderId);
            if (numberExists)
            {
                MessageBox.Show($"Заказ с номером {orderNumber} уже существует. Укажите другой номер.",
                                "Дублирование номера", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (CmbStatus.SelectedValue == null)
            {
                MessageBox.Show("Выберите статус заказа из выпадающего списка.",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (CmbPickupPoint.SelectedValue == null)
            {
                MessageBox.Show("Выберите адрес пункта выдачи из выпадающего списка.",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (DpOrderDate.SelectedDate == null || DpDeliveryDate.SelectedDate == null)
            {
                MessageBox.Show("Укажите дату заказа и дату выдачи.",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (DpDeliveryDate.SelectedDate < DpOrderDate.SelectedDate)
            {
                MessageBox.Show("Дата выдачи не может быть раньше даты заказа.",
                                "Ошибка логики дат", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Разбор строки артикулов формата "Артикул, Количество, Артикул, Количество"
            var parsedItems = new List<OrderItems>();
            if (!string.IsNullOrWhiteSpace(TxtOrderArticles.Text))
            {
                var tokens = TxtOrderArticles.Text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                  .Select(t => t.Trim())
                                                  .ToArray();

                if (tokens.Length % 2 != 0)
                {
                    MessageBox.Show("Неверный формат состава заказа. Указывайте пары через запятую: Артикул, Количество (например: А112Т4, 2).",
                                    "Ошибка формата", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                for (int i = 0; i < tokens.Length; i += 2)
                {
                    string article = tokens[i];
                    if (!int.TryParse(tokens[i + 1], out int qty) || qty <= 0)
                    {
                        MessageBox.Show($"Некорректное количество для артикула «{article}». Укажите целое положительное число.",
                                        "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var product = Core.Context.Products.FirstOrDefault(p => p.Article == article);
                    if (product == null)
                    {
                        MessageBox.Show($"Товар с артикулом «{article}» не найден в базе данных.",
                                        "Товар не найден", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    parsedItems.Add(new OrderItems
                    {
                        ProductId = product.ProductId,
                        Quantity = qty
                    });
                }
            }

            try
            {
                _currentOrder.OrderNumber = orderNumber;
                _currentOrder.StatusId = (int)CmbStatus.SelectedValue;
                _currentOrder.PickupPointId = (int)CmbPickupPoint.SelectedValue;
                _currentOrder.OrderDate = DpOrderDate.SelectedDate.Value;
                _currentOrder.DeliveryDate = DpDeliveryDate.SelectedDate.Value;

                if (!_isEditMode)
                {
                    // Поле PickupCode является обязательным (NOT NULL) в таблице Orders
                    _currentOrder.PickupCode = new Random().Next(100, 999);
                    Core.Context.Orders.Add(_currentOrder);
                }
                else
                {
                    var oldItems = Core.Context.OrderItems.Where(oi => oi.OrderId == _currentOrder.OrderId).ToList();
                    foreach (var old in oldItems)
                    {
                        Core.Context.OrderItems.Remove(old);
                    }
                }

                Core.Context.SaveChanges();

                foreach (var item in parsedItems)
                {
                    item.OrderId = _currentOrder.OrderId;
                    Core.Context.OrderItems.Add(item);
                }
                Core.Context.SaveChanges();

                MessageBox.Show("Данные заказа успешно сохранены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении заказа: {ex.Message}",
                                "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

}

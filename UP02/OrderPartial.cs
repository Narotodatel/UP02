using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UP02
{
    public partial class Orders
    {
        // Формируем строку артикулов заказа (например: "А112Т4, 2, G843H5, 2")
        public string OrderArticleText
        {
            get
            {
                if (OrderItems == null || !OrderItems.Any())
                {
                    return $"Заказ №{OrderNumber}";
                }

                var parts = OrderItems.Select(oi => $"{oi.Products.Article}, {oi.Quantity}");
                return string.Join(", ", parts);
            }
        }

        // Форматированные даты заказа и доставки
        public string OrderDateText => $"Дата заказа: {OrderDate:dd.MM.yyyy}";
        public string DeliveryDateText => $"Дата доставки:\n{DeliveryDate:dd.MM.yyyy}";
    }
}

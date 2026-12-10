using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace UP02
{
    public partial class Products
    {
        // Путь к фото товара или заглушке picture.png из ресурсов
        public string FullImagePath
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(ImagePath))
                {
                    string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", ImagePath);
                    if (File.Exists(localPath))
                    {
                        return localPath;
                    }
                }
                return "/Resources/picture.png";
            }
        }

        // Итоговая цена с учетом скидки
        public decimal FinalPrice
        {
            get
            {
                if (Discount > 0)
                {
                    return Price * (1 - Discount / 100m);
                }
                return Price;
            }
        }

        // Видимость старой перечеркнутой цены
        public Visibility OldPriceVisibility => Discount > 0 ? Visibility.Visible : Visibility.Collapsed;

        // Текстовое отображение старой и итоговой цены
        public string OldPriceText => Discount > 0 ? $"{Price:N2} руб." : string.Empty;
        public string FinalPriceText => $"{FinalPrice:N2} руб.";

        // Цвет фона карточки: серый при остатке 0, #483D8B при скидке > 15%, иначе белый
        public Brush RowBackground
        {
            get
            {
                if (StockQuantity == 0)
                {
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D3D3D3"));
                }
                if (Discount > 15)
                {
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#483D8B"));
                }
                return Brushes.White;
            }
        }

        // Цвет обычного текста (белый на темном фоне #483D8B, иначе черный)
        public Brush RowForeground
        {
            get
            {
                if (StockQuantity > 0 && Discount > 15)
                {
                    return Brushes.White;
                }
                return Brushes.Black;
            }
        }

        // Цвет итоговой цены: по заданию — черный (на темном фоне делаем светлым только если нужно, но строго по ТЗ — Black)
        public Brush FinalPriceForeground => Brushes.Black;
    }
}

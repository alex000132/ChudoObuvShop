using ChudoObuv.Data;
using ChudoObuv.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace ChudoObuv.Pages
{
    public partial class ProductDetailsPage : Page
    {
        private readonly int _productId;
        private readonly decimal _finalPrice;
        private readonly int? _targetOrderIdForAdmin;
        private Product? _product;
        private List<SizeOption> _availableOptions = new();

        private class SizeOption
        {
            public int ProductItemId { get; set; }
            public decimal SizeValue { get; set; }
            public int StockQuantity { get; set; }
            public string Display => $"Размер {SizeValue:0.#} (в наличии: {StockQuantity} шт.)";
        }

        public ProductDetailsPage(int productId, decimal finalPrice, int? targetOrderIdForAdmin = null)
        {
            InitializeComponent();
            _productId = productId;
            _finalPrice = finalPrice;
            _targetOrderIdForAdmin = targetOrderIdForAdmin;

            if (_targetOrderIdForAdmin.HasValue)
            {
                GoToOrderButton.Visibility = Visibility.Collapsed;
                AddToOrderButton.Content = $"Добавить в заказ №{_targetOrderIdForAdmin.Value}";
            }
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                using var context = new ChudoObuvContext();
                _product = context.Products
                    .Include(p => p.Category)
                    .Include(p => p.Manufacturer)
                    .Include(p => p.ProductItems)
                        .ThenInclude(pi => pi.Size)
                    .FirstOrDefault(p => p.ProductId == _productId);

                if (_product == null)
                {
                    MessageBox.Show("Товар не найден в базе данных.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    NavigationService?.GoBack();
                    return;
                }

                ProductNameText.Text = _product.ProductName;
                ManufacturerText.Text = $"Производство: {_product.Manufacturer.ManufacturerName}";
                CategoryText.Text = $"Категория: {_product.Category.CategoryName}";
                PriceText.Text = $"Цена со скидкой: {_finalPrice:N2} руб.";
                CompositionText.Text = _product.Composition ?? "-";
                DescriptionText.Text = _product.Description ?? "-";

                var allSizes = _product.ProductItems
                    .Select(pi => pi.Size.SizeValue)
                    .OrderBy(s => s)
                    .Select(s => s.ToString("0.#"));
                AllSizesText.Text = string.Join(", ", allSizes);

                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string imgPath = string.IsNullOrWhiteSpace(_product.ImageFileName)
                    ? string.Empty
                    : Path.Combine(baseDir, "Images", _product.ImageFileName);
                if (!File.Exists(imgPath))
                    imgPath = Path.Combine(baseDir, "Images", "picture.png");

                if (File.Exists(imgPath))
                    ProductImage.Source = new BitmapImage(new Uri(imgPath));

                _availableOptions = _product.ProductItems
                    .Where(pi => pi.StockQuantity > 0)
                    .OrderBy(pi => pi.Size.SizeValue)
                    .Select(pi => new SizeOption
                    {
                        ProductItemId = pi.ProductItemId,
                        SizeValue = pi.Size.SizeValue,
                        StockQuantity = pi.StockQuantity
                    })
                    .ToList();

                AvailableSizesComboBox.ItemsSource = _availableOptions;
                AvailableSizesComboBox.DisplayMemberPath = "Display";

                if (_availableOptions.Any())
                {
                    AvailableSizesComboBox.SelectedIndex = 0;
                }
                else
                {
                    AvailableStockText.Text = "Нет доступных для заказа размеров.";
                    AddToOrderButton.IsEnabled = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки карточки товара:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AvailableSizesComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AvailableSizesComboBox.SelectedItem is SizeOption opt)
                AvailableStockText.Text = $"Доступно на складе: {opt.StockQuantity} пар";
        }

        private void QuantityTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void AddToOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (_product == null || AvailableSizesComboBox.SelectedItem is not SizeOption selectedSize)
            {
                MessageBox.Show("Выберите доступный размер обуви из списка.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QuantityTextBox.Text.Trim(), out int qty) || qty <= 0)
            {
                MessageBox.Show("Некорректное количество.\nВведите целое положительное число больше нуля.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (_targetOrderIdForAdmin.HasValue)
            {
                AddDirectlyToExistingOrder(_targetOrderIdForAdmin.Value, selectedSize.ProductItemId, qty);
                return;
            }

            int alreadyInCart = AppSession.CurrentCart
                .Where(c => c.ProductItemId == selectedSize.ProductItemId)
                .Sum(c => c.Quantity);

            if (qty + alreadyInCart > selectedSize.StockQuantity)
            {
                MessageBox.Show(
                    $"Недостаточно товара на складе.\nДоступно: {selectedSize.StockQuantity} шт. (в вашем заказе уже: {alreadyInCart} шт.).\nУменьшите количество.",
                    "Превышение остатка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var existing = AppSession.CurrentCart.FirstOrDefault(c => c.ProductItemId == selectedSize.ProductItemId);
            if (existing != null)
            {
                existing.Quantity += qty;
            }
            else
            {
                AppSession.CurrentCart.Add(new CartItem
                {
                    ProductItemId = selectedSize.ProductItemId,
                    ProductName = _product.ProductName,
                    ManufacturerName = _product.Manufacturer.ManufacturerName,
                    SizeValue = selectedSize.SizeValue,
                    Quantity = qty,
                    UnitPrice = _finalPrice
                });
            }

            if (Application.Current.MainWindow is MainWindow mw)
                mw.UpdateHeaderState();

            MessageBox.Show(
                $"Позиция «{_product.ProductName}» (размер {selectedSize.SizeValue:0.#}, {qty} шт.) добавлена в заказ.",
                "Информация",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void AddDirectlyToExistingOrder(int orderId, int productItemId, int qty)
        {
            try
            {
                using var context = new ChudoObuvContext();
                var item = context.ProductItems.FirstOrDefault(pi => pi.ProductItemId == productItemId);
                if (item == null || item.StockQuantity < qty)
                {
                    MessageBox.Show("Недостаточно товара на складе для добавления в заказ.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var existingOrderItem = context.OrderItems
                    .FirstOrDefault(oi => oi.OrderId == orderId && oi.ProductItemId == productItemId);

                if (existingOrderItem != null)
                {
                    existingOrderItem.Quantity += qty;
                }
                else
                {
                    context.OrderItems.Add(new OrderItem
                    {
                        OrderId = orderId,
                        ProductItemId = productItemId,
                        Quantity = qty,
                        UnitPrice = _finalPrice
                    });
                }

                item.StockQuantity -= qty;
                context.SaveChanges();

                MessageBox.Show($"Позиция успешно добавлена в заказ №{orderId}.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления позиции:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GoToOrderButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new OrderCheckoutPage());
        }
    }
}

using ChudoObuv.Data;
using ChudoObuv.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ChudoObuv.Pages
{
    public partial class OrdersManagementPage : Page
    {
        private List<Order> _orders = new();

        public OrdersManagementPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (AppSession.IsAdmin)
            {
                AdminEditPanel.Visibility = Visibility.Visible;
                AdminDeleteItemColumn.Visibility = Visibility.Visible;
            }
            LoadOrders();
        }

        private void LoadOrders(int? selectOrderId = null)
        {
            try
            {
                using var context = new ChudoObuvContext();
                _orders = context.Orders
                    .Include(o => o.User)
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.ProductItem)
                            .ThenInclude(pi => pi.Product)
                                .ThenInclude(p => p.Manufacturer)
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.ProductItem)
                            .ThenInclude(pi => pi.Size)
                    .OrderByDescending(o => o.OrderDate)
                    .ThenByDescending(o => o.OrderId)
                    .ToList();

                OrdersDataGrid.ItemsSource = _orders;

                if (selectOrderId.HasValue)
                {
                    OrdersDataGrid.SelectedItem = _orders.FirstOrDefault(o => o.OrderId == selectOrderId.Value);
                }
                else if (_orders.Any())
                {
                    OrdersDataGrid.SelectedIndex = 0;
                }
                else
                {
                    OrderDetailsHeader.Text = "Список заказов пуст";
                    OrderItemsDataGrid.ItemsSource = null;
                    OrderTotalText.Text = "Итоговая сумма по заказу: 0.00 руб.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem is Order selectedOrder)
            {
                OrderDetailsHeader.Text = $"Состав заказа №{selectedOrder.OrderId} ({selectedOrder.User.FullName})";
                OrderDatePicker.SelectedDate = selectedOrder.OrderDate;
                OrderItemsDataGrid.ItemsSource = selectedOrder.OrderItems.ToList();
                OrderTotalText.Text = $"Итоговая сумма по заказу: {selectedOrder.TotalAmount:N2} руб.";
            }
        }

        private void NewOrder_Click(object sender, RoutedEventArgs e)
        {
            AppSession.CurrentCart.Clear();
            NavigationService?.Navigate(new CatalogPage());
        }

        private void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem is not Order selectedOrder)
            {
                MessageBox.Show("Выберите заказ для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Вы действительно хотите удалить заказ №{selectedOrder.OrderId} клиента {selectedOrder.User.FullName}?\nТоварные позиции будут возвращены на склад. Операция необратима.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using var context = new ChudoObuvContext();
                var dbOrder = context.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefault(o => o.OrderId == selectedOrder.OrderId);

                if (dbOrder != null)
                {
                    foreach (var item in dbOrder.OrderItems)
                    {
                        var productItem = context.ProductItems.FirstOrDefault(pi => pi.ProductItemId == item.ProductItemId);
                        if (productItem != null) productItem.StockQuantity += item.Quantity;
                    }

                    context.Orders.Remove(dbOrder);
                    context.SaveChanges();
                }

                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления заказа:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveDate_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem is not Order selectedOrder || !OrderDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите заказ и корректную дату.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var context = new ChudoObuvContext();
                var dbOrder = context.Orders.FirstOrDefault(o => o.OrderId == selectedOrder.OrderId);
                if (dbOrder != null)
                {
                    dbOrder.OrderDate = OrderDatePicker.SelectedDate.Value.Date;
                    context.SaveChanges();
                    MessageBox.Show("Дата заказа обновлена.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadOrders(dbOrder.OrderId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения даты:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddProductToOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem is not Order selectedOrder)
            {
                MessageBox.Show("Выберите заказ из списка слева.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            NavigationService?.Navigate(new CatalogPage(selectedOrder.OrderId));
        }

        private void DeleteOrderItem_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem is not Order selectedOrder) return;
            if ((sender as FrameworkElement)?.DataContext is not OrderItem itemToDelete) return;

            var confirm = MessageBox.Show(
                "Удалить выбранную позицию из заказа? Остаток товара будет возвращён на склад.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using var context = new ChudoObuvContext();
                var dbItem = context.OrderItems.FirstOrDefault(oi => oi.OrderItemId == itemToDelete.OrderItemId);
                if (dbItem != null)
                {
                    var stockItem = context.ProductItems.FirstOrDefault(pi => pi.ProductItemId == dbItem.ProductItemId);
                    if (stockItem != null) stockItem.StockQuantity += dbItem.Quantity;

                    context.OrderItems.Remove(dbItem);
                    context.SaveChanges();
                }

                LoadOrders(selectedOrder.OrderId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления позиции:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

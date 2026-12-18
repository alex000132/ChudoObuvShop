using ChudoObuv.Data;
using ChudoObuv.Models;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ChudoObuv.Pages
{
    public partial class OrderCheckoutPage : Page
    {
        public OrderCheckoutPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (AppSession.IsManager || AppSession.IsAdmin)
            {
                ClientSelectorPanel.Visibility = Visibility.Visible;
                using var context = new ChudoObuvContext();
                var clients = context.Users.OrderBy(u => u.LastName).ToList();
                ClientComboBox.ItemsSource = clients;
                ClientComboBox.SelectedItem = clients.FirstOrDefault(u => u.UserId == AppSession.CurrentUser?.UserId)
                                              ?? clients.FirstOrDefault();
            }

            RefreshGrid();
        }

        private void RefreshGrid()
        {
            CartDataGrid.ItemsSource = null;
            CartDataGrid.ItemsSource = AppSession.CurrentCart;
            decimal sum = AppSession.CurrentCart.Sum(i => i.TotalPrice);
            TotalSumText.Text = $"Итоговая сумма: {sum:N2} руб.";

            if (Application.Current.MainWindow is MainWindow mw)
                mw.UpdateHeaderState();
        }

        private void DecreaseQty_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is CartItem item)
            {
                if (item.Quantity > 1) item.Quantity--;
                else AppSession.CurrentCart.Remove(item);
                RefreshGrid();
            }
        }

        private void IncreaseQty_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is CartItem item)
            {
                using var context = new ChudoObuvContext();
                var stock = context.ProductItems.FirstOrDefault(pi => pi.ProductItemId == item.ProductItemId)?.StockQuantity ?? 0;
                if (item.Quantity + 1 > stock)
                {
                    MessageBox.Show($"На складе доступно только {stock} пар данного размера.", "Ограничение остатка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                item.Quantity++;
                RefreshGrid();
            }
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is CartItem item)
            {
                AppSession.CurrentCart.Remove(item);
                RefreshGrid();
            }
        }

        private void CancelOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!AppSession.CurrentCart.Any())
            {
                NavigationService?.GoBack();
                return;
            }

            var result = MessageBox.Show(
                "Вы действительно хотите отказаться от заказа и очистить все выбранные позиции?\nЭто действие необратимо.",
                "Подтверждение отмены",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                AppSession.CurrentCart.Clear();
                RefreshGrid();
                NavigationService?.Navigate(new CatalogPage());
            }
        }

        private void ConfirmOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!AppSession.IsAuthorized)
            {
                MessageBox.Show("Для оформления заказа необходимо войти в систему.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!AppSession.CurrentCart.Any())
            {
                MessageBox.Show("В заказе нет ни одной товарной позиции.\nВыберите модели и размеры в каталоге.", "Пустой заказ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int clientUserId = (AppSession.IsManager || AppSession.IsAdmin) && ClientComboBox.SelectedItem is User selectedClient
                ? selectedClient.UserId
                : AppSession.CurrentUser!.UserId;

            try
            {
                using var context = new ChudoObuvContext();
                using var transaction = context.Database.BeginTransaction();

                var order = new Order
                {
                    OrderDate = DateTime.Today,
                    UserId = clientUserId
                };
                context.Orders.Add(order);
                context.SaveChanges();

                foreach (var cartItem in AppSession.CurrentCart)
                {
                    var dbItem = context.ProductItems.FirstOrDefault(pi => pi.ProductItemId == cartItem.ProductItemId);
                    if (dbItem == null || dbItem.StockQuantity < cartItem.Quantity)
                    {
                        transaction.Rollback();
                        MessageBox.Show(
                            $"Товар «{cartItem.ProductName}» (размер {cartItem.SizeValue:0.#}) закончился на складе.\nСкорректируйте количество в заказе.",
                            "Ошибка оформления",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        return;
                    }

                    dbItem.StockQuantity -= cartItem.Quantity;
                    context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.OrderId,
                        ProductItemId = cartItem.ProductItemId,
                        Quantity = cartItem.Quantity,
                        UnitPrice = cartItem.UnitPrice
                    });
                }

                context.SaveChanges();
                transaction.Commit();

                AppSession.CurrentCart.Clear();
                RefreshGrid();

                MessageBox.Show($"Заказ №{order.OrderId} от {order.OrderDate:dd.MM.yyyy} успешно оформлен!", "Заказ оформлен", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService?.Navigate(new CatalogPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении заказа:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

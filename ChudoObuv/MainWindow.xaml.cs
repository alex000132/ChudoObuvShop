using ChudoObuv.Models;
using ChudoObuv.Pages;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ChudoObuv
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            UpdateHeaderState();
            MainFrame.Navigate(new CatalogPage());
        }
        public void UpdateHeaderState()
        {
            if (AppSession.IsAuthorized)
            {
                UserFullNameTextBlock.Text = AppSession.CurrentUser!.FullName;
                AuthButton.Content = "Выйти";
                CartButton.Visibility = Visibility.Visible;
                int totalPairs = AppSession.CurrentCart.Sum(c => c.Quantity);
                CartButton.Content = $"Текущий заказ ({totalPairs})";

                OrdersButton.Visibility = (AppSession.IsManager || AppSession.IsAdmin)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            else
            {
                UserFullNameTextBlock.Text = "Гость";
                AuthButton.Content = "Войти";
                CartButton.Visibility = Visibility.Collapsed;
                OrdersButton.Visibility = Visibility.Collapsed;
            }
        }

        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            if (e.Content is Page page && !string.IsNullOrWhiteSpace(page.Title))
            {
                Title = page.Title;
            }

            BackButton.Visibility = MainFrame.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
            UpdateHeaderState();
        }

        private void AuthButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppSession.IsAuthorized)
            {
                AppSession.Logout();
                UpdateHeaderState();
                while (MainFrame.CanGoBack)
                {
                    MainFrame.RemoveBackEntry();
                }
                MainFrame.Navigate(new CatalogPage());
            }
            else
            {
                MainFrame.Navigate(new LoginPage());
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        private void CartButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new OrderCheckoutPage());
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new OrdersManagementPage());
        }
    }
}
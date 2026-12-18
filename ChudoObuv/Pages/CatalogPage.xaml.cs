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
    public partial class CatalogPage : Page
    {
        private List<ProductCatalogViewModel> _allProducts = new();
        private bool _isInitialized = false;
        private readonly int? _targetOrderIdForAdmin;

        public CatalogPage(int? targetOrderIdForAdmin = null)
        {
            InitializeComponent();
            _targetOrderIdForAdmin = targetOrderIdForAdmin;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            FilterPanel.Visibility = AppSession.IsAuthorized ? Visibility.Visible : Visibility.Collapsed;
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using var context = new ChudoObuvContext();

                if (!_isInitialized)
                {
                    var categories = context.Categories
                        .Select(c => c.CategoryName)
                        .OrderBy(n => n)
                        .ToList();
                    categories.Insert(0, "Все категории");
                    CategoryComboBox.ItemsSource = categories;
                    CategoryComboBox.SelectedIndex = 0;
                    _isInitialized = true;
                }

                var products = context.Products
                    .Include(p => p.Category)
                    .Include(p => p.Manufacturer)
                    .Include(p => p.ProductItems)
                        .ThenInclude(pi => pi.OrderItems)
                            .ThenInclude(oi => oi.Order)
                    .ToList();

                DateTime calculationDate = DateTime.Today;
                _allProducts = products
                    .Select(p => ProductCatalogViewModel.FromProduct(p, calculationDate))
                    .ToList();

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки каталога:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterControl_Changed(object sender, EventArgs e)
        {
            if (_isInitialized) ApplyFilters();
        }

        private void ApplyFilters()
        {
            IEnumerable<ProductCatalogViewModel> query = _allProducts;

            if (AppSession.IsAuthorized)
            {
                string search = SearchTextBox.Text?.Trim().ToLower() ?? string.Empty;
                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(p =>
                        p.ProductName.ToLower().Contains(search) ||
                        p.Description.ToLower().Contains(search));
                }

                string? selectedCategory = CategoryComboBox.SelectedItem as string;
                if (!string.IsNullOrEmpty(selectedCategory) && selectedCategory != "Все категории")
                {
                    query = query.Where(p => p.CategoryName == selectedCategory);
                }

                int sortIndex = SortComboBox.SelectedIndex;
                if (sortIndex == 1) query = query.OrderBy(p => p.FinalPrice);
                else if (sortIndex == 2) query = query.OrderByDescending(p => p.FinalPrice);
            }

            ProductsListBox.ItemsSource = query.ToList();
        }

        private void ProductsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProductsListBox.SelectedItem is not ProductCatalogViewModel selected)
                return;

            ProductsListBox.SelectedItem = null;

            if (!AppSession.IsAuthorized)
            {
                MessageBox.Show(
                    "Просмотр карточки товара и оформление заказа доступны только авторизованным пользователям.\nНажмите «Войти» в правом верхнем углу и введите ваш логин.",
                    "Требуется авторизация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            NavigationService?.Navigate(new ProductDetailsPage(selected.ProductId, selected.FinalPrice, _targetOrderIdForAdmin));
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ChudoObuv.Models
{
    public class ProductCatalogViewModel
    {
        public int ProductId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string ManufacturerName { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Composition { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public int TotalStock { get; set; }
        public decimal BasePrice { get; set; }
        public decimal FinalPrice { get; set; }
        public bool HasDiscount { get; set; }

        public string HeaderText => $"{ManufacturerName} | {ProductName}";
        public string CategoryText => $"Категория: {CategoryName}";
        public string QuantityText => $"Количество: {(TotalStock > 5 ? "много" : "мало")}";
        public string CompositionText => $"Состав: {Composition}";
        public string PriceText => HasDiscount
            ? $"{FinalPrice:N2} руб.\n(скидка 25%)"
            : $"{FinalPrice:N2} руб.";

        public string CardBackground => TotalStock <= 3 ? "#FF8080" : "#FFFFFF";

        public static ProductCatalogViewModel FromProduct(Product product, DateTime calculationDate)
        {
            DateTime firstDayCurrentMonth = new DateTime(calculationDate.Year, calculationDate.Month, 1);
            DateTime firstDayPrevMonth = firstDayCurrentMonth.AddMonths(-1);

            bool hasOrdersInPreviousMonth = product.ProductItems
                .SelectMany(pi => pi.OrderItems)
                .Any(oi => oi.Order.OrderDate >= firstDayPrevMonth
                        && oi.Order.OrderDate < firstDayCurrentMonth);

            bool hasDiscount = !hasOrdersInPreviousMonth;
            decimal finalPrice = hasDiscount
                ? Math.Round(product.BasePrice * 0.75m, 2)
                : product.BasePrice;

            int totalStock = product.ProductItems.Sum(pi => pi.StockQuantity);

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string candidatePath = string.IsNullOrWhiteSpace(product.ImageFileName)
                ? string.Empty
                : Path.Combine(baseDir, "Images", product.ImageFileName);

            string resolvedImagePath = File.Exists(candidatePath)
                ? candidatePath
                : Path.Combine(baseDir, "Images", "picture.png");

            return new ProductCatalogViewModel
            {
                ProductId = product.ProductId,
                CategoryName = product.Category.CategoryName,
                ManufacturerName = product.Manufacturer.ManufacturerName,
                ProductName = product.ProductName,
                Description = product.Description ?? string.Empty,
                Composition = product.Composition ?? string.Empty,
                ImagePath = resolvedImagePath,
                TotalStock = totalStock,
                BasePrice = product.BasePrice,
                FinalPrice = finalPrice,
                HasDiscount = hasDiscount
            };
        }
    }

    public class CartItem
    {
        public int ProductItemId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ManufacturerName { get; set; } = string.Empty;
        public decimal SizeValue { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice => Quantity * UnitPrice;
        public string ModelDisplay => $"{ManufacturerName} — {ProductName}";
    }

    public static class AppSession
    {
        public static User? CurrentUser { get; set; }
        public static List<CartItem> CurrentCart { get; } = new List<CartItem>();

        public static bool IsAuthorized => CurrentUser != null;
        public static bool IsManager => CurrentUser?.Role.RoleName == "Менеджер";
        public static bool IsAdmin => CurrentUser?.Role.RoleName == "Администратор";

        public static void Logout()
        {
            CurrentUser = null;
            CurrentCart.Clear();
        }
    }
}

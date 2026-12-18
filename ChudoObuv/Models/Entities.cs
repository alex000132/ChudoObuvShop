using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace ChudoObuv.Models
{
    public class Role
    {
        [Key] public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public ICollection<User> Users { get; set; } = new List<User>();
    }

    public class User
    {
        [Key] public int UserId { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string Login { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;
        public ICollection<Order> Orders { get; set; } = new List<Order>();

        [NotMapped]
        public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
    }

    public class Category
    {
        [Key] public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class Subcategory
    {
        [Key] public int SubcategoryId { get; set; }
        public string SubcategoryName { get; set; } = string.Empty;
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class Manufacturer
    {
        [Key] public int ManufacturerId { get; set; }
        public string ManufacturerName { get; set; } = string.Empty;
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class Size
    {
        [Key] public int SizeId { get; set; }
        [Column(TypeName = "decimal(4,1)")]
        public decimal SizeValue { get; set; }
        public ICollection<ProductItem> ProductItems { get; set; } = new List<ProductItem>();
    }

    public class Product
    {
        [Key] public int ProductId { get; set; }
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;
        public int SubcategoryId { get; set; }
        public Subcategory Subcategory { get; set; } = null!;
        public int ManufacturerId { get; set; }
        public Manufacturer Manufacturer { get; set; } = null!;
        public string ProductName { get; set; } = string.Empty;
        public string? ImageFileName { get; set; }
        public string? Description { get; set; }
        public string? Composition { get; set; }
        [Column(TypeName = "decimal(10,2)")]
        public decimal BasePrice { get; set; }
        public ICollection<ProductItem> ProductItems { get; set; } = new List<ProductItem>();
    }

    public class ProductItem
    {
        [Key] public int ProductItemId { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        public int SizeId { get; set; }
        public Size Size { get; set; } = null!;
        public int StockQuantity { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }

    public class Order
    {
        [Key] public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        [NotMapped]
        public decimal TotalAmount => OrderItems.Sum(i => i.Quantity * i.UnitPrice);
    }

    public class OrderItem
    {
        [Key] public int OrderItemId { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;
        public int ProductItemId { get; set; }
        public ProductItem ProductItem { get; set; } = null!;
        public int Quantity { get; set; }
        [Column(TypeName = "decimal(10,2)")]
        public decimal UnitPrice { get; set; }
    }
}

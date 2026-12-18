using ChudoObuv.Models;
using Microsoft.EntityFrameworkCore;

namespace ChudoObuv.Data
{
    public class ChudoObuvContext : DbContext
    {
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Subcategory> Subcategories => Set<Subcategory>();
        public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
        public DbSet<Size> Sizes => Set<Size>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ProductItem> ProductItems => Set<ProductItem>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(
                    @"Data Source=mssql;Initial Catalog=ispp5510;Persist Security Info=True;User ID=ispp5510;Password=5510;Trust Server Certificate=True");

            }
        }

    }
}

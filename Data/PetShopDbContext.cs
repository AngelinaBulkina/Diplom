using Microsoft.EntityFrameworkCore;
using PetShop.Models;

namespace PetShop.Data
{
    public class PetShopDbContext : DbContext
    {
        public PetShopDbContext(DbContextOptions<PetShopDbContext> options) : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        public DbSet<LoginAttempt> LoginAttempts { get; set; }
        public DbSet<BusinessSetting> BusinessSettings { get; set; }
        public DbSet<PromoCode> PromoCodes { get; set; }
        public DbSet<ProductViewHistory> ProductViewHistories { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Связи между таблицами
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryID);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserID);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderID);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Product)
                .WithMany(p => p.OrderItems)
                .HasForeignKey(oi => oi.ProductID);
            //modelBuilder.Entity<PromoCode>(entity =>
            //{
            //    entity.HasKey(e => e.Id);
            //    entity.Property(e => e.Code).HasMaxLength(50).IsRequired();
            //    entity.HasIndex(e => e.Code).IsUnique();
            //    entity.Property(e => e.DiscountPercent).HasPrecision(5, 2);
            //    entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
            //});
        }

    }
}
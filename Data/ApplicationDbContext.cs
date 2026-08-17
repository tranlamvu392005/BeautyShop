using BeautyShop.Models;
using Microsoft.EntityFrameworkCore;

namespace BeautyShop.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Brand> Brands { get; set; }

        public DbSet<Category> Categories { get; set; }

        public DbSet<Product> Products { get; set; }

        public DbSet<ProductVariant> ProductVariants { get; set; }
        public DbSet<Role> Roles { get; set; }

        public DbSet<User> Users { get; set; }

        public DbSet<UserAddress> UserAddresses { get; set; }

        public DbSet<Store> Stores { get; set; }

        public DbSet<Inventory> Inventories { get; set; }

        public DbSet<InventoryLog> InventoryLogs { get; set; }
        public DbSet<Cart> Carts { get; set; }

        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }

        public DbSet<OrderDetail> OrderDetails { get; set; }

        public DbSet<OrderHistory> OrderHistories { get; set; }
        public DbSet<Membership> Memberships { get; set; }

        public DbSet<PointHistory> PointHistories { get; set; }
        public DbSet<Voucher> Vouchers { get; set; }
        public DbSet<UserVoucher> UserVouchers { get; set; }

        public DbSet<FlashSale> FlashSales { get; set; }
        public DbSet<FlashSaleItem> FlashSaleItems { get; set; }

        public DbSet<Review> Reviews { get; set; }

        public DbSet<Wishlist> Wishlists { get; set; }
        public DbSet<WishlistItem> WishlistItems { get; set; }

        public DbSet<ProductView> ProductViews { get; set; }
        public DbSet<UserBehavior> UserBehaviors { get; set; }
        public DbSet<ProductRecommendation> ProductRecommendations { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Category>()
                .HasIndex(c => c.Slug)
                .IsUnique();

            modelBuilder.Entity<ProductVariant>()
                .HasIndex(v => v.SKU)
                .IsUnique();

            modelBuilder.Entity<ProductVariant>()
                .HasIndex(v => v.Barcode)
                .IsUnique();

            modelBuilder.Entity<Category>()
    .HasOne(c => c.ParentCategory)
    .WithMany(c => c.ChildCategories)
    .HasForeignKey(c => c.ParentCategoryId)
    .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.PhoneNumber)
                .IsUnique();

            modelBuilder.Entity<Inventory>()
        .HasIndex(i => new { i.StoreId, i.VariantId })
        .IsUnique();
            modelBuilder.Entity<Inventory>()
    .Property(i => i.RowVersion)
    .IsRowVersion();
            modelBuilder.Entity<Inventory>()
    .HasCheckConstraint(
        "CHK_StockQuantity",
        "[StockQuantity] >= 0");
            modelBuilder.Entity<Inventory>()
    .HasCheckConstraint(
        "CHK_ReservedQuantity",
        "[ReservedQuantity] >= 0");

            modelBuilder.Entity<ProductVariant>()
    .Property(x => x.RetailPrice)
    .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Store>()
                .Property(x => x.Latitude)
                .HasColumnType("decimal(10,8)");

            modelBuilder.Entity<Store>()
                .Property(x => x.Longitude)
                .HasColumnType("decimal(11,8)");

            modelBuilder.Entity<Order>()
                .Property(x => x.TotalAmount)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Order>()
                .Property(x => x.DeliveryFee)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Order>()
                .Property(x => x.DiscountAmount)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Order>()
                .Property(x => x.FinalAmount)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<OrderDetail>()
                .Property(x => x.UnitPrice)
                .HasColumnType("decimal(18,2)");
            modelBuilder.Entity<Membership>()
    .HasKey(m => m.UserId);

            modelBuilder.Entity<Membership>()
                .HasOne(m => m.User)
                .WithOne(u => u.Membership)
                .HasForeignKey<Membership>(m => m.UserId);

            modelBuilder.Entity<PointHistory>()
                .HasOne(p => p.Membership)
                .WithMany()
                .HasForeignKey(p => p.UserId);
            modelBuilder.Entity<Voucher>()
    .Property(v => v.DiscountValue)
    .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Voucher>()
                .Property(v => v.MinOrderValue)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Voucher>()
                .Property(v => v.MaxDiscountAmount)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<FlashSaleItem>()
                .Property(f => f.PromotionPrice)
                .HasColumnType("decimal(18,2)");
            modelBuilder.Entity<ProductRecommendation>()
    .HasOne(pr => pr.Product)
    .WithMany()
    .HasForeignKey(pr => pr.ProductId)
    .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProductRecommendation>()
                .HasOne(pr => pr.RecommendedProduct)
                .WithMany()
                .HasForeignKey(pr => pr.RecommendedProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
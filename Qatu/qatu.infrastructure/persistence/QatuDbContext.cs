using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qatu.Domain.Entities;

namespace Qatu.Infrastructure.Persistence;

/// <summary>
/// Defines the shared relational model for users, products, carts, and orders.
/// </summary>
public class QatuDbContext : DbContext
{
    /// <summary>
    /// Initializes the context with its provider and connection configuration.
    /// </summary>
    /// <param name="options">The Entity Framework options for this context.</param>
    public QatuDbContext(DbContextOptions<QatuDbContext> options) : base(options)
    {
    }

    public DbSet<QatuUser> Users => Set<QatuUser>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<QatuOrder> Orders => Set<QatuOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<QatuRequest> Requests => Set<QatuRequest>();
    public DbSet<QatuSalesperson> Salespersons => Set<QatuSalesperson>();

    /// <summary>
    /// Persists pending changes after assigning UTC audit timestamps.
    /// </summary>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetAuditTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <summary>
    /// Persists pending changes asynchronously after assigning UTC audit timestamps.
    /// </summary>
    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        SetAuditTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Configures table mappings, relationships, uniqueness, and column types.
    /// </summary>
    /// <param name="modelBuilder">The builder used to define the relational model.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigureUser(modelBuilder.Entity<QatuUser>());
        ConfigureProduct(modelBuilder.Entity<Product>());
        ConfigureProductImage(modelBuilder.Entity<ProductImage>());
        ConfigureCart(modelBuilder.Entity<Cart>());
        ConfigureCartItem(modelBuilder.Entity<CartItem>());
        ConfigureOrder(modelBuilder.Entity<QatuOrder>());
        ConfigureOrderItem(modelBuilder.Entity<OrderItem>());
        ConfigureRequest(modelBuilder.Entity<QatuRequest>());
        ConfigureSalesperson(modelBuilder.Entity<QatuSalesperson>());
    }

    private static void ConfigureAudit<TEntity>(EntityTypeBuilder<TEntity> entity)
        where TEntity : AuditableEntity
    {
        entity.HasBaseType((Type?)null);
        entity.HasKey(value => value.Id);
        entity.Property(value => value.Deleted).HasDefaultValue(false);
    }

    private void SetAuditTimestamps()
    {
        var utcNow = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedOn = utcNow;
                    entry.Entity.EditedOn = null;
                    break;
                case EntityState.Modified:
                    // Creation time is immutable; only the edit timestamp changes on updates.
                    entry.Property(entity => entity.CreatedOn).IsModified = false;
                    entry.Entity.EditedOn = utcNow;
                    break;
            }
        }

        foreach (var entry in ChangeTracker.Entries<CartItem>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedOn = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(item => item.CreatedOn).IsModified = false;
            }
        }
    }

    private static void ConfigureUser(EntityTypeBuilder<QatuUser> entity)
    {
        entity.ToTable("QatuUsers");
        ConfigureAudit(entity);
        entity.Property(user => user.FirebaseUid).HasMaxLength(128).IsRequired();
        entity.Property(user => user.Username).HasMaxLength(50).IsRequired();
        entity.Property(user => user.Name).HasMaxLength(70).IsRequired();
        entity.Property(user => user.Email).HasMaxLength(254).IsRequired();
        entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(50).IsRequired();
        entity.HasIndex(user => user.FirebaseUid).IsUnique();
        entity.HasIndex(user => user.Username).IsUnique();
    }

    private static void ConfigureProduct(EntityTypeBuilder<Product> entity)
    {
        entity.ToTable("Products");
        ConfigureAudit(entity);
        entity.Property(product => product.ProductCode).HasMaxLength(100).IsRequired();
        entity.Property(product => product.ProductName).HasMaxLength(50).IsRequired();
        entity.Property(product => product.Category).HasConversion<string>().HasMaxLength(50).IsRequired();
        entity.Property(product => product.ImageUrl).HasMaxLength(2048);
        entity.Property(product => product.CostPrice).HasPrecision(12, 2).IsRequired();
        entity.Property(product => product.MarkupPercentage).HasPrecision(5, 2).IsRequired();
        entity.Property(product => product.ProfitMarginPercentage).HasPrecision(5, 2).IsRequired();
        entity.Property(product => product.InStock).IsRequired();
        entity.Property(product => product.Description).IsRequired();
        entity.HasIndex(product => product.ProductCode).IsUnique();
        entity.HasIndex(product => product.Category).HasDatabaseName("IX_Products_Category");
        entity.HasIndex(product => product.ProductName)
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops")
            .HasDatabaseName("IX_Products_ProductName_Trgm");
        entity.HasIndex(product => product.ProductCode)
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops")
            .HasDatabaseName("IX_Products_ProductCode_Trgm");
        entity.HasOne(product => product.Salesperson)
            .WithMany(salesperson => salesperson.Products)
            .HasForeignKey(product => product.SalespersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureProductImage(EntityTypeBuilder<ProductImage> entity)
    {
        entity.ToTable("ProductImages");
        entity.HasKey(image => image.Id);
        entity.Property(image => image.ImageUrl).HasMaxLength(2048).IsRequired();
        entity.Property(image => image.PublicId).HasMaxLength(255).IsRequired();
        entity.Property(image => image.Position).IsRequired();
        entity.HasOne(image => image.Product)
            .WithMany(product => product.DetailImages)
            .HasForeignKey(image => image.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCart(EntityTypeBuilder<Cart> entity)
    {
        entity.ToTable("Carts");
        ConfigureAudit(entity);
        entity.HasIndex(cart => cart.OwnerId);
        entity.HasIndex(cart => cart.OwnerId, "IX_Carts_ActiveOwnerId")
            .IsUnique()
            .HasFilter("NOT \"Deleted\" AND NOT \"IsCheckedOut\"");
        entity.HasOne(cart => cart.Owner)
            .WithMany(user => user.Carts)
            .HasForeignKey(cart => cart.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureCartItem(EntityTypeBuilder<CartItem> entity)
    {
        entity.ToTable("CartItems");
        entity.HasKey(item => item.Id);
        entity.HasIndex(item => new { item.CartId, item.ProductId }).IsUnique();
        entity.HasOne(item => item.Cart)
            .WithMany(cart => cart.Items)
            .HasForeignKey(item => item.CartId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(item => item.Product)
            .WithMany(product => product.CartItems)
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureOrder(EntityTypeBuilder<QatuOrder> entity)
    {
        entity.ToTable("QatuOrders");
        ConfigureAudit(entity);
        entity.Property(order => order.Total).HasPrecision(12, 2).IsRequired();
        entity.Property(order => order.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        entity.HasIndex(order => order.CartId).IsUnique();
        entity.HasOne(order => order.Cart)
            .WithOne(cart => cart.Order)
            .HasForeignKey<QatuOrder>(order => order.CartId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureOrderItem(EntityTypeBuilder<OrderItem> entity)
    {
        entity.ToTable("OrderItems");
        entity.HasKey(item => item.Id);
        entity.Property(item => item.UnitPrice).HasPrecision(12, 2);
        entity.HasOne(item => item.Order)
            .WithMany(order => order.Items)
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(item => item.Product)
            .WithMany(product => product.OrderItems)
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureRequest(EntityTypeBuilder<QatuRequest> entity)
    {
        entity.ToTable("QatuRequests");
        ConfigureAudit(entity);
        entity.Property(request => request.Address).HasMaxLength(240).IsRequired();
        entity.Property(request => request.SellerType).HasConversion<string>().HasMaxLength(50).IsRequired();
        entity.Property(request => request.CompanyName).HasMaxLength(128);
        entity.Property(request => request.BusinessField).HasMaxLength(100);
        entity.Property(request => request.Status).HasConversion<string>().HasMaxLength(50).IsRequired();
        entity.HasOne(request => request.User)
            .WithMany(user => user.Requests)
            .HasForeignKey(request => request.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureSalesperson(EntityTypeBuilder<QatuSalesperson> entity)
    {
        entity.ToTable("QatuSalespersons");
        ConfigureAudit(entity);
        entity.Property(salesperson => salesperson.Address).HasMaxLength(240).IsRequired();
        entity.Property(salesperson => salesperson.SellerType).HasConversion<string>().HasMaxLength(50).IsRequired();
        entity.Property(salesperson => salesperson.CompanyName).HasMaxLength(128);
        entity.Property(salesperson => salesperson.BusinessField).HasMaxLength(100);
        entity.HasIndex(salesperson => salesperson.UserId).IsUnique();
        entity.HasOne(salesperson => salesperson.User)
            .WithOne()
            .HasForeignKey<QatuSalesperson>(
                salesperson => salesperson.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

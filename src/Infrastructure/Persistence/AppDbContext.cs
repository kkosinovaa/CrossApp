using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<OrderRow> Orders => Set<OrderRow>();

    public DbSet<OrderLineRow> OrderLines =>
        Set<OrderLineRow>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<OrderRow>();

        order.HasKey(x => x.Id);

        order.Property(x => x.Id)
            .HasMaxLength(32)
            .UseCollation("NOCASE");

        order.Property(x => x.CustomerId)
            .IsRequired()
            .HasMaxLength(64);

        order.Property(x => x.Date)
            .IsRequired()
            .HasMaxLength(32);

        order.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(20)
            .IsConcurrencyToken();

        order.HasMany(x => x.Lines)
            .WithOne(x => x.Order)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        var line = modelBuilder.Entity<OrderLineRow>();

        line.HasKey(x => x.Id);

        line.Property(x => x.OrderId)
            .IsRequired()
            .UseCollation("NOCASE");

        line.Property(x => x.ProductId)
            .IsRequired()
            .HasMaxLength(64);

        line.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        line.Property(x => x.Quantity)
            .IsRequired();

        line.Property(x => x.Price)
            .IsRequired()
            .HasPrecision(18, 2);
    }
}
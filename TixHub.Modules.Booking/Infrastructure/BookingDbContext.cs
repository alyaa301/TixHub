using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Booking.Domain;

namespace TixHub.Modules.Booking.Infrastructure;

internal sealed class BookingDbContext(DbContextOptions<BookingDbContext> options)
    : DbContext(options)
{
    public const string Schema = "booking";

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<TakenSeat> TakenSeats => Set<TakenSeat>();
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Order>(order =>
        {
            order.HasKey(o => o.Id);
            order.Property(o => o.Id).ValueGeneratedNever();
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.Total).HasPrecision(10, 2);
            order.Property(o => o.Version).IsConcurrencyToken();
            order.HasIndex(o => new { o.CustomerId, o.EventId });
            order.HasIndex(o => new { o.Status, o.ExpiresAtUtc });

            order.HasMany(o => o.Lines)
                .WithOne()
                .HasForeignKey("OrderId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderLine>(line =>
        {
            line.ToTable("OrderLines");
            line.HasKey(l => l.Id);
            line.Property(l => l.Id).ValueGeneratedNever();
            line.Property(l => l.SeatLabel).HasMaxLength(100);
            line.Property(l => l.TicketCategoryName).HasMaxLength(100);
            line.Property(l => l.Price).HasPrecision(10, 2);
        });

        modelBuilder.Entity<TakenSeat>(taken =>
        {
            taken.ToTable("TakenSeats");
            taken.HasKey(t => new { t.EventId, t.SeatId });
            taken.HasIndex(t => t.OrderId);

            taken.HasOne<Order>()
                .WithMany()
                .HasForeignKey(t => t.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
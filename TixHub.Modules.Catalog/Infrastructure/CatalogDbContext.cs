using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Domain;

namespace TixHub.Modules.Catalog.Infrastructure;

internal sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options)
    : DbContext(options)
{
    public const string Schema = "catalog";

    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Event> Events => Set<Event>();
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Venue>(venue =>
        {
            venue.HasKey(v => v.Id);
            venue.Property(v => v.Name).HasMaxLength(200);
            venue.Property(v => v.Address).HasMaxLength(500);
            venue.HasIndex(v => v.OrganizerId);

            venue.HasMany(v => v.Seats)
                .WithOne()
                .HasForeignKey("VenueId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Seat>(seat =>
        {
            seat.ToTable("Seats");
            seat.HasKey(s => s.Id);
            seat.Property(s => s.Id).ValueGeneratedNever();
            seat.Property(s => s.Section).HasMaxLength(50);
            seat.Property(s => s.Row).HasMaxLength(20);
            seat.Ignore(s => s.Location);
            seat.HasIndex("VenueId", nameof(Seat.Section), nameof(Seat.Row), nameof(Seat.Number))
                .IsUnique();
        });
        modelBuilder.Entity<Event>(@event =>
        {
            @event.HasKey(e => e.Id);
            @event.Property(e => e.Title).HasMaxLength(200);
            @event.Property(e => e.Description).HasMaxLength(4000);
            @event.Property(e => e.Category).HasMaxLength(50);
            @event.Property(e => e.City).HasMaxLength(100);
            @event.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            @event.Property(e => e.Version).IsConcurrencyToken();
            @event.HasIndex(e => e.VenueId);
            @event.HasIndex(e => e.OrganizerId);

            @event.HasOne<Venue>()
                .WithMany()
                .HasForeignKey(e => e.VenueId)
                .OnDelete(DeleteBehavior.Restrict);
            @event.HasMany(e => e.GateStaff)
            .WithOne()
            .HasForeignKey("EventId")
             .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

            @event.HasMany(e => e.TicketCategories)
                .WithOne()
                .HasForeignKey("EventId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<GateStaffAssignment>(assignment =>
        {
            assignment.ToTable("GateStaffAssignments");
            assignment.HasKey("EventId", nameof(GateStaffAssignment.StaffUserId));
            assignment.HasIndex(a => a.StaffUserId);
        });

        modelBuilder.Entity<TicketCategory>(category =>
        {
            category.ToTable("TicketCategories");
            category.HasKey(c => c.Id);
            category.Property(c => c.Id).ValueGeneratedNever();
            category.Property(c => c.Name).HasMaxLength(100);
            category.Property(c => c.Price).HasPrecision(10, 2);
            category.Property(c => c.EarlyBirdPrice).HasPrecision(10, 2);
            category.PrimitiveCollection(c => c.SeatIds);
            category.HasIndex("EventId", nameof(TicketCategory.Name)).IsUnique();
        });
    }

}
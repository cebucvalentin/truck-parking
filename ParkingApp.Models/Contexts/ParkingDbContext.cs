using Microsoft.EntityFrameworkCore;
using ParkingApp.Models.Models;

namespace ParkingApp.Models.Contexts;

public class ParkingDbContext(DbContextOptions<ParkingDbContext> options) : DbContext(options)
{
    public DbSet<ParkingSession> Sessions => Set<ParkingSession>();
    public DbSet<ParkingSpot> Spots => Set<ParkingSpot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ParkingSession>(session =>
        {
            session.Property(s => s.PlateNumber).IsRequired().HasMaxLength(20);
            session.Property(s => s.Country).IsRequired().HasMaxLength(60).HasDefaultValue(ParkingSession.UnknownCountry);

            // A spot can host at most one truck at a time, and a plate can be
            // inside at most once — enforced even under concurrent camera posts.
            session.HasIndex(s => s.SpotNumber)
                .IsUnique()
                .HasFilter("\"ExitTimeUtc\" IS NULL");
            session.HasIndex(s => s.PlateNumber)
                .IsUnique()
                .HasFilter("\"ExitTimeUtc\" IS NULL");

            session.HasIndex(s => s.ExitTimeUtc);
        });

        modelBuilder.Entity<ParkingSpot>(spot =>
        {
            // Numbers are permanent and never reused, so a plain unique index
            // (not filtered by IsActive) is correct.
            spot.HasIndex(s => s.Number).IsUnique();
        });
    }
}

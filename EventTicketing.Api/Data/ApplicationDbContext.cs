using EventTicketing.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Api.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<TicketType> TicketTypes => Set<TicketType>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();
    public DbSet<Refund> Refunds => Set<Refund>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<TicketType>().HasIndex(x => new { x.EventId, x.Name }).IsUnique();
        builder.Entity<TicketType>().ToTable(t => t.HasCheckConstraint("CK_TicketType_Capacity", "`Capacity` > 0 AND `Sold` >= 0 AND `Sold` <= `Capacity`"));
        builder.Entity<Booking>().HasIndex(x => x.BookingCode).IsUnique();
        builder.Entity<Booking>().Property(x => x.TotalAmount).HasPrecision(12, 2);
        builder.Entity<TicketType>().Property(x => x.UnitPrice).HasPrecision(12, 2);
        builder.Entity<PromoCode>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<PromoCode>().Property(x => x.DiscountPercent).HasPrecision(5, 2);
        builder.Entity<Refund>().Property(x => x.Amount).HasPrecision(12, 2);
        builder.Entity<Refund>().HasIndex(x => x.BookingId).IsUnique();
    }
}

using EventTicketing.Api.Data;
using EventTicketing.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Api.Services;

public class BookingService(ApplicationDbContext db)
{
    public async Task<Booking> CreateAsync(string customerId, int ticketTypeId, int quantity, string? promoCode)
    {
        if (quantity is < 1 or > 10) throw new InvalidOperationException("Quantity must be between 1 and 10.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var ticket = await db.TicketTypes.SingleOrDefaultAsync(x => x.Id == ticketTypeId)
            ?? throw new KeyNotFoundException("Ticket type not found.");
        var affected = await db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE TicketTypes SET Sold = Sold + {quantity}
               WHERE Id = {ticketTypeId} AND Sold + {quantity} <= Capacity");
        if (affected != 1) throw new InvalidOperationException("Not enough tickets available.");

        decimal total = ticket.UnitPrice * quantity;
        string? appliedPromo = null;
        if (!string.IsNullOrWhiteSpace(promoCode))
        {
            var code = promoCode.Trim().ToUpperInvariant();
            var promoAffected = await db.Database.ExecuteSqlInterpolatedAsync(
                $@"UPDATE PromoCodes SET UsedCount = UsedCount + 1
                   WHERE Code = {code} AND UsedCount < UsageLimit AND ExpiresAtUtc > {DateTime.UtcNow}");
            if (promoAffected != 1) throw new InvalidOperationException("Promo code is invalid, expired, or exhausted.");
            var promo = await db.PromoCodes.SingleAsync(x => x.Code == code);
            total -= decimal.Round(total * promo.DiscountPercent / 100m, 2);
            appliedPromo = code;
        }

        var booking = new Booking
        {
            CustomerId = customerId, TicketTypeId = ticketTypeId, Quantity = quantity,
            TotalAmount = total, PromoCode = appliedPromo,
            CreatedAtUtc = DateTime.UtcNow, ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10)
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return booking;
    }

    public async Task<int> ExpirePendingAsync()
    {
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync();

        var expired = await db.Bookings
            .Where(b => b.Status == BookingStatus.Pending &&
                        b.ExpiresAtUtc <= now)
            .Select(b => new
            {
                b.Id,
                b.TicketTypeId,
                b.Quantity,
                b.PromoCode
            })
            .ToListAsync();

        var expiredCount = 0;

        foreach (var item in expired)
        {
            var changed = await db.Bookings
                .Where(b => b.Id == item.Id &&
                            b.Status == BookingStatus.Pending &&
                            b.ExpiresAtUtc <= now)
                .ExecuteUpdateAsync(s =>
                    s.SetProperty(b => b.Status, BookingStatus.Expired));

            if (changed == 0)
                continue;

            var released = await db.TicketTypes
                .Where(t => t.Id == item.TicketTypeId &&
                            t.Sold >= item.Quantity)
                .ExecuteUpdateAsync(s =>
                    s.SetProperty(t => t.Sold, t => t.Sold - item.Quantity));

            if (released != 1)
                throw new InvalidOperationException(
                    $"Could not release inventory for expired booking {item.Id}.");

            if (!string.IsNullOrWhiteSpace(item.PromoCode))
            {
                var promoReleased = await db.PromoCodes
                    .Where(p => p.Code == item.PromoCode && p.UsedCount > 0)
                    .ExecuteUpdateAsync(s =>
                        s.SetProperty(p => p.UsedCount, p => p.UsedCount - 1));

                if (promoReleased != 1)
                    throw new InvalidOperationException(
                        $"Could not release promo usage for expired booking {item.Id}.");
            }

            expiredCount++;
        }

        await tx.CommitAsync();
        return expiredCount;
    }
}

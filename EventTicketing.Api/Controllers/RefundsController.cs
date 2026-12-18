using System.Security.Claims;
using EventTicketing.Api.Data;
using EventTicketing.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Api.Controllers;

[ApiController, Authorize(Roles = "Customer"), Route("api/[controller]")]
public class RefundsController(ApplicationDbContext db) : ControllerBase
{
    [HttpPost("{bookingCode}")]
    public async Task<IActionResult> RequestRefund(string bookingCode)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        await using var tx = await db.Database.BeginTransactionAsync();

        var booking = await db.Bookings
            .Include(b => b.TicketType)
            .ThenInclude(t => t!.Event)
            .SingleOrDefaultAsync(b =>
                b.BookingCode == bookingCode &&
                b.CustomerId == userId);

        if (booking is null)
            return NotFound();

        if (booking.Status != BookingStatus.Paid)
            return Conflict("Only paid bookings can be refunded.");

        var now = DateTime.UtcNow;

        if (booking.TicketType?.Event is null ||
            now >= booking.TicketType.Event.RefundCutoffUtc)
        {
            return BadRequest("The refund cutoff has passed.");
        }

        // Atomic state transition: only one refund request can win.
        var changed = await db.Bookings
            .Where(b =>
                b.Id == booking.Id &&
                b.Status == BookingStatus.Paid &&
                b.TicketType!.Event!.RefundCutoffUtc > now)
            .ExecuteUpdateAsync(s =>
                s.SetProperty(b => b.Status, BookingStatus.Refunded));

        if (changed != 1)
            return Conflict("Booking has already been processed or the refund cutoff has passed.");

        // Release the refunded tickets back to inventory.
        var released = await db.TicketTypes
            .Where(t =>
                t.Id == booking.TicketTypeId &&
                t.Sold >= booking.Quantity)
            .ExecuteUpdateAsync(s =>
                s.SetProperty(t => t.Sold, t => t.Sold - booking.Quantity));

        if (released != 1)
            throw new InvalidOperationException(
                "Ticket inventory is inconsistent. Refund transaction rolled back.");

        var amount = booking.TotalAmount;

        db.Refunds.Add(new Refund
        {
            BookingId = booking.Id,
            Amount = amount
        });

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new
        {
            bookingCode = booking.BookingCode,
            refundAmount = amount,
            policy = "100% refund before the event refund cutoff",
            status = "Refunded"
        });
    }
}

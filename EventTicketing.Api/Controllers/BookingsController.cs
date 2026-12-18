using System.Security.Claims;
using EventTicketing.Api.Data;
using EventTicketing.Api.DTOs;
using EventTicketing.Api.Models;
using EventTicketing.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Api.Controllers;

[ApiController, Authorize(Roles = "Customer"), Route("api/[controller]")]
public class BookingsController(BookingService bookings, ApplicationDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateBookingRequest request)
    {
        try
        {
            var booking = await bookings.CreateAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                request.TicketTypeId, request.Quantity, request.PromoCode);
            return Created("", booking);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Ok(await db.Bookings.Include(b => b.TicketType).Where(b => b.CustomerId == id).ToListAsync());
    }

    [HttpPost("{bookingCode}/pay")]
    public async Task<IActionResult> Pay(string bookingCode)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var booking = await db.Bookings.SingleOrDefaultAsync(b => b.BookingCode == bookingCode && b.CustomerId == id);
        if (booking is null) return NotFound();
        var changed = await db.Bookings.Where(b => b.Id == booking.Id && b.Status == BookingStatus.Pending && b.ExpiresAtUtc > DateTime.UtcNow)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BookingStatus.Paid));
        return changed == 1 ? Ok(new { status = "Paid", note = "Demo payment only; integrate a real payment gateway for production." }) : Conflict("Reservation expired or already processed.");
    }
}

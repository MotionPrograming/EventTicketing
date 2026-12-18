using System.Security.Claims;
using EventTicketing.Api.Data;
using EventTicketing.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Api.Controllers;

[ApiController, Authorize(Roles = "Organizer"), Route("api/organizer")]
public class OrganizerController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("earnings")]
    public async Task<IActionResult> Earnings()
    {
        var organizerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(organizerId))
            return Unauthorized();

        // Include both paid and refunded bookings in captured payments.
        var capturedPayments = await db.Bookings
            .Where(b =>
                (b.Status == BookingStatus.Paid ||
                 b.Status == BookingStatus.Refunded) &&
                b.TicketType!.Event!.OrganizerId == organizerId)
            .SumAsync(b => (decimal?)b.TotalAmount) ?? 0m;

        var refunded = await db.Refunds
            .Where(r =>
                r.Booking!.TicketType!.Event!.OrganizerId == organizerId)
            .SumAsync(r => (decimal?)r.Amount) ?? 0m;

        var netRevenue = Math.Max(0m, capturedPayments - refunded);
        var platformFee = decimal.Round(netRevenue * 0.10m, 2);
        var organizerNet = netRevenue - platformFee;

        return Ok(new
        {
            capturedPayments,
            refunded,
            netRevenue,
            platformFee,
            organizerNet
        });
    }
}

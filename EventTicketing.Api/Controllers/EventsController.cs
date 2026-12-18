using EventTicketing.Api.Data;
using EventTicketing.Api.DTOs;
using EventTicketing.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var events = await db.Events
            .AsNoTracking()
            .Select(e => new EventResponse(
                e.Id,
                e.Name,
                e.Description,
                e.StartsAtUtc,
                e.RefundCutoffUtc,
                e.TicketTypes.Select(t => new TicketTypeResponse(
                    t.Id, t.Name, t.Capacity, t.Sold, t.UnitPrice
                )).ToList()
            ))
            .ToListAsync();

        return Ok(events);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await db.Events
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EventResponse(
                e.Id,
                e.Name,
                e.Description,
                e.StartsAtUtc,
                e.RefundCutoffUtc,
                e.TicketTypes.Select(t => new TicketTypeResponse(
                    t.Id, t.Name, t.Capacity, t.Sold, t.UnitPrice
                )).ToList()
            ))
            .FirstOrDefaultAsync();

        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Roles = "Organizer")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateEventRequest request)
    {
        if (request.TicketTypes is null ||
            request.TicketTypes.Count == 0 ||
            request.TicketTypes.Any(t =>
                t.Capacity <= 0 ||
                t.UnitPrice < 0 ||
                string.IsNullOrWhiteSpace(t.Name)))
        {
            return BadRequest("Provide valid ticket types, capacities, and prices.");
        }

        if (request.StartsAtUtc <= DateTime.UtcNow ||
            request.RefundCutoffUtc >= request.StartsAtUtc)
        {
            return BadRequest("Event start time must be in the future and refund cutoff must be before the event.");
        }

        var userId = User.FindFirst(
            System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var ev = new Event
        {
            Name = request.Name,
            Description = request.Description,
            StartsAtUtc = request.StartsAtUtc,
            RefundCutoffUtc = request.RefundCutoffUtc,
            OrganizerId = userId,
            TicketTypes = request.TicketTypes.Select(t => new TicketType
            {
                Name = t.Name,
                Capacity = t.Capacity,
                UnitPrice = t.UnitPrice
            }).ToList()
        };

        db.Events.Add(ev);
        await db.SaveChangesAsync();

        var response = new EventResponse(
            ev.Id,
            ev.Name,
            ev.Description,
            ev.StartsAtUtc,
            ev.RefundCutoffUtc,
            ev.TicketTypes.Select(t => new TicketTypeResponse(
                t.Id, t.Name, t.Capacity, t.Sold, t.UnitPrice
            )).ToList()
        );

        return CreatedAtAction(nameof(GetById), new { id = ev.Id }, response);
    }
}

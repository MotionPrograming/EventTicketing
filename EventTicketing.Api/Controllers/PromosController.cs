using EventTicketing.Api.Data;
using EventTicketing.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Api.Controllers;

public record CreatePromoRequest(
    string Code,
    decimal DiscountPercent,
    int UsageLimit,
    DateTime ExpiresAtUtc
);

[ApiController, Authorize(Roles = "Organizer"), Route("api/[controller]")]
public class PromosController(ApplicationDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreatePromoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Code) ||
            request.Code.Length > 50 ||
            request.UsageLimit <= 0 ||
            request.DiscountPercent is <= 0 or > 100 ||
            request.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return BadRequest(
                "Provide a valid code, discount (greater than 0 and at most 100), positive usage limit, and future expiry.");
        }

        var code = request.Code.Trim().ToUpperInvariant();

        if (await db.PromoCodes.AnyAsync(p => p.Code == code))
            return Conflict("Promo code already exists.");

        var promo = new PromoCode
        {
            Code = code,
            DiscountPercent = request.DiscountPercent,
            UsageLimit = request.UsageLimit,
            ExpiresAtUtc = request.ExpiresAtUtc,
            UsedCount = 0
        };

        db.PromoCodes.Add(promo);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict("Promo code already exists.");
        }

        return Created("", new
        {
            promo.Code,
            promo.DiscountPercent,
            promo.UsageLimit,
            promo.UsedCount,
            promo.ExpiresAtUtc
        });
    }
}

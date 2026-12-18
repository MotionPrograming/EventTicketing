using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace EventTicketing.Api.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(30)] public string RoleName { get; set; } = "Customer";
}
public class Event
{
    public int Id { get; set; }
    [MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(1000)] public string Description { get; set; } = "";
    public DateTime StartsAtUtc { get; set; }
    public DateTime RefundCutoffUtc { get; set; }
    public string OrganizerId { get; set; } = "";
    public ApplicationUser? Organizer { get; set; }
    public List<TicketType> TicketTypes { get; set; } = [];
}
public class TicketType
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event? Event { get; set; }
    [MaxLength(30)] public string Name { get; set; } = ""; // VIP / Regular
    public int Capacity { get; set; }
    public int Sold { get; set; }
    public decimal UnitPrice { get; set; }
}
public enum BookingStatus { Pending, Paid, Expired, Cancelled, Refunded }
public class Booking
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = Guid.NewGuid().ToString("N");
    public string CustomerId { get; set; } = "";
    public int TicketTypeId { get; set; }
    public TicketType? TicketType { get; set; }
    public int Quantity { get; set; }
    public decimal TotalAmount { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddMinutes(10);
    public string? PromoCode { get; set; }
}
public class PromoCode
{
    public int Id { get; set; }
    [MaxLength(40)] public string Code { get; set; } = "";
    public decimal DiscountPercent { get; set; }
    public int UsageLimit { get; set; }
    public int UsedCount { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}
public class Refund
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

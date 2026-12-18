namespace EventTicketing.Api.DTOs;

public record RegisterRequest(string Email, string Password, string Role = "Customer");
public record LoginRequest(string Email, string Password);
public record CreateEventRequest(string Name, string Description, DateTime StartsAtUtc,
    DateTime RefundCutoffUtc, List<CreateTicketTypeRequest> TicketTypes);
public record CreateTicketTypeRequest(string Name, int Capacity, decimal UnitPrice);
public record CreateBookingRequest(int TicketTypeId, int Quantity, string? PromoCode);
public record PaymentRequest(string BookingCode);
public record RefundRequest(string BookingCode);

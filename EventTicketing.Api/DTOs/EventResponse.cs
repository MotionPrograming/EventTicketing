namespace EventTicketing.Api.DTOs;

public record EventResponse(
    int Id,
    string Name,
    string Description,
    DateTime StartsAtUtc,
    DateTime RefundCutoffUtc,
    List<TicketTypeResponse> TicketTypes
);

public record TicketTypeResponse(
    int Id,
    string Name,
    int Capacity,
    int Sold,
    decimal UnitPrice
);

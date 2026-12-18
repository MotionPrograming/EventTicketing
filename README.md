# Event Ticketing Backend

An ASP.NET Core 8 REST API for event management, ticket reservations, inventory control, promo codes and refunds.

## Technology Stack

- C# / ASP.NET Core 8
- Entity Framework Core 8
- MySQL 8
- ASP.NET Core Identity
- JWT Authentication
- Swagger / OpenAPI

## Features

- Customer and Organizer authentication
- JWT-based role authorization
- Event and ticket management
- Ticket booking with quantity validation
- Atomic inventory updates to prevent overbooking
- Automatic expiration of unpaid reservations
- Promo code validation
- Refund processing
- Organizer revenue calculation

## Business Rules and Decisions

### Reservation Expiration
Unpaid reservations expire after 10 minutes. A background worker checks expired reservations every 30 seconds and releases their ticket inventory. Promo usage is also restored.

### Overbooking Prevention
Ticket inventory is updated using an atomic conditional SQL UPDATE inside a database transaction.

### Refund Policy
Full refunds are allowed before the event's configured RefundCutoffUtc. Refunds after the cutoff are rejected. Refunded ticket inventory is released. Promo usage is not restored after refunds.

### Payment
The payment endpoint is currently a demo implementation. A real payment gateway is required for production.

### Organizer Revenue
The platform fee is 10% of net revenue after refunds.

## Verified Concurrency Test

A separate event with 50 tickets was tested using 100 concurrent booking requests.

| Measurement | Result |
|---|---:|
| Total requests | 100 |
| Successful (HTTP 201) | 50 |
| Rejected (HTTP 409) | 50 |
| Capacity | 50 |
| Final Sold | 50 |
| Remaining | 0 |

**Result: PASS — No overselling occurred.**

Final inventory was independently verified in MySQL.

## Verified Reservation Expiration Test

50 pending reservations were given past expiry timestamps to accelerate testing.

The background worker expired all 50 reservations.

- Expired reservations: 50
- Sold inventory after expiration: 0
- Remaining inventory: 50

**Result: PASS — Expired reservations released inventory.**

## Getting Started

### Requirements
- .NET 8 SDK
- MySQL 8
- Python 3 (for concurrency testing)

### Database

Create the database:

```sql
CREATE DATABASE event_ticketing
CHARACTER SET utf8mb4
COLLATE utf8mb4_unicode_ci;
```

### Configuration

Configure these values using .NET User Secrets or environment variables:

- ConnectionStrings__DefaultConnection
- Jwt__Key
- Jwt__Issuer
- Jwt__Audience

Never commit real credentials or JWT secrets.

### Apply Migrations

```bash
cd EventTicketing.Api
dotnet restore
dotnet ef database update
```

### Run API

```bash
dotnet run --urls http://localhost:5152
```

Swagger: http://localhost:5152/swagger

Health check: http://localhost:5152/health

## Concurrency Test

With the API running:

```bash
python3 concurrency_test.py
```

My Output:

<img width="918" height="379" alt="image" src="https://github.com/user-attachments/assets/a3fa8f0a-6fd5-4de8-bb52-8e40456242b7" />



The script creates a separate test event and customer. An Organizer account is required.

## Known Limitations and Future Improvements

- Payment gateway integration is not implemented.
- Frontend is not included.
- Automated unit and integration test projects should be added.
- Production deployment requires additional monitoring, logging and security hardening.

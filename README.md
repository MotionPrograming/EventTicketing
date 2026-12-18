# Event Ticketing Backend

An ASP.NET Core 8 REST API for event management, ticket reservations, inventory control, promo codes, refunds, and organizer revenue tracking.

## Technology Stack

The assessment brief did not prescribe a specific programming language, framework, database, or technology stack. Therefore, I independently selected the following technologies based on the project requirements, my technical judgment, and suitability for building a reliable backend system.

- **Language:** C#
- **Framework:** ASP.NET Core 8
- **ORM:** Entity Framework Core 8
- **Database:** MySQL 8
- **Authentication:** ASP.NET Core Identity
- **Authorization:** JWT Bearer Authentication with role-based access control
- **API Documentation:** Swagger / OpenAPI
- **Concurrency Testing:** Python 3

## Features

- Customer and Organizer authentication
- JWT-based role authorization
- Event and ticket management
- Ticket booking with quantity validation
- Atomic inventory updates to prevent overbooking
- Automatic expiration of unpaid reservations
- Promo code validation with usage limits
- Refund processing
- Organizer revenue calculation after the 10% platform fee
- API health check and Swagger documentation

## Engineering Decisions & Trade-offs

This section explains the assumptions, technical decisions, and trade-offs made while implementing the assessment.

### 1. Technology Selection

**Decision:** ASP.NET Core 8, C#, Entity Framework Core 8, and MySQL 8.

**Why:** The assessment did not mandate a particular stack. I selected ASP.NET Core because it provides a suitable foundation for REST API development, authentication, authorization, dependency injection, and database transaction management. MySQL provides relational data integrity and transactional operations for ticket inventory.

### 2. Concurrency-Safe Booking

**Decision:** Use an atomic conditional SQL `UPDATE` inside a database transaction instead of relying only on application-level availability checks.

**Why:** Multiple requests can check the same available ticket quantity at nearly the same time. A separate read-then-update approach can cause race conditions.

The inventory update checks availability and increments the sold quantity as one database operation. If the update affects no rows, the booking is rejected.

This approach ensures that concurrent requests cannot sell more tickets than the configured capacity.

### 3. Reservation Expiration

**Decision:** Unpaid reservations expire after 10 minutes. A background hosted service checks for expired reservations every 30 seconds.

**Why:** Reservations should temporarily hold inventory but must not block genuine customers indefinitely when payment is not completed.

When a reservation expires:
- Its status changes from Pending to Expired.
- Its reserved ticket inventory is released.
- The associated promo code usage is restored.

The expiration process uses database transactions to keep booking status and inventory consistent.

### 4. Refund Policy

**Decision:** Full refunds are allowed before the event's configured `RefundCutoffUtc`. Refund requests after the cutoff are rejected.

Additional rules:
- Only eligible paid bookings can be refunded.
- Refunded ticket inventory is released.
- Promo code usage is not restored after a refund.
- A unique database constraint prevents multiple refund records for the same booking.

**Why:** A defined cutoff makes refund eligibility predictable. Not restoring promo usage after a refund prevents customers from repeatedly consuming limited promotional offers through booking and refund cycles.

### 5. Promo Code Usage

**Decision:** Promo codes have usage limits and expiration rules. Usage is tracked in the database and duplicate promo codes are prevented through a unique constraint.

**Why:** Promo code limits must remain consistent when multiple customers attempt to use the same promotion concurrently.

Expired reservations restore promo usage, while refunded bookings do not.

### 6. Organizer Revenue

**Decision:** The platform fee is 10% of net revenue after refunds.

**Why:** Refunds should reduce the revenue on which the platform fee is calculated. This provides a more accurate representation of organizer earnings than calculating fees from gross booking amounts.

### 7. Payment Implementation

**Decision:** Use a demo payment implementation rather than integrating a real payment provider.

**Why:** The assessment primarily focuses on backend business rules, booking consistency, reservations, and refunds. A real payment gateway would require provider credentials, payment verification, webhook handling, and additional integration work.

The current payment implementation is for demonstration only and is not production-ready.

## Verified Concurrency Test

A separate test event with a capacity of 50 tickets was used to verify the system under concurrent booking requests.

The Python test script sent 100 simultaneous booking requests.

| Measurement | Result |
|---|---:|
| Total requests | 100 |
| Successful bookings (HTTP 201) | 50 |
| Rejected bookings (HTTP 409) | 50 |
| Ticket capacity | 50 |
| Final tickets sold | 50 |
| Remaining tickets | 0 |

**Result: PASS — No overselling occurred.**

### Concurrency Test Execution Evidence

The following screenshot shows the actual execution output of the
concurrency test, where 100 simultaneous booking requests were sent
against a ticket capacity of 50.

<img width="837" height="376" alt="image" src="https://github.com/user-attachments/assets/0ca86cc3-2ec4-4f2d-89a0-91698725a65a" />

**Verified Result:** 50 successful bookings, 50 rejected requests,
and zero overselling.


### Database-Level Verification

After the concurrent booking test, the ticket inventory was independently verified directly in MySQL.

The database confirmed that the sold quantity was exactly equal to the capacity, with no remaining tickets and no overselling.

<img width="808" alt="MySQL Concurrency Verification" src="https://github.com/user-attachments/assets/09da1a2a-3408-4727-99bb-400aba0252a8" />

## Verified Reservation Expiration Test

The reservation expiration mechanism was tested by moving 50 pending reservations' expiration timestamps into the past to accelerate the verification process.

The background worker then processed the expired reservations and released their ticket inventory.

**Database verification:**

| Measurement | Result |
|---|---:|
| Expired reservations | 50 |
| Sold inventory after expiration | 0 |
| Remaining inventory | 50 |

**Result: PASS — All 50 expired reservations released their inventory.**

## Getting Started

### Requirements

- .NET 8 SDK
- MySQL 8
- Python 3 (for concurrency testing)
- Entity Framework Core CLI (`dotnet-ef`)

### 1. Clone the Repository

```bash
git clone https://github.com/MotionPrograming/EventTicketing.git
cd EventTicketing
```

### 2. Create the Database

Create a MySQL database:

```sql
CREATE DATABASE event_ticketing
CHARACTER SET utf8mb4
COLLATE utf8mb4_unicode_ci;
```

### 3. Configure Application Settings

An `.env.example` file is included as a reference for the required configuration values.

Configure the following settings using .NET User Secrets or environment variables:

```env
ConnectionStrings__DefaultConnection=YOUR_MYSQL_CONNECTION_STRING
Jwt__Key=YOUR_SECURE_JWT_SECRET
Jwt__Issuer=EventTicketing.Api
Jwt__Audience=EventTicketing.Client
```

Replace the placeholder values with your own configuration.

Never commit real database credentials or JWT secrets.

### 4. Restore Dependencies and Apply Migrations

```bash
cd EventTicketing.Api

dotnet restore
dotnet ef database update
```

If the EF Core CLI is not installed:

```bash
dotnet tool install --global dotnet-ef --version 8.*
```

### 5. Run the API

```bash
dotnet run --urls "http://localhost:5152"
```

### 6. Access API Documentation and Health Check

- Swagger: http://localhost:5152/swagger
- Health Check: http://localhost:5152/health

## Running the Concurrency Test

Start the API first, then open another terminal:

```bash
cd EventTicketing/EventTicketing.Api
python3 concurrency_test.py
```

The script registers test accounts, creates a separate test event with limited ticket capacity, and sends 100 concurrent booking requests.

An Organizer account is required for event creation.

## Testing & Verification

The following verification activities were completed:

- API build verification.
- Manual endpoint verification.
- Authentication and role-based authorization checks.
- Concurrent booking verification using 100 simultaneous requests.
- Database-level inventory verification.
- Reservation expiration and inventory release verification.

The repository includes the Python concurrency test script.

**Testing limitation:** Dedicated automated unit test and integration test projects have not yet been added. These remain future improvements.

## What I Would Improve With More Time

Given additional development time, I would prioritize:

1. **Frontend:** Build a simple user interface to browse events, book tickets, and view My Bookings.
2. **Automated Testing:** Add dedicated unit and integration test projects for booking, refunds, promo codes, authentication, and reservation expiration.
3. **Payment Integration:** Integrate a real payment gateway with secure payment verification and webhook handling.
4. **Background Processing:** Improve reservation expiration processing for distributed deployments and larger workloads.
5. **Observability:** Add structured logging, monitoring, and better operational diagnostics.
6. **Production Readiness:** Add deployment configuration, stronger security hardening, and additional failure-handling mechanisms.

## Project Status

The backend implementation, database migrations, concurrency verification, and reservation expiration verification have been completed.

The current submission focuses on backend functionality. A frontend, real payment gateway, and dedicated automated unit/integration test projects are not included.

The repository contains the implementation history through Git commits, setup documentation, configuration template, technical decisions, and test execution evidence.

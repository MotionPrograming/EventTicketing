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

## Business Rules and Technical Decisions

### Technology Selection

Since the task did not specify a mandatory technology stack, I chose ASP.NET Core 8 with C# and MySQL. This combination provides a suitable foundation for REST API development, relational data management, authentication, and transaction-based inventory operations.

### Reservation Expiration

Unpaid reservations expire automatically after 10 minutes. A background worker checks expired reservations every 30 seconds and releases their ticket inventory. Promo code usage is also restored when a reservation expires.

### Overbooking Prevention

Ticket inventory is updated using an atomic conditional SQL `UPDATE` inside a database transaction. This ensures that concurrent booking requests cannot reserve more tickets than the available capacity.

### Refund Policy

Full refunds are allowed before the event's configured `RefundCutoffUtc`. Refund requests after the cutoff are rejected.

When a booking is refunded, its ticket inventory is released. Promo code usage is not restored after a refund. This is an intentional business rule to prevent repeated use of limited promotional offers.

### Payment

The payment endpoint currently uses a demo implementation. A real payment gateway integration would be required for production.

### Organizer Revenue

The platform fee is 10% of net revenue after refunds.

## Verified Concurrency Test

A separate test event with a capacity of 50 tickets was used to verify the system under concurrent booking requests.

The test script sent 100 simultaneous booking requests.

| Measurement | Result |
|---|---:|
| Total requests | 100 |
| Successful bookings (HTTP 201) | 50 |
| Rejected bookings (HTTP 409) | 50 |
| Ticket capacity | 50 |
| Final tickets sold | 50 |
| Remaining tickets | 0 |


**Result: PASS — No overselling occurred.**

The final inventory was independently verified against the MySQL database.

### Concurrency Test Execution Evidence

The following screenshot shows the actual execution output of the concurrency test.

![Concurrency Test Output](https://private-user-images.githubusercontent.com/181765640/748323225-a3fa8f0a-6fd5-4de8-bb52-8e40456242b7.png)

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
### Database-Level Concurrency Verification

After the concurrent booking test, the ticket inventory was
verified directly in MySQL.

The database confirmed that the sold quantity never exceeded
the available capacity.

<img width="808" alt="MySQL Concurrency Verification" src="https://github.com/user-attachments/assets/09da1a2a-3408-4727-99bb-400aba0252a8" />

To verify concurrency at the database level, I checked the ticket inventory directly in MySQL after sending 100 simultaneous booking requests. The ticket capacity was 50, and the final sold quantity was exactly 50, with zero remaining. The other 50 requests were rejected with HTTP 409. This confirms that the database-level atomic conditional update prevented overselling.

### 3. Configure Application Settings

Configure the following settings using .NET User Secrets or environment variables:

```env
ConnectionStrings__DefaultConnection=YOUR_MYSQL_CONNECTION_STRING
Jwt__Key=YOUR_SECURE_JWT_SECRET
Jwt__Issuer=EventTicketing.Api
Jwt__Audience=EventTicketing.Client
```

An `.env.example` file is included as a configuration reference.

Never commit real database credentials or JWT secrets.

### 4. Restore Dependencies and Apply Migrations

```bash
cd EventTicketing.Api
dotnet restore
dotnet ef database update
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

## Known Limitations and Future Improvements

- Real payment gateway integration is not implemented; the payment endpoint is currently for demonstration.
- A frontend for browsing events, booking tickets, and viewing My Bookings is not included.
- Dedicated automated unit and integration test projects should be added.
- Production deployment would require additional monitoring, structured logging, and security hardening.
- Further improvements could include payment webhook handling, distributed background processing, and more comprehensive API testing.

## Project Status

The backend implementation, database migrations, concurrency verification, and reservation expiration verification have been completed.

The repository includes the implementation history through Git commits, setup documentation, and test execution evidence.

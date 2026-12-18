import json
import uuid
import getpass
import urllib.request
import urllib.error
import concurrent.futures
import threading
from datetime import datetime, timedelta, timezone
from collections import Counter

BASE = "http://localhost:5152"

def api(method, path, data=None, token=None):
    body = json.dumps(data).encode() if data is not None else None
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = f"Bearer {token}"

    req = urllib.request.Request(
        BASE + path, data=body, headers=headers, method=method
    )
    try:
        with urllib.request.urlopen(req, timeout=90) as response:
            raw = response.read().decode()
            return response.status, json.loads(raw) if raw else {}
    except urllib.error.HTTPError as e:
        raw = e.read().decode()
        try:
            result = json.loads(raw)
        except Exception:
            result = raw
        return e.code, result

def login(email, password):
    status, result = api("POST", "/api/Auth/login", {
        "email": email, "password": password
    })
    if status != 200:
        raise RuntimeError(f"Login failed: HTTP {status} - {result}")
    return result["token"]

print("=== Create / Login Organizer ===")
organizer_email = input("New organizer email: ").strip()
organizer_password = getpass.getpass("New organizer password (minimum 8 chars): ")

status, result = api("POST", "/api/Auth/register", {
    "email": organizer_email,
    "password": organizer_password,
    "role": "Organizer"
})

if status not in (200, 201):
    raise RuntimeError(
        f"Organizer registration failed: HTTP {status} - {result}"
    )

print("Organizer registration successful.")
organizer_token = login(organizer_email, organizer_password)
print("Organizer login successful.")

# Create a fresh customer for this test.
customer_email = f"concurrency-{uuid.uuid4().hex[:10]}@test.local"
customer_password = "Test@" + uuid.uuid4().hex[:16]

status, result = api("POST", "/api/Auth/register", {
    "email": customer_email,
    "password": customer_password,
    "role": "Customer"
})
if status not in (200, 201):
    raise RuntimeError(f"Customer registration failed: HTTP {status} - {result}")

customer_token = login(customer_email, customer_password)
print("Test customer registered and logged in.")

# Create a separate event with exactly 50 Regular tickets.
now = datetime.now(timezone.utc)
event_name = "Concurrency Test " + uuid.uuid4().hex[:8]

event_request = {
    "name": event_name,
    "description": "Automated 100-request overselling test",
    "startsAtUtc": (now + timedelta(days=3)).isoformat(),
    "refundCutoffUtc": (now + timedelta(days=1)).isoformat(),
    "ticketTypes": [
        {"name": "Regular", "capacity": 50, "unitPrice": 100}
    ]
}

status, event = api("POST", "/api/Events", event_request, organizer_token)
if status not in (200, 201):
    raise RuntimeError(f"Event creation failed: HTTP {status} - {event}")

ticket_id = event["ticketTypes"][0]["id"]
event_id = event["id"]

print(f"Test event created: ID={event_id}, TicketType ID={ticket_id}")
print("Capacity = 50")
print("Sending 100 simultaneous booking requests...")

barrier = threading.Barrier(100)

def book(_):
    try:
        barrier.wait(timeout=60)
        status, result = api("POST", "/api/Bookings", {
            "ticketTypeId": ticket_id,
            "quantity": 1,
            "promoCode": None
        }, customer_token)
        return {
            "status": status,
            "success": status == 201,
            "bookingCode": result.get("bookingCode") if isinstance(result, dict) else None,
            "response": result
        }
    except Exception as e:
        return {"status": 0, "success": False, "response": str(e)}

with concurrent.futures.ThreadPoolExecutor(max_workers=100) as executor:
    results = list(executor.map(book, range(100)))

successes = sum(1 for r in results if r["success"])
failures = len(results) - successes
status_counts = dict(Counter(str(r["status"]) for r in results))

report = {
    "eventId": event_id,
    "ticketTypeId": ticket_id,
    "capacity": 50,
    "totalRequests": 100,
    "successfulBookings": successes,
    "failedBookings": failures,
    "httpStatusCounts": status_counts,
    "testCustomer": customer_email,
    "results": results
}

with open("concurrency-results.json", "w") as f:
    json.dump(report, f, indent=2)

print("\n========== CONCURRENCY TEST RESULT ==========")
print(f"Total requests:       {len(results)}")
print(f"Successful bookings: {successes}")
print(f"Failed bookings:      {failures}")
print(f"HTTP status counts:   {status_counts}")
print(f"Event ID:             {event_id}")
print(f"Ticket Type ID:       {ticket_id}")
print("Detailed report:      concurrency-results.json")

if successes == 50 and failures == 50:
    print("\nPASS: Exactly 50 bookings succeeded; no overselling.")
else:
    print("\nCHECK REQUIRED: Result differs from expected 50/50.")
    print("Inspect concurrency-results.json and database Sold value.")

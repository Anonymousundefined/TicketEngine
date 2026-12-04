# High-Concurrency Ticket & Seat Booking Engine

A production-grade **ASP.NET Core (.NET 11) & PostgreSQL** REST API designed using **Clean Architecture** to eliminate race conditions and duplicate charges during high-demand ticket drops.

## Key Engineering Highlights
- **Pessimistic Row-Level Locking (`SELECT ... FOR UPDATE`):** Serializes concurrent transactions targeting the same seat row in PostgreSQL, preventing double-bookings under contention.
- **Idempotent Booking API (`Idempotency-Key`):** Persists request keys and serialized responses inside the booking transaction so network retries replay the original `201 Created` response without duplicate charges.
- **Clean Architecture:** Strict dependency separation across `Domain`, `Application`, `Infrastructure`, and `API` layers with automated EF Core migrations on startup.

## Load Test Benchmarks (k6)
Tested locally with **50 concurrent virtual users (VUs)** attempting to book the exact same seat (`Seat A1`) simultaneously:
- **Total Requests:** 50 simultaneous POST `/api/bookings`
- **Bookings Succeeded (`201 Created`):** **1** (Winning transaction latency: **631.13 ms**)
- **Conflicts Rejected (`409 Conflict`):** **49** (Median latency under lock contention: **642.26 ms**)
- **Double-Booking Rate:** **0.00%** (`100%` check pass rate)

## API Documentation
Interactive OpenAPI / Scalar documentation is available at `/scalar/v1`.
# TicketEngine

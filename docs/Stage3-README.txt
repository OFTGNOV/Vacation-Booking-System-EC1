MEMBER 2 — STAGE 3: SEARCH AND BOOKING INTEGRATION

Install: Stop IIS Express. Replace SearchResults.aspx, SearchResults.aspx.cs,
SearchResults.aspx.designer.cs and VacationDemoServices.ashx in your existing
project root. The handler should already be included with Build Action Content.
Keep your existing Web.config, database and other pages. Rebuild and run locally.
Start a fresh search (old page ViewState is not compatible with the new version).

Demo (default): Select flights and a cruise room, click Review selection, enter
fictional adult names and birth dates, then Confirm booking. Each adult results
in two flight requests. One room request uses the first adult's name. Demo
returns synthetic references, seat and room numbers, does not persist bookings,
and does not reserve inventory or enforce room capacity. It is local-only and
will be disabled in Live mode. Do not enter real passenger data for testing.

Proposed API contract (not yet confirmed by Members 3 and 4):
GET AirlineAvailabilityUrl?country=Jamaica&city=Kingston&date=2026-12-15
Response array: [{"airplane_id":"A01","flight_id":"F01","departure_date_time":"2026-12-15T08:00:00","price":320,"currency":"USD"}]
GET CruiseAvailabilityUrl?check_in_date=2026-12-15&check_out_date=2026-12-22
Response array: [{"cruise_name":"Caribbean Explorer","room_type":"Interior"}]
(or ["Interior"] if the service only supports room types)
POST AirlineBookingUrl, JSON body: {"flight_id":"F01","name":"Test Passenger","dob":"1999-04-10"}
Response: {"success":true,"booking_id":"F123","seat_number":"12A"}
POST CruiseBookingUrl, JSON body: {"room_type":"Interior","name":"Test Passenger","check_in_date":"2026-12-15","check_out_date":"2026-12-22","cruise_name":"Caribbean Explorer"}
Response: {"success":true,"booking_id":"C123","room_number":"201"}
booking_id is optional; cruise_name is optional in the request when the service
returns room types only. Agree a unique cruise identifier if names are not unique.

When actual endpoints are provided and formats confirmed, add/update keys in
EXISTING appSettings (do not replace the SQL connection string):
<add key="VacationServiceMode" value="Live" />
<add key="AirlineAvailabilityUrl" value="https://airline-host/availability" />
<add key="CruiseAvailabilityUrl" value="https://cruise-host/availability" />
<add key="AirlineBookingUrl" value="https://airline-host/book" />
<add key="CruiseBookingUrl" value="https://cruise-host/book" />
<add key="EnableLiveBookings" value="false" />
Only set EnableLiveBookings to true after confirming the contract, endpoint
security, capacity rules and testing with non-real data. Adapt clients for SOAP,
ASMX, field naming, authentication or response envelope differences if needed.
HTTPS is required for booking except local loopback HTTP. No TLS bypass.

The assignment's availability parameters do not specify arrival city or seat
count. Agree route matching and party capacity with Member 3; agree room capacity
and cruise ID with Member 4. Booking operations are separate requests, not an atomic
distributed transaction. On failure the UI shows confirmed earlier requests and
stops; no automatic retries or cancellation. A session token reduces duplicate
submissions of the same review, but durable idempotency, reconciliation and
cancellation require support from the actual services. Use test environments.

Tests: 1 and 2 adults, missing selection, invalid DOB, changing selected flight
after review, normal demo booking, duplicate submission, no flights (demo city
NoFlights), and real service error testing when the endpoints become available.
Source-reviewed only; Visual Studio/IIS Express build and tests must be run locally.

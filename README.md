# JTB Vacation Booking System & Airline System

**CIT4009 — Enterprise Computing I | Group Project**

An integrated **ASP.NET Web Forms (.NET Framework 4.7.2 / 4.8)** vacation booking platform backed by **MS SQL Server Express LocalDB (`(LocalDB)\MSSQLLocalDB`)**, featuring live flight search and seat-assigned reservations through the **Member 3 Airline System** web services.

---

## System Overview

| Module | Location | Database | Responsibilities |
| :--- | :--- | :--- | :--- |
| **Vacation Booking Site** (Members 1 & 2) | Root (`Default.aspx`, `Login.aspx`, `Register.aspx`, `SearchResults.aspx`) | `App_Data/JTBVacationBooking.mdf` (`DefaultConnection`) | User registration & PBKDF2 authentication, trip search form, hybrid Live Airline + Demo Cruise search & multi-adult booking workflow |
| **Airline System** (Member 3) | `Airline/` (`Default.aspx`, `Airplanes.aspx`, `Flights.aspx`, `Bookings.aspx`, `TestServices.aspx`, `Services/`) | `App_Data/AirlineSystem.mdf` (`AirlineConnection`) | 3NF fleet/schedule/booking database, rolling 30-day route seeding, transactional seat assignment (`1A`–`60F`), REST/JSON (`.ashx`) & SOAP 1.1 (`.asmx`) web services, and 5-page Admin & Test Portal |
| **Cruise Demo Stub** (Pending Member 4) | `VacationDemoServices.ashx` | In-memory demo | Simulates cruise availability & cabin booking while `CruiseServiceMode="Demo"`; ready to switch to `Live` when Member 4's endpoints are added to `Web.config` |

---

## Running in VS Code (No Visual Studio Required)

1. **Build (`Ctrl+Shift+B`):**
   ```powershell
   & "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" "JTBVacationBooking PROJECT.sln" /p:Configuration=Debug
   ```
2. **Start IIS Express (`Tasks: Run Task` → `Run (IIS Express)`):**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\start-server.ps1 -OpenBrowser
   ```
   - **Main Vacation Site:** `http://localhost:54381/Default.aspx` (Demo login: `demo@jtbvacation.com` / `Demo@1234`)
   - **Airline Admin Portal:** `http://localhost:54381/Airline/Default.aspx`
   - **Interactive Service Tester:** `http://localhost:54381/Airline/TestServices.aspx`
   - **SOAP / WSDL Page:** `http://localhost:54381/Airline/Services/AirlineWebService.asmx`
3. **Inspect LocalDB Tables in Terminal:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\App_Data\inspect-db.ps1
   ```

---

## Member 3 Airline Web Service Contracts

### 1. Retrieve Available Flights
- **REST/JSON (`GET`):** `/Airline/Services/AirlineAvailability.ashx?country=Jamaica&city=Kingston&date=2026-12-15`
  ```json
  [
    {
      "airplane_id": "AP-737-01",
      "flight_id": "JM-KIN-20261215-1",
      "departure_date_time": "2026-12-15T08:15:00",
      "price": 285.00,
      "currency": "USD",
      "airline_name": "Caribbean Airlines",
      "aircraft_model": "Boeing 737 MAX 8",
      "arrival_country": "United States",
      "arrival_city": "Miami",
      "available_seats": 144
    }
  ]
  ```
- **SOAP 1.1 (`AirlineWebService.asmx`):** `GetAvailableFlights(string country, string city, string date)`

### 2. Book a Flight & Assign Seat
- **REST/JSON (`POST`):** `/Airline/Services/AirlineBooking.ashx`
  - Request: `{"flight_id":"JM-KIN-20261215-1","name":"Jane Doe","dob":"1998-05-14"}`
  - Response: `{"success":true,"booking_id":"AIR-261130-A1B2C3","seat_number":"1A","flight_id":"JM-KIN-20261215-1","airplane_id":"AP-737-01","passenger_name":"Jane Doe"}`
- **SOAP 1.1 (`AirlineWebService.asmx`):** `BookFlight(string flight_id, string passenger_name, string dob)`

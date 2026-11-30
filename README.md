# JTB Vacation Booking System

**CIT4009 — Enterprise Computing I | University of Technology, Jamaica**

## About

The **JTB (Jamaica Tourist Board) Vacation Booking System** is a service-oriented **ASP.NET Web Forms** travel reservation platform developed for **Enterprise Computing I**. It allows travelers to register an account, plan round-trip getaways across Caribbean and international destinations, compare live flight schedules alongside cruise cabin options, and book multi-passenger itineraries in one unified workflow.

Behind the storefront, the platform models an enterprise multi-system integration architecture:
- The **Main Vacation Booking Portal** handles customer authentication, input validation, trip search, and multi-adult reservation orchestration.
- The **Airline System (Member 3)** manages its own normalized **3NF SQL Server database**, aircraft fleet geometry, rolling flight schedules, transactional seat allocation (`1A`–`60F`), a **5-page Airline Admin & Verification Portal**, and dual **REST/JSON (`.ashx`)** and **SOAP 1.1 (`.asmx` + WSDL)** web services.
- A **Hybrid Service Layer** runs **Live Airline** searches and seat bookings against SQL Server while keeping **Cruise** availability and cabin reservations active in local **Demo** mode until Member 4's Cruise System endpoints are connected.

---

## Architecture Overview

```mermaid
flowchart LR
    subgraph Client["Web Browser"]
        MainUI["Vacation Booking UI (Login, Search, Results)"]
        AirPortal["Airline Admin Portal (Dashboard, Fleet, Flights, Manifest, Tester)"]
    end

    subgraph App["JTBVacationBooking ASP.NET Web Application"]
        SearchOrchestrator["SearchResults.aspx.cs (Hybrid Service Client)"]
        JsonEndpoints["AirlineAvailability.ashx & AirlineBooking.ashx (REST/JSON)"]
        SoapEndpoint["AirlineWebService.asmx (SOAP 1.1 & WSDL)"]
        DemoCruise["VacationDemoServices.ashx (Cruise Demo Stub)"]
        AirlineBiz["AirlineService.cs (ADO.NET, LINQ & Serializable SQL Tx)"]
        DbInit["VacationDatabaseHelper & AirlineDatabaseHelper"]
    end

    subgraph SQL["MS SQL Server ((LocalDB)\\MSSQLLocalDB)"]
        VacDB["JTBVacationBooking_Local (JTBVacationBooking.mdf: Users)"]
        AirDB["AirlineSystem_Local (AirlineSystem.mdf: Airplanes, Flights, FlightBookings)"]
    end

    MainUI --> SearchOrchestrator
    MainUI --> DbInit
    SearchOrchestrator -->|"Live HTTP/JSON"| JsonEndpoints
    SearchOrchestrator -->|"Demo HTTP/JSON"| DemoCruise
    AirPortal --> AirlineBiz
    AirPortal -->|"Live Loopback Tests"| JsonEndpoints
    AirPortal -->|"Live Loopback Tests"| SoapEndpoint
    JsonEndpoints --> AirlineBiz
    SoapEndpoint --> AirlineBiz
    AirlineBiz --> DbInit
    DbInit --> VacDB
    DbInit --> AirDB
```

---

## Technology Stack

- **Framework:** ASP.NET Web Forms (`.NET Framework 4.7.2 / 4.8`, C#)
- **Web Services:** Session-less HTTP/JSON Handlers (`IHttpHandler` `.ashx`) & Traditional ASP.NET SOAP 1.1 Web Services (`[WebService]` / `[WebMethod]` `.asmx` + WSDL)
- **Database:** MS SQL Server Express LocalDB (`(LocalDB)\MSSQLLocalDB`) with **ADO.NET**, **LINQ**, **3NF relational schemas**, and **`Serializable` SQL transactions** (`UPDLOCK, HOLDLOCK`)
- **Security:** PBKDF2-HMAC-SHA1 salted password hashing (150,000 iterations, constant-time comparison), Forms & Session authentication, `HttpOnly` cookies, `ViewStateUserKey` binding, and one-time booking review tokens
- **Frontend:** Semantic HTML5 (`<search>`, `<datalist>`, `<fieldset>`), modern responsive CSS3 (`@container` queries, sticky table headers, `accent-color` with `@supports not` fallbacks, WCAG `aria-current="page"` navigation)
- **IDE & Tooling:** Fully runnable in **VS Code + MSBuild 4.8 + IIS Express** (zero Visual Studio dependency) as well as **Visual Studio 2022**

---

## Project Structure

```text
Vacation-Booking-System-EC1/
├── JTBVacationBooking.sln                      # Visual Studio / MSBuild Solution
├── README.md                                   # Project documentation
├── LICENSE                                     # Repository license
├── .gitignore                                  # Build, IIS Express & LocalDB ignore rules
├── .vscode/
│   ├── tasks.json                              # Build, Run IIS Express, Inspect DB & CLI Test tasks
│   ├── settings.json                           # Pre-configured VS Code SQL Server (mssql) profiles
│   └── extensions.json                         # Recommended VS Code extensions
├── docs/
│   └── Stage3-README.txt                       # Stage 3 web service contract & integration notes
├── scripts/
│   ├── start-server.ps1                        # Zero-VS IIS Express launcher (HTTP :54381 / HTTPS :44381)
│   ├── inspect-db.ps1                          # Terminal viewer for both LocalDB databases
│   └── test-airline-services.ps1               # Automated CLI test suite for REST/JSON & SOAP services
└── JTBVacationBooking/                         # Main ASP.NET Web Forms Project
    ├── JTBVacationBooking.csproj
    ├── Web.config                              # Connection strings & per-provider Live/Demo toggles
    ├── Global.asax / Global.asax.cs            # TLS 1.2 & automatic LocalDB startup initialization
    ├── Site.Master                             # Main Vacation Booking layout & navigation
    ├── Default.aspx                            # Vacation search form with live route autocomplete
    ├── Login.aspx / Register.aspx / Logout.aspx# Customer registration & authentication pages
    ├── SearchResults.aspx                      # Flight/cruise selection, review & multi-adult booking
    ├── Content/
    │   └── Site.css                            # Main Vacation Booking stylesheet
    ├── Models/
    │   ├── PasswordHasher.cs                   # PBKDF2 password hashing & fixed-time verification
    │   └── VacationDatabaseHelper.cs           # Auto-initializer for JTBVacationBooking.mdf & demo user
    ├── Services/
    │   └── VacationDemoServices.ashx           # Local Demo service stub (active for Cruise until Member 4)
    ├── App_Data/
    │   ├── airline-schema.sql                  # 3NF Airline relational schema & indexes
    │   ├── AirlineSystem.mdf                   # Auto-created Airline LocalDB database (git-ignored)
    │   └── JTBVacationBooking.mdf              # Auto-created Vacation LocalDB database (git-ignored)
    ├── Database/
    │   └── CreateDatabase.sql                  # Standalone SQL script for dbo.Users (SQL Express compatible)
    └── Airline/                                # Member 3 — Airline System Module
        ├── Airline.Master                      # Dedicated Airline Admin Portal master layout
        ├── Default.aspx                        # Operational KPI dashboard, endpoints & upcoming flights
        ├── Airplanes.aspx                      # Fleet registration, seat geometry & active status CRUD
        ├── Flights.aspx                        # Flight schedule, route filtering & fare CRUD
        ├── Bookings.aspx                       # Passenger seat manifest & seat-releasing cancellation
        ├── TestServices.aspx                   # Interactive browser harness for REST/JSON & SOAP 1.1
        ├── Content/
        │   └── Airline.css                     # Airline Admin Portal stylesheet (container-queried tables)
        ├── Models/
        │   ├── AirlineDatabaseHelper.cs        # Auto-initializer for AirlineSystem.mdf & 30-day route seeder
        │   ├── AirlineModels.cs                # Entities & JSON/SOAP-serializable DTOs
        │   └── AirlineService.cs               # Shared ADO.NET + LINQ repository & seat allocation engine
        └── Services/
            ├── AirlineAvailability.ashx        # Live REST/JSON flight availability endpoint
            ├── AirlineBooking.ashx             # Live REST/JSON flight booking & seat assignment endpoint
            └── AirlineWebService.asmx          # Live ASP.NET SOAP 1.1 Web Service & WSDL
```

---

## Group Modules & Implementation Status

- [x] **Member 1 — Vacation Booking System (Frontend & User Accounts)**
  - User registration (`Register.aspx`), login (`Login.aspx`), and session logout (`Logout.aspx`) with PBKDF2 salted password hashing (`dbo.Users`).
  - Responsive JTB Vacation Booking storefront (`Site.Master`, `Content/Site.css`).
  - Validated trip search form (`Default.aspx`) with origin/destination country & city, travel dates, 1–8 adults, and live `<datalist>` route suggestions.
- [x] **Member 2 — Vacation Booking System (Search & Reservations)**
  - Connected `SearchResults.aspx` to the Airline and Cruise web services over HTTP/JSON.
  - Departure flight, return flight, and cruise cabin radio selection with session-bound review tokens to prevent duplicate submissions.
  - Per-adult passenger name & DOB validation (`18+` on departure) and multi-leg reservation confirmation.
- [x] **Member 3 — Airline System**
  - Dedicated **3NF SQL Server database** (`AirlineSystem_Local` / `App_Data/AirlineSystem.mdf`) storing `dbo.Airplanes`, `dbo.Flights`, and `dbo.FlightBookings`.
  - Automatic startup initialization & idempotent **rolling 30-day schedule seeder** across 7 international and Caribbean cities.
  - **Available Flights Web Service** accepting `country`, `city`, and `date` and returning `airplane_id`, `flight_id`, `departure_date_time`, and `price` (exposed over both REST/JSON and SOAP 1.1).
  - **Flight Booking Web Service** accepting `flight_id`, passenger `name`, and `dob`, locking inventory in a `Serializable` transaction, and assigning sequential seats (`1A`, `1B`, ...) with filtered unique index protection (`UX_FlightBookings_ActiveSeat`).
  - **5-page Airline Admin Portal & Interactive Test Console** (`/Airline/Default.aspx`, `Airplanes.aspx`, `Flights.aspx`, `Bookings.aspx`, `TestServices.aspx`).
- [ ] **Member 4 — Cruise Admin System *(Ready to Plug In)***
  - Currently simulated locally via `Services/VacationDemoServices.ashx` (`CruiseServiceMode="Demo"`).
  - Once Member 4's Cruise endpoints are ready, update `CruiseServiceMode="Live"`, `CruiseAvailabilityUrl`, and `CruiseBookingUrl` in `JTBVacationBooking/Web.config`.

---

## Airline Database Schema (3NF) & Seeded Routes

| Database | Table | Primary Key | Key Columns & Constraints |
| :--- | :--- | :--- | :--- |
| `JTBVacationBooking_Local` | `dbo.Users` | `UserId` (`IDENTITY`) | `FullName`, `Email` (`UNIQUE`), `PasswordHash`, `PasswordSalt`, `IsActive`, `CreatedAt` |
| `AirlineSystem_Local` | `dbo.Airplanes` | `AirplaneId` | `AirlineName`, `Model`, `SeatRows` (1–60), `SeatsPerRow` (1–6), `SeatCapacity` (`PERSISTED` computed `SeatRows * SeatsPerRow`), `IsActive` |
| `AirlineSystem_Local` | `dbo.Flights` | `FlightId` | `AirplaneId` (FK), `DepartureCountry`, `DepartureCity`, `ArrivalCountry`, `ArrivalCity`, `DepartureDateTime`, `Price`, `Currency`, `Status` |
| `AirlineSystem_Local` | `dbo.FlightBookings` | `BookingSeq` (`IDENTITY`) | `BookingCode` (`UNIQUE`), `FlightId` (FK), `PassengerName`, `PassengerDob`, `SeatNumber`, `Status` + unique filtered index on `(FlightId, SeatNumber) WHERE Status = 'Confirmed'` |

### Auto-Seeded Rolling 30-Day Route Network
On application startup, `AirlineDatabaseHelper` ensures morning and afternoon departures exist for the next **30 days** from each of the following cities:

| Departure Country | Departure City | Sample Direct Destinations | Assigned Fleet |
| :--- | :--- | :--- | :--- |
| **Jamaica** | Kingston | Miami (USA), New York (USA) | `AP-737-01`, `AP-A320-02` |
| **Jamaica** | Montego Bay | Miami (USA), Toronto (Canada) | `AP-737-04`, `AP-A220-05` |
| **United States** | Miami | Kingston (Jamaica), Montego Bay (Jamaica) | `AP-737-01`, `AP-737-04` |
| **United States** | New York | Kingston (Jamaica), Bridgetown (Barbados) | `AP-A320-02`, `AP-737-04` |
| **Canada** | Toronto | Montego Bay (Jamaica), Kingston (Jamaica) | `AP-A220-05`, `AP-737-01` |
| **United Kingdom** | London | Kingston (Jamaica), Bridgetown (Barbados) | `AP-787-03` |
| **Barbados** | Bridgetown | Kingston (Jamaica), Miami (USA) | `AP-E190-06`, `AP-737-01` |

---

## Airline Web Service API Reference

### 1. Retrieve Available Flights
- **REST/JSON Endpoint:** `GET /Airline/Services/AirlineAvailability.ashx?country=Jamaica&city=Kingston&date=2026-12-15`
- **SOAP 1.1 Operation:** `AirlineWebService.asmx` → `GetAvailableFlights(string country, string city, string date)`
- **Sample `200 OK` JSON Response:**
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

### 2. Book Flight & Assign Seat
- **REST/JSON Endpoint:** `POST /Airline/Services/AirlineBooking.ashx`
  ```json
  {
    "flight_id": "JM-KIN-20261215-1",
    "name": "Andre Campbell",
    "dob": "1995-03-14"
  }
  ```
- **SOAP 1.1 Operation:** `AirlineWebService.asmx` → `BookFlight(string flight_id, string passenger_name, string dob)`
- **Sample `200 OK` JSON Response:**
  ```json
  {
    "success": true,
    "booking_id": "AIR-261130-3FC1B7",
    "seat_number": "1A",
    "flight_id": "JM-KIN-20261215-1",
    "airplane_id": "AP-737-01",
    "passenger_name": "Andre Campbell",
    "error": null
  }
  ```
- **Error Responses:** `400 Bad Request` (missing/invalid fields or past flight), `404 Not Found` (unknown `flight_id`), `405 Method Not Allowed`, `409 Conflict` (flight full or cancelled).

---

## Running & Testing the Project

### Option A: VS Code + MSBuild (No Visual Studio Required)

1. **Build the solution:**
   - Press `Ctrl+Shift+B` in VS Code, or run:
     ```powershell
     & "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" JTBVacationBooking.sln /p:Configuration=Debug
     ```
2. **Start IIS Express:**
   - Press `Ctrl+Shift+P` → `Tasks: Run Task` → **`Run (IIS Express)`**, or run:
     ```powershell
     powershell -ExecutionPolicy Bypass -File .\scripts\start-server.ps1 -OpenBrowser
     ```
   - Both LocalDB databases (`JTBVacationBooking.mdf` and `AirlineSystem.mdf`) are created, migrated, and seeded automatically on first launch.
3. **Key Local URLs:**
   - **Main Vacation Site:** `http://localhost:54381/Default.aspx`
   - **Airline Admin Portal:** `http://localhost:54381/Airline/Default.aspx`
   - **Interactive Web Service Tester:** `http://localhost:54381/Airline/TestServices.aspx`
   - **SOAP / WSDL Description:** `http://localhost:54381/Airline/Services/AirlineWebService.asmx?WSDL`
4. **Demo Traveler Credentials:**
   - **Email:** `demo@jtbvacation.com`
   - **Password:** `Demo@1234`
5. **Inspect LocalDB Tables & Run Automated CLI Service Tests:**
   - View all tables in terminal (`Tasks: Run Task` → **`Inspect Databases (Terminal)`**):
     ```powershell
     powershell -ExecutionPolicy Bypass -File .\scripts\inspect-db.ps1
     ```
   - Run automated REST/JSON + SOAP verification while IIS Express is running (`Tasks: Run Task` → **`Test Airline Web Services (CLI)`**):
     ```powershell
     powershell -ExecutionPolicy Bypass -File .\scripts\test-airline-services.ps1 -BaseUrl "http://localhost:54381"
     ```
   - Or install the recommended **`ms-mssql.mssql`** extension in VS Code to browse `AirlineSystem LocalDB` and `JTBVacationBooking LocalDB` visually from the pre-configured `.vscode/settings.json` profiles.

### Option B: Visual Studio 2022 (School Lab / SQL Express)

1. Open `JTBVacationBooking.sln` in Visual Studio and press `F5`.
2. If using `(LocalDB)\MSSQLLocalDB` (default), both databases initialize automatically with zero manual SQL setup.
3. If a teammate prefers `.\SQLEXPRESS`, run `JTBVacationBooking/Database/CreateDatabase.sql` and `JTBVacationBooking/App_Data/airline-schema.sql` in SSMS and point `DefaultConnection` / `AirlineConnection` in `JTBVacationBooking/Web.config` to `Data Source=.\SQLEXPRESS`.

# JTB Vacation Booking System

**CIT4009 — Enterprise Computing I | University of Technology, Jamaica**

## About

The **JTB (Jamaica Tourist Board) Vacation Booking System** is a service-oriented **ASP.NET Web Forms** travel reservation platform developed for **Enterprise Computing I**. It allows travelers to register an account, plan round-trip getaways across Caribbean and international destinations, compare live flight schedules alongside live cruise cabin tiers, and book multi-passenger itineraries in one unified workflow.

Behind the storefront, the platform models an enterprise multi-system integration architecture:
- The **Main Vacation Booking Portal** handles customer authentication, input validation, trip search, and multi-adult reservation orchestration.
- The **Airline System (Member 3)** manages its own normalized **3NF SQL Server database** (`AirlineSystem.mdf`), aircraft fleet geometry, rolling flight schedules, transactional seat allocation (`1A`–`60F`), a **5-page Airline Admin & Verification Portal**, and dual **REST/JSON (`.ashx`)** and **SOAP 1.1 (`.asmx` + WSDL)** web services.
- The **Cruise Admin System (Member 4)** manages its own dedicated **3NF SQL Server database** (`CruiseSystem.mdf`), cruise ship fleet, room categories, numbered deck cabins (`201`–`502`), half-open date-overlap room locking (`CheckIn < ExistingOut AND CheckOut > ExistingIn`), a **5-page Cruise Admin & Verification Portal**, and dual **REST/JSON (`.ashx`)** and **SOAP 1.1 (`.asmx` + WSDL)** web services.
- **Shared Portal & Service Infrastructure** (`AdminPortal.css`, `WebServiceUtility.cs`, and `VacationDatabaseHelper.cs`) unifies database script execution, JSON/SOAP loopback helpers, and responsive container-queried portal theming across both admin systems.

---

## Architecture Overview

```mermaid
flowchart LR
    subgraph Client["Web Browser"]
        MainUI["Vacation Booking UI (Login, Search, Results)"]
        AirPortal["Airline Admin Portal (/Airline/)"]
        CruPortal["Cruise Admin Portal (/Cruise/)"]
    end

    subgraph App["JTBVacationBooking ASP.NET Web Application"]
        SearchOrchestrator["SearchResults.aspx.cs (Live Service Client)"]
        AirJson["AirlineAvailability.ashx & AirlineBooking.ashx"]
        AirSoap["AirlineWebService.asmx (SOAP 1.1 & WSDL)"]
        CruJson["CruiseAvailability.ashx & CruiseBooking.ashx"]
        CruSoap["CruiseWebService.asmx (SOAP 1.1 & WSDL)"]
        AirBiz["AirlineService.cs (Serializable Seat Tx)"]
        CruBiz["CruiseService.cs (Serializable Date-Range Cabin Tx)"]
        SharedInfra["VacationDatabaseHelper, WebServiceUtility & AdminPortal.css"]
    end

    subgraph SQL["MS SQL Server ((LocalDB)\\MSSQLLocalDB)"]
        VacDB["JTBVacationBooking_Local (Users)"]
        AirDB["AirlineSystem_Local (Airplanes, Flights, FlightBookings)"]
        CruDB["CruiseSystem_Local (Cruises, RoomTypes, CruiseRooms, CruiseBookings)"]
    end

    MainUI --> SearchOrchestrator
    MainUI --> SharedInfra
    SearchOrchestrator -->|"Live HTTP/JSON"| AirJson
    SearchOrchestrator -->|"Live HTTP/JSON"| CruJson
    AirPortal --> AirBiz
    AirPortal -->|"Loopback Tests"| AirJson
    AirPortal -->|"Loopback Tests"| AirSoap
    CruPortal --> CruBiz
    CruPortal -->|"Loopback Tests"| CruJson
    CruPortal -->|"Loopback Tests"| CruSoap
    AirJson --> AirBiz
    AirSoap --> AirBiz
    CruJson --> CruBiz
    CruSoap --> CruBiz
    AirBiz --> SharedInfra
    CruBiz --> SharedInfra
    SharedInfra --> VacDB
    SharedInfra --> AirDB
    SharedInfra --> CruDB
```

---

## Technology Stack

- **Framework:** ASP.NET Web Forms (`.NET Framework 4.7.2 / 4.8`, C#)
- **Web Services:** Session-less HTTP/JSON Handlers (`IHttpHandler` `.ashx`) & Traditional ASP.NET SOAP 1.1 Web Services (`[WebService]` / `[WebMethod]` `.asmx` + WSDL)
- **Database:** MS SQL Server Express LocalDB (`(LocalDB)\MSSQLLocalDB`) with **ADO.NET**, **LINQ**, **3NF relational schemas**, and **`Serializable` SQL transactions** (`UPDLOCK, HOLDLOCK`)
- **Security:** PBKDF2-HMAC-SHA1 salted password hashing (150,000 iterations, constant-time comparison), Forms & Session authentication, `HttpOnly` cookies, `ViewStateUserKey` binding, and one-time booking review tokens
- **Frontend:** Semantic HTML5 (`<search>`, `<datalist>`, `<fieldset>`), modern responsive CSS3 (`@layer`, `@container` queries, sticky table headers, portal design tokens, `accent-color` with `@supports not` fallbacks, WCAG `aria-current="page"` navigation & `forced-colors` support)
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
│   ├── inspect-db.ps1                          # Terminal viewer for Vacation, Airline & Cruise LocalDBs
│   ├── test-airline-services.ps1               # Automated CLI test suite for Airline REST/JSON & SOAP
│   └── test-cruise-services.ps1                # Automated CLI test suite for Cruise REST/JSON & SOAP
└── JTBVacationBooking/                         # Main ASP.NET Web Forms Project
    ├── JTBVacationBooking.csproj
    ├── Web.config                              # Connection strings & Live/Demo provider settings
    ├── Global.asax / Global.asax.cs            # TLS 1.2 & automatic LocalDB startup initialization
    ├── Site.Master                             # Main Vacation Booking layout & portal navigation
    ├── Default.aspx                            # Vacation search form with live route autocomplete
    ├── Login.aspx / Register.aspx / Logout.aspx# Customer registration & authentication pages
    ├── SearchResults.aspx                      # Live flight/cruise selection, review & multi-adult booking
    ├── Content/
    │   ├── Site.css                            # Main Vacation Booking stylesheet
    │   └── AdminPortal.css                     # Shared Airline (Navy/Teal) & Cruise (Indigo/Coral) portal stylesheet
    ├── Models/
    │   ├── PasswordHasher.cs                   # PBKDF2 password hashing & fixed-time verification
    │   ├── VacationDatabaseHelper.cs           # LocalDB catalog online helper, schema script runner & demo user
    │   └── WebServiceUtility.cs                # Shared JSON, ISO date, code regex, HTTP & SOAP XML helpers
    ├── Services/
    │   └── VacationDemoServices.ashx           # Optional local Demo service fallback
    ├── App_Data/
    │   ├── airline-schema.sql                  # 3NF Airline relational schema & indexes
    │   ├── cruise-schema.sql                   # 3NF Cruise relational schema & indexes
    │   ├── AirlineSystem.mdf                   # Auto-created Airline LocalDB database (git-ignored)
    │   ├── CruiseSystem.mdf                    # Auto-created Cruise LocalDB database (git-ignored)
    │   └── JTBVacationBooking.mdf              # Auto-created Vacation LocalDB database (git-ignored)
    ├── Database/
    │   └── CreateDatabase.sql                  # Standalone SQL script for dbo.Users (SQL Express compatible)
    ├── Airline/                                # Member 3 — Airline System Module
    │   ├── Airline.Master
    │   ├── Default.aspx / Airplanes.aspx / Flights.aspx / Bookings.aspx / TestServices.aspx
    │   ├── Models/ (AirlineDatabaseHelper.cs, AirlineModels.cs, AirlineService.cs)
    │   └── Services/ (AirlineAvailability.ashx, AirlineBooking.ashx, AirlineWebService.asmx)
    └── Cruise/                                 # Member 4 — Cruise Admin System Module
        ├── Cruise.Master                       # Dedicated Cruise Admin Portal master layout
        ├── Default.aspx                        # Operational KPI dashboard, endpoints & fleet summary
        ├── Cruises.aspx                        # Cruise ship registration, ports & active status CRUD
        ├── Rooms.aspx                          # Room types catalog, cabin CRUD, batch generator & date inspector
        ├── Bookings.aspx                       # Guest cabin manifest & room-releasing cancellation
        ├── TestServices.aspx                   # Interactive browser harness for Cruise REST/JSON & SOAP 1.1
        ├── Models/
        │   ├── CruiseDatabaseHelper.cs         # Auto-initializer for CruiseSystem.mdf & 3-ship/28-cabin seeder
        │   ├── CruiseModels.cs                 # Entities & JSON/SOAP-serializable DTOs
        │   └── CruiseService.cs                # Shared ADO.NET + LINQ repository & date-overlap cabin allocator
        └── Services/
            ├── CruiseAvailability.ashx         # Live REST/JSON cruise availability endpoint
            ├── CruiseBooking.ashx              # Live REST/JSON cruise booking & room assignment endpoint
            └── CruiseWebService.asmx           # Live ASP.NET SOAP 1.1 Web Service & WSDL
```

---

## Group Modules & Implementation Status

- [x] **Member 1 — Vacation Booking System (Frontend & User Accounts)**
  - User registration (`Register.aspx`), login (`Login.aspx`), and session logout (`Logout.aspx`) with PBKDF2 salted password hashing (`dbo.Users`).
  - Responsive JTB Vacation Booking storefront (`Site.Master`, `Content/Site.css`).
  - Validated trip search form (`Default.aspx`) with origin/destination country & city, travel dates, 1–8 adults, and live `<datalist>` route suggestions.
- [x] **Member 2 — Vacation Booking System (Search & Reservations)**
  - Connected `SearchResults.aspx` to the live Airline and Cruise web services over HTTP/JSON.
  - Departure flight, return flight, and cruise cabin radio selection with session-bound review tokens to prevent duplicate submissions.
  - Per-adult passenger name & DOB validation (`18+` on departure) and multi-leg reservation confirmation.
- [x] **Member 3 — Airline System**
  - Dedicated **3NF SQL Server database** (`AirlineSystem_Local` / `App_Data/AirlineSystem.mdf`) storing `dbo.Airplanes`, `dbo.Flights`, and `dbo.FlightBookings`.
  - Automatic startup initialization & idempotent **rolling 30-day schedule seeder** across 7 international and Caribbean cities.
  - **Available Flights Web Service** (`AirlineAvailability.ashx` & SOAP `GetAvailableFlights`) and **Flight Booking Web Service** (`AirlineBooking.ashx` & SOAP `BookFlight`) with `Serializable` sequential seat assignment (`1A`–`60F`).
  - **5-page Airline Admin Portal & Interactive Test Console** (`/Airline/`).
- [x] **Member 4 — Cruise Admin System**
  - Dedicated **3NF SQL Server database** (`CruiseSystem_Local` / `App_Data/CruiseSystem.mdf`) storing `dbo.Cruises`, `dbo.RoomTypes`, `dbo.CruiseRooms`, and `dbo.CruiseBookings`.
  - Automatic startup initialization & idempotent seeder with **3 ships** (`Caribbean Explorer`, `Island Voyager`, `Jamaica Horizon`), **4 room categories** (`Interior`, `Ocean View`, `Balcony`, `Suite`), and **28 numbered cabins**.
  - **Cruise Availability Web Service** accepting `check_in_date` and `check_out_date` and returning available room types, rates, occupancy, and open cabin counts (exposed over both REST/JSON and SOAP 1.1).
  - **Cruise Booking Web Service** accepting `room_type`, `name`, `check_in_date`, `check_out_date`, and optional `cruise_name`, locking inventory in a `Serializable` transaction (`UPDLOCK, HOLDLOCK`) with half-open date-overlap detection (`CheckIn < ExistingOut AND CheckOut > ExistingIn`), and assigning the lowest-numbered free cabin.
  - **5-page Cruise Admin Portal & Interactive Test Console** (`/Cruise/Default.aspx`, `Cruises.aspx`, `Rooms.aspx`, `Bookings.aspx`, `TestServices.aspx`).

---

## Database Schemas (3NF) & Seeded Inventory

| Database | Table | Primary Key | Key Columns & Constraints |
| :--- | :--- | :--- | :--- |
| `JTBVacationBooking_Local` | `dbo.Users` | `UserId` (`IDENTITY`) | `FullName`, `Email` (`UNIQUE`), `PasswordHash`, `PasswordSalt`, `IsActive`, `CreatedAt` |
| `AirlineSystem_Local` | `dbo.Airplanes` | `AirplaneId` | `AirlineName`, `Model`, `SeatRows` (1–60), `SeatsPerRow` (1–6), `SeatCapacity` (`PERSISTED`), `IsActive` |
| `AirlineSystem_Local` | `dbo.Flights` | `FlightId` | `AirplaneId` (FK), `DepartureCountry`, `DepartureCity`, `ArrivalCountry`, `ArrivalCity`, `DepartureDateTime`, `Price`, `Currency`, `Status` |
| `AirlineSystem_Local` | `dbo.FlightBookings` | `BookingSeq` (`IDENTITY`) | `BookingCode` (`UNIQUE`), `FlightId` (FK), `PassengerName`, `PassengerDob`, `SeatNumber`, `Status` + filtered unique seat index |
| `CruiseSystem_Local` | `dbo.Cruises` | `CruiseId` | `CruiseName` (`UNIQUE`), `CruiseLine`, `DeparturePort`, `DestinationRegion`, `IsActive` |
| `CruiseSystem_Local` | `dbo.RoomTypes` | `RoomTypeId` | `TypeName` (`UNIQUE`), `Description`, `MaxOccupancy` (1–10), `DefaultNightlyRate`, `Currency` |
| `CruiseSystem_Local` | `dbo.CruiseRooms` | `RoomId` (`IDENTITY`) | `CruiseId` (FK), `RoomTypeId` (FK), `RoomNumber` (`UNIQUE` per `CruiseId`), `DeckNumber` (1–20), `NightlyRate`, `IsAvailable` |
| `CruiseSystem_Local` | `dbo.CruiseBookings` | `BookingSeq` (`IDENTITY`) | `BookingCode` (`UNIQUE`), `RoomId` (FK), `GuestName`, `CheckInDate`, `CheckOutDate` (`> CheckInDate`), `TotalPrice`, `Status` |

### Seeded Cruise Fleet (28 Numbered Cabins)

| Cruise ID | Ship Name | Cruise Line | Home Port & Region | Cabin Distribution |
| :--- | :--- | :--- | :--- | :--- |
| `CRU-CE-01` | **Caribbean Explorer** | JTB Ocean Voyages | Falmouth, Jamaica → Western Caribbean | 11 cabins: Interior `201`–`204`, Ocean View `301`–`303`, Balcony `401`–`402`, Suite `501`–`502` |
| `CRU-IV-02` | **Island Voyager** | Royal Antilles Line | Montego Bay, Jamaica → Eastern Caribbean | 9 cabins: Interior `201`–`202`, Ocean View `301`–`302`, Balcony `401`–`403`, Suite `501`–`502` |
| `CRU-JH-03` | **Jamaica Horizon** | Blue Mountain Cruises | Ocho Rios, Jamaica → Southern Caribbean | 8 cabins: Interior `201`–`202`, Ocean View `301`–`302`, Balcony `401`–`402`, Suite `501`–`502` |

---

## Web Service API Reference

### Airline System (Member 3)
1. **Available Flights:**
   - **REST/JSON:** `GET /Airline/Services/AirlineAvailability.ashx?country=Jamaica&city=Kingston&date=2026-12-15`
   - **SOAP 1.1:** `AirlineWebService.asmx` → `GetAvailableFlights(country, city, date)`
2. **Book Flight & Assign Seat:**
   - **REST/JSON:** `POST /Airline/Services/AirlineBooking.ashx` (`{"flight_id":"JM-KIN-20261215-1","name":"Andre Campbell","dob":"1995-03-14"}`)
   - **SOAP 1.1:** `AirlineWebService.asmx` → `BookFlight(flight_id, passenger_name, dob)`

### Cruise Admin System (Member 4)
1. **Available Cruise Room Types:**
   - **REST/JSON:** `GET /Cruise/Services/CruiseAvailability.ashx?check_in_date=2026-12-15&check_out_date=2026-12-22`
   - **SOAP 1.1:** `CruiseWebService.asmx` → `GetAvailableCruiseRooms(check_in_date, check_out_date)`
   - **Sample `200 OK` JSON Response:**
     ```json
     [
       {
         "cruise_id": "CRU-CE-01",
         "cruise_name": "Caribbean Explorer",
         "cruise_line": "JTB Ocean Voyages",
         "departure_port": "Falmouth, Jamaica",
         "room_type": "Ocean View",
         "room_type_id": "RT-OCV",
         "description": "Picture-window stateroom overlooking Caribbean waters.",
         "max_occupancy": 3,
         "nightly_rate": 195.00,
         "nights": 7,
         "total_price": 1365.00,
         "currency": "USD",
         "available_rooms": 3
       }
     ]
     ```
2. **Book Cruise Room & Assign Cabin Number:**
   - **REST/JSON:** `POST /Cruise/Services/CruiseBooking.ashx`
     ```json
     {
       "room_type": "Ocean View",
       "name": "Simone Daley",
       "check_in_date": "2026-12-15",
       "check_out_date": "2026-12-22",
       "cruise_name": "Caribbean Explorer"
     }
     ```
     *(Note: `cruise_name` is optional; omitting it automatically assigns the first active ship with an available cabin of that `room_type`.)*
   - **SOAP 1.1:** `CruiseWebService.asmx` → `BookCruiseRoom(room_type, guest_name, check_in_date, check_out_date, cruise_name)`
   - **Sample `200 OK` JSON Response:**
     ```json
     {
       "success": true,
       "booking_id": "CRU-261201-8A41F2",
       "room_number": "301",
       "cruise_id": "CRU-CE-01",
       "cruise_name": "Caribbean Explorer",
       "room_type": "Ocean View",
       "guest_name": "Simone Daley",
       "check_in_date": "2026-12-15",
       "check_out_date": "2026-12-22",
       "nights": 7,
       "total_price": 1365.00,
       "currency": "USD",
       "error": null
     }
     ```
   - **Error Responses:** `400 Bad Request` (invalid/past dates or missing fields), `404 Not Found` (unknown `room_type` or `cruise_name`), `405 Method Not Allowed`, `409 Conflict` (all matching cabins booked for overlapping dates or ship inactive).

---

## Running & Testing the Project

### Option A: VS Code + MSBuild (No Visual Studio Required)

1. **Build the solution:**
   ```powershell
   & "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" JTBVacationBooking.sln /p:Configuration=Debug
   ```
2. **Start IIS Express:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\start-server.ps1 -OpenBrowser
   ```
   All three LocalDB databases (`JTBVacationBooking.mdf`, `AirlineSystem.mdf`, and `CruiseSystem.mdf`) are created, migrated, and seeded automatically on launch.
3. **Key Local URLs:**
   - **Main Vacation Site:** `http://localhost:54381/Default.aspx`
   - **Airline Admin Portal (Member 3):** `http://localhost:54381/Airline/Default.aspx`
   - **Cruise Admin Portal (Member 4):** `http://localhost:54381/Cruise/Default.aspx`
   - **Airline SOAP / WSDL:** `http://localhost:54381/Airline/Services/AirlineWebService.asmx?WSDL`
   - **Cruise SOAP / WSDL:** `http://localhost:54381/Cruise/Services/CruiseWebService.asmx?WSDL`
4. **Demo Traveler Credentials:**
   - **Email:** `demo@jtbvacation.com`
   - **Password:** `Demo@1234`
5. **Inspect LocalDB Tables & Run Automated CLI Service Tests:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\inspect-db.ps1 -Database All
   powershell -ExecutionPolicy Bypass -File .\scripts\test-airline-services.ps1 -BaseUrl "http://localhost:54381"
   powershell -ExecutionPolicy Bypass -File .\scripts\test-cruise-services.ps1 -BaseUrl "http://localhost:54381"
   ```

### Option B: Visual Studio 2022 (School Lab / SQL Express)

1. Open `JTBVacationBooking.sln` in Visual Studio and press `F5`.
2. If using `(LocalDB)\MSSQLLocalDB` (default), all three databases initialize automatically with zero manual SQL setup.
3. If using `.\SQLEXPRESS`, run `Database/CreateDatabase.sql`, `App_Data/airline-schema.sql`, and `App_Data/cruise-schema.sql` in SSMS and point `DefaultConnection`, `AirlineConnection`, and `CruiseConnection` in `JTBVacationBooking/Web.config` to `Data Source=.\SQLEXPRESS`.

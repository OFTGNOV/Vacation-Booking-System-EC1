-- ============================================================================
-- JTB AIRLINE SYSTEM DATABASE SCHEMA (3NF)
-- CIT4009 - Enterprise Computing I | Member 3: Airline System
-- Database Engine: MS SQL Server ((LocalDB)\MSSQLLocalDB / SQL Server 2012+)
-- ============================================================================

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- 1. AIRPLANES TABLE (3NF: All attributes depend solely on AirplaneId; SeatCapacity is computed)
IF OBJECT_ID(N'dbo.Airplanes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Airplanes
    (
        AirplaneId   NVARCHAR(20)  NOT NULL CONSTRAINT PK_Airplanes PRIMARY KEY,
        AirlineName  NVARCHAR(100) NOT NULL,
        Model        NVARCHAR(80)  NOT NULL,
        SeatRows     INT           NOT NULL CONSTRAINT CK_Airplanes_SeatRows CHECK (SeatRows >= 1 AND SeatRows <= 60),
        SeatsPerRow  INT           NOT NULL CONSTRAINT CK_Airplanes_SeatsPerRow CHECK (SeatsPerRow >= 1 AND SeatsPerRow <= 6),
        SeatCapacity AS (SeatRows * SeatsPerRow) PERSISTED,
        IsActive     BIT           NOT NULL CONSTRAINT DF_Airplanes_IsActive DEFAULT (1),
        CreatedAt    DATETIME      NOT NULL CONSTRAINT DF_Airplanes_CreatedAt DEFAULT (GETDATE())
    );
END;
GO

-- 2. FLIGHTS TABLE (3NF: References Airplanes by AirplaneId; route, schedule, and fare depend solely on FlightId)
IF OBJECT_ID(N'dbo.Flights', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Flights
    (
        FlightId          NVARCHAR(30)   NOT NULL CONSTRAINT PK_Flights PRIMARY KEY,
        AirplaneId        NVARCHAR(20)   NOT NULL,
        DepartureCountry  NVARCHAR(80)   NOT NULL,
        DepartureCity     NVARCHAR(80)   NOT NULL,
        ArrivalCountry    NVARCHAR(80)   NOT NULL,
        ArrivalCity       NVARCHAR(80)   NOT NULL,
        DepartureDateTime DATETIME       NOT NULL,
        Price             DECIMAL(10, 2) NOT NULL CONSTRAINT CK_Flights_Price CHECK (Price >= 0),
        Currency          NVARCHAR(10)   NOT NULL CONSTRAINT DF_Flights_Currency DEFAULT (N'USD'),
        Status            NVARCHAR(20)   NOT NULL CONSTRAINT DF_Flights_Status DEFAULT (N'Scheduled'),
        CreatedAt         DATETIME       NOT NULL CONSTRAINT DF_Flights_CreatedAt DEFAULT (GETDATE()),
        CONSTRAINT FK_Flights_Airplanes FOREIGN KEY (AirplaneId) REFERENCES dbo.Airplanes(AirplaneId),
        CONSTRAINT CK_Flights_Status CHECK (Status IN (N'Scheduled', N'Cancelled'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Flights_Search' AND object_id = OBJECT_ID(N'dbo.Flights'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Flights_Search
        ON dbo.Flights (DepartureCountry, DepartureCity, DepartureDateTime)
        INCLUDE (AirplaneId, Price, Currency, Status);
END;
GO

-- 3. FLIGHT BOOKINGS TABLE (3NF: Passenger reservation and assigned seat depend solely on BookingSeq/BookingCode)
IF OBJECT_ID(N'dbo.FlightBookings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FlightBookings
    (
        BookingSeq    INT           IDENTITY(1,1) NOT NULL CONSTRAINT PK_FlightBookings PRIMARY KEY,
        BookingCode   NVARCHAR(25)  NOT NULL CONSTRAINT UQ_FlightBookings_BookingCode UNIQUE,
        FlightId      NVARCHAR(30)  NOT NULL,
        PassengerName NVARCHAR(120) NOT NULL,
        PassengerDob  DATE          NOT NULL,
        SeatNumber    NVARCHAR(10)  NOT NULL,
        BookedAt      DATETIME      NOT NULL CONSTRAINT DF_FlightBookings_BookedAt DEFAULT (GETDATE()),
        Status        NVARCHAR(20)  NOT NULL CONSTRAINT DF_FlightBookings_Status DEFAULT (N'Confirmed'),
        CONSTRAINT FK_FlightBookings_Flights FOREIGN KEY (FlightId) REFERENCES dbo.Flights(FlightId),
        CONSTRAINT CK_FlightBookings_Status CHECK (Status IN (N'Confirmed', N'Cancelled'))
    );
END;
GO

-- Filtered unique index prevents double-booking any active seat while allowing cancelled seats to be reassigned
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_FlightBookings_ActiveSeat' AND object_id = OBJECT_ID(N'dbo.FlightBookings'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_FlightBookings_ActiveSeat
        ON dbo.FlightBookings (FlightId, SeatNumber)
        WHERE Status = N'Confirmed';
END;
GO

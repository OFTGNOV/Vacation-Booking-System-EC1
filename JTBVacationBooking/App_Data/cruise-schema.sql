-- ============================================================================
-- JTB CRUISE SYSTEM DATABASE SCHEMA (3NF)
-- CIT4009 - Enterprise Computing I | Member 4: Cruise System
-- Database Engine: MS SQL Server ((LocalDB)\MSSQLLocalDB / SQL Server 2012+)
-- ============================================================================

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- 1. CRUISES TABLE (3NF: Ship master attributes depend solely on CruiseId)
IF OBJECT_ID(N'dbo.Cruises', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cruises
    (
        CruiseId          NVARCHAR(20)  NOT NULL CONSTRAINT PK_Cruises PRIMARY KEY,
        CruiseName        NVARCHAR(100) NOT NULL CONSTRAINT UQ_Cruises_Name UNIQUE,
        CruiseLine        NVARCHAR(100) NOT NULL,
        DeparturePort     NVARCHAR(100) NOT NULL,
        DestinationRegion NVARCHAR(100) NOT NULL,
        IsActive          BIT           NOT NULL CONSTRAINT DF_Cruises_IsActive DEFAULT (1),
        CreatedAt         DATETIME      NOT NULL CONSTRAINT DF_Cruises_CreatedAt DEFAULT (GETDATE())
    );
END;
GO

-- 2. ROOM TYPES TABLE (3NF: Cabin category attributes depend solely on RoomTypeId)
IF OBJECT_ID(N'dbo.RoomTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomTypes
    (
        RoomTypeId         NVARCHAR(20)   NOT NULL CONSTRAINT PK_RoomTypes PRIMARY KEY,
        TypeName           NVARCHAR(60)   NOT NULL CONSTRAINT UQ_RoomTypes_TypeName UNIQUE,
        Description        NVARCHAR(240)  NOT NULL,
        MaxOccupancy       INT            NOT NULL CONSTRAINT CK_RoomTypes_MaxOccupancy CHECK (MaxOccupancy >= 1 AND MaxOccupancy <= 10),
        DefaultNightlyRate DECIMAL(10, 2) NOT NULL CONSTRAINT CK_RoomTypes_Rate CHECK (DefaultNightlyRate >= 0),
        Currency           NVARCHAR(10)   NOT NULL CONSTRAINT DF_RoomTypes_Currency DEFAULT (N'USD')
    );
END;
GO

-- 3. CRUISE ROOMS TABLE (3NF: Numbered cabins per ship referencing Cruises and RoomTypes)
IF OBJECT_ID(N'dbo.CruiseRooms', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CruiseRooms
    (
        RoomId       INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_CruiseRooms PRIMARY KEY,
        CruiseId     NVARCHAR(20)   NOT NULL,
        RoomTypeId   NVARCHAR(20)   NOT NULL,
        RoomNumber   NVARCHAR(15)   NOT NULL,
        DeckNumber   INT            NOT NULL CONSTRAINT CK_CruiseRooms_Deck CHECK (DeckNumber >= 1 AND DeckNumber <= 20),
        NightlyRate  DECIMAL(10, 2) NOT NULL CONSTRAINT CK_CruiseRooms_Rate CHECK (NightlyRate >= 0),
        IsAvailable  BIT            NOT NULL CONSTRAINT DF_CruiseRooms_IsAvailable DEFAULT (1),
        CreatedAt    DATETIME       NOT NULL CONSTRAINT DF_CruiseRooms_CreatedAt DEFAULT (GETDATE()),
        CONSTRAINT FK_CruiseRooms_Cruises   FOREIGN KEY (CruiseId)   REFERENCES dbo.Cruises(CruiseId),
        CONSTRAINT FK_CruiseRooms_RoomTypes FOREIGN KEY (RoomTypeId) REFERENCES dbo.RoomTypes(RoomTypeId),
        CONSTRAINT UQ_CruiseRooms_ShipRoom  UNIQUE (CruiseId, RoomNumber)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CruiseRooms_Lookup' AND object_id = OBJECT_ID(N'dbo.CruiseRooms'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_CruiseRooms_Lookup
        ON dbo.CruiseRooms (CruiseId, RoomTypeId, IsAvailable)
        INCLUDE (RoomNumber, DeckNumber, NightlyRate);
END;
GO

-- 4. CRUISE BOOKINGS TABLE (3NF: Guest reservations with half-open stay window [CheckInDate, CheckOutDate))
IF OBJECT_ID(N'dbo.CruiseBookings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CruiseBookings
    (
        BookingSeq   INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_CruiseBookings PRIMARY KEY,
        BookingCode  NVARCHAR(25)   NOT NULL CONSTRAINT UQ_CruiseBookings_BookingCode UNIQUE,
        RoomId       INT            NOT NULL,
        GuestName    NVARCHAR(120)  NOT NULL,
        CheckInDate  DATE           NOT NULL,
        CheckOutDate DATE           NOT NULL,
        TotalPrice   DECIMAL(10, 2) NOT NULL CONSTRAINT CK_CruiseBookings_Total CHECK (TotalPrice >= 0),
        BookedAt     DATETIME       NOT NULL CONSTRAINT DF_CruiseBookings_BookedAt DEFAULT (GETDATE()),
        Status       NVARCHAR(20)   NOT NULL CONSTRAINT DF_CruiseBookings_Status DEFAULT (N'Confirmed'),
        CONSTRAINT FK_CruiseBookings_Rooms  FOREIGN KEY (RoomId) REFERENCES dbo.CruiseRooms(RoomId),
        CONSTRAINT CK_CruiseBookings_Dates  CHECK (CheckOutDate > CheckInDate),
        CONSTRAINT CK_CruiseBookings_Status CHECK (Status IN (N'Confirmed', N'Cancelled'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CruiseBookings_DateWindow' AND object_id = OBJECT_ID(N'dbo.CruiseBookings'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_CruiseBookings_DateWindow
        ON dbo.CruiseBookings (RoomId, Status, CheckInDate, CheckOutDate);
END;
GO

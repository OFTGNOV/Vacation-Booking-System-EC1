param(
    [ValidateSet("All", "Airline", "Cruise", "Vacation")]
    [string]$Database = "All",
    [string]$Query = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$appDataDir = Join-Path $repoRoot "JTBVacationBooking\App_Data"
$airlineMdf = Join-Path $appDataDir "AirlineSystem.mdf"
$cruiseMdf = Join-Path $appDataDir "CruiseSystem.mdf"
$vacationMdf = Join-Path $appDataDir "JTBVacationBooking.mdf"

function Invoke-SqlTable([string]$MdfPath, [string]$CatalogName, [string]$Title, [string]$Sql) {
    Write-Host "`n======================================================================" -ForegroundColor Cyan
    Write-Host " $Title" -ForegroundColor White
    Write-Host "======================================================================" -ForegroundColor Cyan

    if (-not (Test-Path $MdfPath)) {
        Write-Host " (Database file not initialized yet: $MdfPath — launch the web app once first)" -ForegroundColor Yellow
        return
    }

    $connStr = "Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=$CatalogName;Integrated Security=True;Connect Timeout=10"
    $conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
    try {
        $conn.Open()
        $adapter = New-Object System.Data.SqlClient.SqlDataAdapter($Sql, $conn)
        $table = New-Object System.Data.DataTable
        [void]$adapter.Fill($table)

        if ($table.Rows.Count -eq 0) {
            Write-Host " (0 rows)" -ForegroundColor DarkGray
        } else {
            $table | Format-Table -AutoSize | Out-String -Width 180 | Write-Host
        }
    } finally {
        $conn.Close()
    }
}

if (-not [string]::IsNullOrWhiteSpace($Query)) {
    switch ($Database) {
        "Vacation" { Invoke-SqlTable $vacationMdf "JTBVacationBooking_Local" "CUSTOM QUERY (Vacation)" $Query }
        "Cruise"   { Invoke-SqlTable $cruiseMdf "CruiseSystem_Local" "CUSTOM QUERY (Cruise)" $Query }
        default    { Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "CUSTOM QUERY (Airline)" $Query }
    }
    exit 0
}

if ($Database -in @("All", "Airline")) {
    Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "AIRLINE DB — 1. dbo.Airplanes" "SELECT AirplaneId, AirlineName, Model, SeatRows, SeatsPerRow, SeatCapacity, IsActive FROM dbo.Airplanes ORDER BY AirplaneId"
    Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "AIRLINE DB — 2. dbo.Flights (Route Summary)" "SELECT DepartureCountry, DepartureCity, ArrivalCountry, ArrivalCity, COUNT(*) AS TotalFlights, MIN(Price) AS MinFareUSD, MAX(Price) AS MaxFareUSD FROM dbo.Flights GROUP BY DepartureCountry, DepartureCity, ArrivalCountry, ArrivalCity ORDER BY DepartureCountry, DepartureCity"
    Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "AIRLINE DB — 3. dbo.Flights (Next 14 Departures)" "SELECT TOP 14 FlightId, AirplaneId, DepartureCity, ArrivalCity, CONVERT(VARCHAR(16), DepartureDateTime, 120) AS Departure, Price, Currency, Status FROM dbo.Flights WHERE DepartureDateTime >= CAST(GETDATE() AS DATE) ORDER BY DepartureDateTime ASC, FlightId ASC"
    Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "AIRLINE DB — 4. dbo.FlightBookings (Passenger Manifest)" "SELECT BookingSeq, BookingCode, FlightId, PassengerName, CONVERT(VARCHAR(10), PassengerDob, 120) AS DOB, SeatNumber, Status, CONVERT(VARCHAR(19), BookedAt, 120) AS BookedAt FROM dbo.FlightBookings ORDER BY BookingSeq DESC"
}

if ($Database -in @("All", "Cruise")) {
    Invoke-SqlTable $cruiseMdf "CruiseSystem_Local" "CRUISE DB — 1. dbo.Cruises" `
        "SELECT CruiseId, CruiseName, CruiseLine, DeparturePort, DestinationRegion, IsActive, CONVERT(VARCHAR(19), CreatedAt, 120) AS CreatedAt FROM dbo.Cruises ORDER BY CruiseId ASC"

    Invoke-SqlTable $cruiseMdf "CruiseSystem_Local" "CRUISE DB — 2. dbo.RoomTypes" `
        "SELECT RoomTypeId, TypeName, Description, MaxOccupancy, DefaultNightlyRate, Currency FROM dbo.RoomTypes ORDER BY DefaultNightlyRate ASC, RoomTypeId ASC"

    Invoke-SqlTable $cruiseMdf "CruiseSystem_Local" "CRUISE DB — 3. dbo.CruiseRooms (Summary by Ship & Room Type)" `
        "SELECT c.CruiseId, c.CruiseName, rt.TypeName AS RoomType, COUNT(*) AS TotalCabins, SUM(CASE WHEN r.IsAvailable = 1 THEN 1 ELSE 0 END) AS ActiveCabins, MIN(r.DeckNumber) AS Deck, MIN(r.RoomNumber) AS FirstRoom, MAX(r.RoomNumber) AS LastRoom, MIN(r.NightlyRate) AS NightlyRateUSD FROM dbo.CruiseRooms r INNER JOIN dbo.Cruises c ON c.CruiseId = r.CruiseId INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId GROUP BY c.CruiseId, c.CruiseName, rt.RoomTypeId, rt.TypeName, rt.DefaultNightlyRate ORDER BY c.CruiseId ASC, rt.DefaultNightlyRate ASC"

    Invoke-SqlTable $cruiseMdf "CruiseSystem_Local" "CRUISE DB — 3b. Inventory Totals (Expected: 3 Ships, 4 Room Types, 28 Cabins)" `
        "SELECT (SELECT COUNT(*) FROM dbo.Cruises) AS Ships, (SELECT COUNT(*) FROM dbo.RoomTypes) AS RoomTypes, (SELECT COUNT(*) FROM dbo.CruiseRooms) AS TotalCabins, (SELECT COUNT(*) FROM dbo.CruiseRooms WHERE IsAvailable = 1) AS ActiveCabins, (SELECT COUNT(*) FROM dbo.CruiseBookings WHERE Status = N'Confirmed') AS ConfirmedBookings"

    Invoke-SqlTable $cruiseMdf "CruiseSystem_Local" "CRUISE DB — 4. dbo.CruiseBookings (Guest Cabin Manifest)" `
        "SELECT b.BookingSeq, b.BookingCode, c.CruiseName, rt.TypeName AS RoomType, r.RoomNumber, b.GuestName, CONVERT(VARCHAR(10), b.CheckInDate, 120) AS CheckIn, CONVERT(VARCHAR(10), b.CheckOutDate, 120) AS CheckOut, b.TotalPrice, b.Status, CONVERT(VARCHAR(19), b.BookedAt, 120) AS BookedAt FROM dbo.CruiseBookings b INNER JOIN dbo.CruiseRooms r ON r.RoomId = b.RoomId INNER JOIN dbo.Cruises c ON c.CruiseId = r.CruiseId INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId ORDER BY b.BookingSeq DESC"
}

if ($Database -in @("All", "Vacation")) {
    Invoke-SqlTable $vacationMdf "JTBVacationBooking_Local" "VACATION DB — 1. dbo.Users" "SELECT UserId, FullName, Email, IsActive, CONVERT(VARCHAR(19), CreatedAt, 120) AS CreatedAt FROM dbo.Users ORDER BY UserId ASC"
}

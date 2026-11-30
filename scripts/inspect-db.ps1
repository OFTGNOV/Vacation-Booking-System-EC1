param(
    [ValidateSet("All", "Airline", "Vacation")]
    [string]$Database = "All",
    [string]$Query = ""
)

$repoRoot = Split-Path -Parent $PSScriptRoot
$appDataDir = Join-Path $repoRoot "JTBVacationBooking\App_Data"
$airlineMdf = Join-Path $appDataDir "AirlineSystem.mdf"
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
    if ($Database -eq "Vacation") {
        Invoke-SqlTable $vacationMdf "JTBVacationBooking_Local" "CUSTOM QUERY (Vacation)" $Query
    } else {
        Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "CUSTOM QUERY (Airline)" $Query
    }
    exit 0
}

if ($Database -in @("All", "Airline")) {
    Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "AIRLINE DB — 1. dbo.Airplanes" "SELECT AirplaneId, AirlineName, Model, SeatRows, SeatsPerRow, SeatCapacity, IsActive FROM dbo.Airplanes ORDER BY AirplaneId"
    Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "AIRLINE DB — 2. dbo.Flights (Route Summary)" "SELECT DepartureCountry, DepartureCity, ArrivalCountry, ArrivalCity, COUNT(*) AS TotalFlights, MIN(Price) AS MinFareUSD, MAX(Price) AS MaxFareUSD FROM dbo.Flights GROUP BY DepartureCountry, DepartureCity, ArrivalCountry, ArrivalCity ORDER BY DepartureCountry, DepartureCity"
    Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "AIRLINE DB — 3. dbo.Flights (Next 14 Departures)" "SELECT TOP 14 FlightId, AirplaneId, DepartureCity, ArrivalCity, CONVERT(VARCHAR(16), DepartureDateTime, 120) AS Departure, Price, Currency, Status FROM dbo.Flights WHERE DepartureDateTime >= CAST(GETDATE() AS DATE) ORDER BY DepartureDateTime ASC, FlightId ASC"
    Invoke-SqlTable $airlineMdf "AirlineSystem_Local" "AIRLINE DB — 4. dbo.FlightBookings (Passenger Manifest)" "SELECT BookingSeq, BookingCode, FlightId, PassengerName, CONVERT(VARCHAR(10), PassengerDob, 120) AS DOB, SeatNumber, Status, CONVERT(VARCHAR(19), BookedAt, 120) AS BookedAt FROM dbo.FlightBookings ORDER BY BookingSeq DESC"
}

if ($Database -in @("All", "Vacation")) {
    Invoke-SqlTable $vacationMdf "JTBVacationBooking_Local" "VACATION DB — 1. dbo.Users" "SELECT UserId, FullName, Email, IsActive, CONVERT(VARCHAR(19), CreatedAt, 120) AS CreatedAt FROM dbo.Users ORDER BY UserId ASC"
}

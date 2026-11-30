param(
    [string]$BaseUrl = "http://localhost:54381"
)

$ErrorActionPreference = "Stop"
$tomorrow = (Get-Date).Date.AddDays(1).ToString("yyyy-MM-dd")

Write-Host "Running Member 3 Airline Web Service Verification against $BaseUrl ..." -ForegroundColor Cyan

# 1. REST/JSON Availability
$availUrl = "$BaseUrl/Airline/Services/AirlineAvailability.ashx?country=Jamaica&city=Kingston&date=$tomorrow"
$flights = Invoke-RestMethod -Uri $availUrl -Method Get
if ($null -eq $flights -or $flights.Count -eq 0) {
    throw "Expected available flights for Jamaica / Kingston on $tomorrow."
}
$targetFlight = $flights[0].flight_id
Write-Host "[PASS] REST Availability returned $($flights.Count) flight(s). Sample: $targetFlight ($($flights[0].airplane_id), USD $($flights[0].price))" -ForegroundColor Green

# 2. REST/JSON Booking x2 (Sequential Seat Assignment)
$bookUrl = "$BaseUrl/Airline/Services/AirlineBooking.ashx"
$b1 = Invoke-RestMethod -Uri $bookUrl -Method Post -ContentType "application/json" -Body (@{ flight_id = $targetFlight; name = "Andre Campbell"; dob = "1995-03-14" } | ConvertTo-Json)
$b2 = Invoke-RestMethod -Uri $bookUrl -Method Post -ContentType "application/json" -Body (@{ flight_id = $targetFlight; name = "Keisha Williams"; dob = "1996-11-02" } | ConvertTo-Json)

if (-not $b1.success -or -not $b2.success -or $b1.seat_number -eq $b2.seat_number) {
    throw "Expected two distinct confirmed seats; got $($b1.seat_number) and $($b2.seat_number)."
}
Write-Host "[PASS] REST Booking assigned distinct seats: $($b1.seat_number) ($($b1.booking_id)) and $($b2.seat_number) ($($b2.booking_id))" -ForegroundColor Green

# 3. SOAP WSDL + SOAP BookFlight
$wsdlResp = Invoke-WebRequest -Uri "$BaseUrl/Airline/Services/AirlineWebService.asmx?WSDL" -UseBasicParsing
if ($wsdlResp.Content -notmatch "GetAvailableFlights" -or $wsdlResp.Content -notmatch "BookFlight") {
    throw "WSDL missing expected WebMethods."
}
Write-Host "[PASS] SOAP WSDL verified at /Airline/Services/AirlineWebService.asmx?WSDL" -ForegroundColor Green

$soapEnvelope = @"
<?xml version="1.0" encoding="utf-8"?>
<soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
               xmlns:xsd="http://www.w3.org/2001/XMLSchema"
               xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
  <soap:Body>
    <BookFlight xmlns="http://jtbvacationbooking.local/airline">
      <flight_id>$targetFlight</flight_id>
      <passenger_name>Devon Clarke</passenger_name>
      <dob>1992-07-21</dob>
    </BookFlight>
  </soap:Body>
</soap:Envelope>
"@

$soapResp = Invoke-WebRequest -Uri "$BaseUrl/Airline/Services/AirlineWebService.asmx" -Method Post `
    -ContentType "text/xml; charset=utf-8" `
    -Headers @{ SOAPAction = '"http://jtbvacationbooking.local/airline/BookFlight"' } `
    -Body $soapEnvelope -UseBasicParsing

if ($soapResp.Content -notmatch "<success>true</success>") {
    throw "SOAP BookFlight did not return success=true."
}
Write-Host "[PASS] SOAP 1.1 BookFlight succeeded." -ForegroundColor Green
Write-Host "All Airline Web Service checks passed!" -ForegroundColor Cyan

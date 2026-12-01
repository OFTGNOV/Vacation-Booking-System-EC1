param(
    [string]$BaseUrl = "http://localhost:54381"
)

$ErrorActionPreference = "Stop"
$BaseUrl = $BaseUrl.TrimEnd("/")

$script:PassedAssertions = 0
$script:CreatedBookingCodes = New-Object System.Collections.Generic.List[string]

function Assert-Condition {
    param(
        [bool]$Condition,
        [string]$Message
    )

    if (-not $Condition) {
        throw "[FAIL] $Message"
    }

    $script:PassedAssertions++
    Write-Host "[PASS] $Message" -ForegroundColor Green
}

function Invoke-HttpRequest {
    param(
        [Parameter(Mandatory = $true)][string]$Uri,
        [string]$Method = "GET",
        [string]$ContentType = "",
        [hashtable]$Headers = @{},
        [string]$Body = $null
    )

    $params = @{
        Uri             = $Uri
        Method          = $Method
        UseBasicParsing = $true
    }
    if (-not [string]::IsNullOrWhiteSpace($ContentType)) {
        $params["ContentType"] = $ContentType
    }
    if ($null -ne $Headers -and $Headers.Count -gt 0) {
        $params["Headers"] = $Headers
    }
    if (-not [string]::IsNullOrEmpty($Body) -and $Method.ToUpperInvariant() -notin @("GET", "HEAD")) {
        $params["Body"] = $Body
    }

    try {
        $resp = Invoke-WebRequest @params
        $rawContent = ""
        if ($null -ne $resp.Content) {
            if ($resp.Content -is [byte[]]) {
                $rawContent = [System.Text.Encoding]::UTF8.GetString($resp.Content)
            } else {
                $rawContent = [string]$resp.Content
            }
        }
        return [pscustomobject]@{
            StatusCode = [int]$resp.StatusCode
            Content    = $rawContent
        }
    } catch {
        $webResp = $_.Exception.Response
        if ($null -eq $webResp) {
            throw
        }

        $statusCode = [int]$webResp.StatusCode
        $rawContent = ""

        if ($null -ne $_.ErrorDetails -and -not [string]::IsNullOrEmpty($_.ErrorDetails.Message)) {
            $rawContent = [string]$_.ErrorDetails.Message
        } elseif ($webResp -is [System.Net.HttpWebResponse]) {
            $stream = $webResp.GetResponseStream()
            if ($null -ne $stream) {
                if ($stream.CanSeek) {
                    $stream.Position = 0
                }
                $reader = New-Object System.IO.StreamReader($stream, [System.Text.Encoding]::UTF8)
                try {
                    $rawContent = $reader.ReadToEnd()
                } finally {
                    $reader.Dispose()
                }
            }
        } elseif ($null -ne $webResp.Content) {
            $rawContent = $webResp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        }

        return [pscustomobject]@{
            StatusCode = $statusCode
            Content    = $rawContent
        }
    }
}

function ConvertFrom-JsonObject {
    param([string]$RawJson)
    if ([string]::IsNullOrWhiteSpace($RawJson)) {
        return $null
    }
    return ($RawJson | ConvertFrom-Json)
}

function ConvertFrom-JsonArray {
    param([string]$RawJson)
    if ([string]::IsNullOrWhiteSpace($RawJson)) {
        return ,([object[]]@())
    }
    $parsed = $RawJson | ConvertFrom-Json
    if ($null -eq $parsed) {
        return ,([object[]]@())
    }
    return ,([object[]]@($parsed))
}

function Register-BookingCodeForCleanup {
    param([string]$BookingCode)
    if (-not [string]::IsNullOrWhiteSpace($BookingCode) -and -not $script:CreatedBookingCodes.Contains($BookingCode)) {
        $script:CreatedBookingCodes.Add($BookingCode)
    }
}

$today = (Get-Date).Date
$checkInA = $today.AddDays(60).ToString("yyyy-MM-dd")
$checkOutA = $today.AddDays(63).ToString("yyyy-MM-dd")
$checkInB = $checkOutA
$checkOutB = $today.AddDays(66).ToString("yyyy-MM-dd")

Write-Host "Running Member 4 Cruise Web Service Verification against $BaseUrl ..." -ForegroundColor Cyan
Write-Host "Test Windows: Window A = $checkInA -> $checkOutA | Window B = $checkInB -> $checkOutB" -ForegroundColor DarkCyan

$testBodySucceeded = $false

try {
    # =========================================================================
    # 1. REST GET /Cruise/Services/CruiseAvailability.ashx
    # =========================================================================
    $availBaseUrl = "$BaseUrl/Cruise/Services/CruiseAvailability.ashx"
    $availResp = Invoke-HttpRequest -Uri "${availBaseUrl}?check_in_date=${checkInA}&check_out_date=${checkOutA}" -Method "GET"
    Assert-Condition ($availResp.StatusCode -eq 200) "REST GET CruiseAvailability returned HTTP 200"

    $availRows = ConvertFrom-JsonArray $availResp.Content
    Assert-Condition ($availRows.Count -ge 12) "REST GET CruiseAvailability returned $($availRows.Count) ship/room-type rows (>= 12 expected)"

    $ships = @($availRows | ForEach-Object { $_.cruise_name } | Select-Object -Unique)
    $types = @($availRows | ForEach-Object { $_.room_type } | Select-Object -Unique)
    foreach ($expectedShip in @("Caribbean Explorer", "Island Voyager", "Jamaica Horizon")) {
        Assert-Condition ($ships -contains $expectedShip) "REST Availability includes seeded ship '$expectedShip'"
    }
    foreach ($expectedType in @("Interior", "Ocean View", "Balcony", "Suite")) {
        Assert-Condition ($types -contains $expectedType) "REST Availability includes seeded room type '$expectedType'"
    }

    $ceSuite = $availRows | Where-Object { $_.cruise_name -eq "Caribbean Explorer" -and $_.room_type -eq "Suite" } | Select-Object -First 1
    Assert-Condition ($null -ne $ceSuite) "REST Availability includes Caribbean Explorer Suite row"
    Assert-Condition ([int]$ceSuite.nights -eq 3) "REST Availability reports nights = 3 (got $($ceSuite.nights))"
    Assert-Condition ([int]$ceSuite.available_rooms -eq 2) "REST Availability reports Caribbean Explorer Suite available_rooms = 2 (got $($ceSuite.available_rooms))"

    # Negative Availability checks
    $availBadRange = Invoke-HttpRequest -Uri "${availBaseUrl}?check_in_date=${checkOutA}&check_out_date=${checkInA}" -Method "GET"
    $availBadRangeJson = ConvertFrom-JsonObject $availBadRange.Content
    Assert-Condition ($availBadRange.StatusCode -eq 400 -and $null -ne $availBadRangeJson -and -not [string]::IsNullOrWhiteSpace($availBadRangeJson.error)) `
        "REST GET CruiseAvailability rejects inverted dates with HTTP 400 and error message"

    $availBadFormat = Invoke-HttpRequest -Uri "${availBaseUrl}?check_in_date=not-a-date&check_out_date=${checkOutA}" -Method "GET"
    $availBadFormatJson = ConvertFrom-JsonObject $availBadFormat.Content
    Assert-Condition ($availBadFormat.StatusCode -eq 400 -and $null -ne $availBadFormatJson -and -not [string]::IsNullOrWhiteSpace($availBadFormatJson.error)) `
        "REST GET CruiseAvailability rejects malformed date with HTTP 400 and error message"

    $availWrongMethod = Invoke-HttpRequest -Uri "${availBaseUrl}?check_in_date=${checkInA}&check_out_date=${checkOutA}" -Method "POST" -ContentType "application/json" -Body "{}"
    $availWrongMethodJson = ConvertFrom-JsonObject $availWrongMethod.Content
    Assert-Condition ($availWrongMethod.StatusCode -eq 405 -and $null -ne $availWrongMethodJson -and -not [string]::IsNullOrWhiteSpace($availWrongMethodJson.error)) `
        "REST POST to CruiseAvailability rejects disallowed method with HTTP 405 and error message"

    # =========================================================================
    # 2. REST POST /Cruise/Services/CruiseBooking.ashx
    # =========================================================================
    $bookUrl = "$BaseUrl/Cruise/Services/CruiseBooking.ashx"

    # 2a. Book Suite #1 on Caribbean Explorer (using 'name' field) -> expects cabin 501
    $book1Body = @{
        cruise_name   = "Caribbean Explorer"
        room_type     = "Suite"
        name          = "CLI E2E Suite Guest 1"
        check_in_date = $checkInA
        check_out_date = $checkOutA
    } | ConvertTo-Json
    $book1Resp = Invoke-HttpRequest -Uri $bookUrl -Method "POST" -ContentType "application/json" -Body $book1Body
    $book1Json = ConvertFrom-JsonObject $book1Resp.Content
    if ($null -ne $book1Json -and -not [string]::IsNullOrWhiteSpace($book1Json.booking_id)) {
        Register-BookingCodeForCleanup $book1Json.booking_id
    }
    Assert-Condition ($book1Resp.StatusCode -eq 200 -and $null -ne $book1Json -and $book1Json.success -eq $true) `
        "REST POST CruiseBooking #1 (Suite on Caribbean Explorer, 'name') returned HTTP 200 and success=true"
    Assert-Condition ($book1Json.booking_id -match "^CRU-\d{6}-[A-Z0-9]{6}$") `
        "REST Booking #1 booking_id matches CRU-yyMMdd-XXXXXX (got $($book1Json.booking_id))"
    Assert-Condition ($book1Json.room_number -eq "501") `
        "REST Booking #1 assigned lowest Suite cabin 501 (got $($book1Json.room_number))"

    # 2b. Book Suite #2 on Caribbean Explorer (using 'guest_name' alias) -> expects cabin 502
    $book2Body = @{
        cruise_name   = "Caribbean Explorer"
        room_type     = "Suite"
        guest_name    = "CLI E2E Suite Guest 2"
        check_in_date = $checkInA
        check_out_date = $checkOutA
    } | ConvertTo-Json
    $book2Resp = Invoke-HttpRequest -Uri $bookUrl -Method "POST" -ContentType "application/json" -Body $book2Body
    $book2Json = ConvertFrom-JsonObject $book2Resp.Content
    if ($null -ne $book2Json -and -not [string]::IsNullOrWhiteSpace($book2Json.booking_id)) {
        Register-BookingCodeForCleanup $book2Json.booking_id
    }
    Assert-Condition ($book2Resp.StatusCode -eq 200 -and $null -ne $book2Json -and $book2Json.success -eq $true) `
        "REST POST CruiseBooking #2 (Suite on Caribbean Explorer, 'guest_name') returned HTTP 200 and success=true"
    Assert-Condition ($book2Json.booking_id -match "^CRU-\d{6}-[A-Z0-9]{6}$" -and $book2Json.booking_id -ne $book1Json.booking_id) `
        "REST Booking #2 generated unique booking_id $($book2Json.booking_id)"
    Assert-Condition ($book2Json.room_number -eq "502" -and $book2Json.room_number -ne $book1Json.room_number) `
        "REST Booking #2 assigned distinct next Suite cabin 502 (got $($book2Json.room_number))"

    # 2c. Attempt 3rd overlapping Suite booking on Caribbean Explorer -> expects 409 Conflict
    $book3Body = @{
        cruise_name   = "Caribbean Explorer"
        room_type     = "Suite"
        name          = "CLI E2E Overlap Guest"
        check_in_date = $checkInA
        check_out_date = $checkOutA
    } | ConvertTo-Json
    $book3Resp = Invoke-HttpRequest -Uri $bookUrl -Method "POST" -ContentType "application/json" -Body $book3Body
    $book3Json = ConvertFrom-JsonObject $book3Resp.Content
    if ($null -ne $book3Json -and -not [string]::IsNullOrWhiteSpace($book3Json.booking_id)) {
        Register-BookingCodeForCleanup $book3Json.booking_id
    }
    Assert-Condition ($book3Resp.StatusCode -eq 409 -and $null -ne $book3Json -and $book3Json.success -eq $false -and -not [string]::IsNullOrWhiteSpace($book3Json.error)) `
        "REST POST 3rd overlapping Suite on Caribbean Explorer returned HTTP 409 Conflict with success=false"

    # 2d. Adjacent non-overlapping boundary (check_in_date == previous check_out_date) -> expects 200 OK + cabin 501
    $bookAdjBody = @{
        cruise_name   = "Caribbean Explorer"
        room_type     = "Suite"
        name          = "CLI E2E Adjacent Guest"
        check_in_date = $checkInB
        check_out_date = $checkOutB
    } | ConvertTo-Json
    $bookAdjResp = Invoke-HttpRequest -Uri $bookUrl -Method "POST" -ContentType "application/json" -Body $bookAdjBody
    $bookAdjJson = ConvertFrom-JsonObject $bookAdjResp.Content
    if ($null -ne $bookAdjJson -and -not [string]::IsNullOrWhiteSpace($bookAdjJson.booking_id)) {
        Register-BookingCodeForCleanup $bookAdjJson.booking_id
    }
    Assert-Condition ($bookAdjResp.StatusCode -eq 200 -and $null -ne $bookAdjJson -and $bookAdjJson.success -eq $true) `
        "REST POST adjacent boundary (check_in == previous check_out) returned HTTP 200 and success=true"
    Assert-Condition ($bookAdjJson.room_number -eq "501") `
        "REST POST adjacent boundary reused lowest cabin 501 (got $($bookAdjJson.room_number))"

    # 2e. Strict 4-field omitted cruise_name on Window A (Suite) -> auto-assigns ship != Caribbean Explorer
    $bookAutoBody = @{
        room_type     = "Suite"
        name          = "CLI E2E Auto Ship Guest"
        check_in_date = $checkInA
        check_out_date = $checkOutA
    } | ConvertTo-Json
    $bookAutoResp = Invoke-HttpRequest -Uri $bookUrl -Method "POST" -ContentType "application/json" -Body $bookAutoBody
    $bookAutoJson = ConvertFrom-JsonObject $bookAutoResp.Content
    if ($null -ne $bookAutoJson -and -not [string]::IsNullOrWhiteSpace($bookAutoJson.booking_id)) {
        Register-BookingCodeForCleanup $bookAutoJson.booking_id
    }
    Assert-Condition ($bookAutoResp.StatusCode -eq 200 -and $null -ne $bookAutoJson -and $bookAutoJson.success -eq $true) `
        "REST POST strict 4-field omitted cruise_name returned HTTP 200 and success=true"
    Assert-Condition (-not [string]::IsNullOrWhiteSpace($bookAutoJson.cruise_name) -and $bookAutoJson.cruise_name -ne "Caribbean Explorer" -and -not [string]::IsNullOrWhiteSpace($bookAutoJson.room_number)) `
        "REST POST omitted cruise_name auto-assigned ship '$($bookAutoJson.cruise_name)' cabin '$($bookAutoJson.room_number)'"

    # 2f. Negative REST Booking validation
    $negUnknownRoom = Invoke-HttpRequest -Uri $bookUrl -Method "POST" -ContentType "application/json" -Body (@{
        cruise_name    = "Caribbean Explorer"
        room_type      = "Penthouse"
        name           = "CLI E2E Bad Room"
        check_in_date  = $checkInA
        check_out_date = $checkOutA
    } | ConvertTo-Json)
    $negUnknownRoomJson = ConvertFrom-JsonObject $negUnknownRoom.Content
    Assert-Condition ($negUnknownRoom.StatusCode -eq 404 -and $null -ne $negUnknownRoomJson -and $negUnknownRoomJson.success -eq $false) `
        "REST POST unknown room_type returned HTTP 404"

    $negUnknownShip = Invoke-HttpRequest -Uri $bookUrl -Method "POST" -ContentType "application/json" -Body (@{
        cruise_name    = "SS Nonexistent"
        room_type      = "Suite"
        name           = "CLI E2E Bad Ship"
        check_in_date  = $checkInA
        check_out_date = $checkOutA
    } | ConvertTo-Json)
    $negUnknownShipJson = ConvertFrom-JsonObject $negUnknownShip.Content
    Assert-Condition ($negUnknownShip.StatusCode -eq 404 -and $null -ne $negUnknownShipJson -and $negUnknownShipJson.success -eq $false) `
        "REST POST unknown cruise_name returned HTTP 404"

    $negBadDates = Invoke-HttpRequest -Uri $bookUrl -Method "POST" -ContentType "application/json" -Body (@{
        cruise_name    = "Caribbean Explorer"
        room_type      = "Interior"
        name           = "CLI E2E Bad Dates"
        check_in_date  = $checkOutA
        check_out_date = $checkInA
    } | ConvertTo-Json)
    $negBadDatesJson = ConvertFrom-JsonObject $negBadDates.Content
    Assert-Condition ($negBadDates.StatusCode -eq 400 -and $null -ne $negBadDatesJson -and $negBadDatesJson.success -eq $false) `
        "REST POST invalid dates (check_out <= check_in) returned HTTP 400"

    $negWrongMethod = Invoke-HttpRequest -Uri $bookUrl -Method "GET"
    $negWrongMethodJson = ConvertFrom-JsonObject $negWrongMethod.Content
    Assert-Condition ($negWrongMethod.StatusCode -eq 405 -and $null -ne $negWrongMethodJson -and $negWrongMethodJson.success -eq $false) `
        "REST GET to CruiseBooking.ashx returned HTTP 405"

    # =========================================================================
    # 3. SOAP 1.1 /Cruise/Services/CruiseWebService.asmx
    # =========================================================================
    $asmxUrl = "$BaseUrl/Cruise/Services/CruiseWebService.asmx"
    $wsdlResp = Invoke-HttpRequest -Uri "${asmxUrl}?WSDL" -Method "GET"
    Assert-Condition ($wsdlResp.StatusCode -eq 200) "SOAP GET ?WSDL returned HTTP 200"
    Assert-Condition ($wsdlResp.Content -match "GetAvailableCruiseRooms" -and $wsdlResp.Content -match "BookCruiseRoom" -and $wsdlResp.Content -match "http://jtbvacationbooking\.local/cruise") `
        "SOAP WSDL exposes GetAvailableCruiseRooms, BookCruiseRoom, and http://jtbvacationbooking.local/cruise"

    $soapAvailEnvelope = @"
<?xml version="1.0" encoding="utf-8"?>
<soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
               xmlns:xsd="http://www.w3.org/2001/XMLSchema"
               xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
  <soap:Body>
    <GetAvailableCruiseRooms xmlns="http://jtbvacationbooking.local/cruise">
      <check_in_date>$checkInA</check_in_date>
      <check_out_date>$checkOutA</check_out_date>
    </GetAvailableCruiseRooms>
  </soap:Body>
</soap:Envelope>
"@
    $soapAvailResp = Invoke-HttpRequest -Uri $asmxUrl -Method "POST" `
        -ContentType "text/xml; charset=utf-8" `
        -Headers @{ SOAPAction = '"http://jtbvacationbooking.local/cruise/GetAvailableCruiseRooms"' } `
        -Body $soapAvailEnvelope
    Assert-Condition ($soapAvailResp.StatusCode -eq 200) "SOAP GetAvailableCruiseRooms returned HTTP 200"

    [xml]$soapAvailXml = ([string]$soapAvailResp.Content).TrimStart([char]0xFEFF)
    $availNodes = $soapAvailXml.SelectNodes("//*[local-name()='CruiseAvailabilityDto']")
    Assert-Condition ($null -ne $availNodes -and $availNodes.Count -gt 0) `
        "SOAP GetAvailableCruiseRooms returned $($availNodes.Count) <CruiseAvailabilityDto> result(s)"

    $soapBookEnvelope = @"
<?xml version="1.0" encoding="utf-8"?>
<soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
               xmlns:xsd="http://www.w3.org/2001/XMLSchema"
               xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
  <soap:Body>
    <BookCruiseRoom xmlns="http://jtbvacationbooking.local/cruise">
      <room_type>Interior</room_type>
      <guest_name>CLI E2E SOAP Guest</guest_name>
      <check_in_date>$checkInA</check_in_date>
      <check_out_date>$checkOutA</check_out_date>
      <cruise_name>Caribbean Explorer</cruise_name>
    </BookCruiseRoom>
  </soap:Body>
</soap:Envelope>
"@
    $soapBookResp = Invoke-HttpRequest -Uri $asmxUrl -Method "POST" `
        -ContentType "text/xml; charset=utf-8" `
        -Headers @{ SOAPAction = '"http://jtbvacationbooking.local/cruise/BookCruiseRoom"' } `
        -Body $soapBookEnvelope
    Assert-Condition ($soapBookResp.StatusCode -eq 200) "SOAP BookCruiseRoom returned HTTP 200"

    [xml]$soapBookXml = ([string]$soapBookResp.Content).TrimStart([char]0xFEFF)
    $soapSuccessNode = $soapBookXml.SelectSingleNode("//*[local-name()='BookCruiseRoomResult']/*[local-name()='success']")
    $soapBookingIdNode = $soapBookXml.SelectSingleNode("//*[local-name()='BookCruiseRoomResult']/*[local-name()='booking_id']")
    $soapRoomNumNode = $soapBookXml.SelectSingleNode("//*[local-name()='BookCruiseRoomResult']/*[local-name()='room_number']")

    $soapBookingId = if ($null -ne $soapBookingIdNode) { $soapBookingIdNode.InnerText.Trim() } else { "" }
    $soapRoomNum = if ($null -ne $soapRoomNumNode) { $soapRoomNumNode.InnerText.Trim() } else { "" }
    if (-not [string]::IsNullOrWhiteSpace($soapBookingId)) {
        Register-BookingCodeForCleanup $soapBookingId
    }

    Assert-Condition ($null -ne $soapSuccessNode -and $soapSuccessNode.InnerText.Trim() -eq "true") `
        "SOAP BookCruiseRoom returned <success>true</success>"
    Assert-Condition ($soapBookingId -match "^CRU-\d{6}-[A-Z0-9]{6}$" -and -not [string]::IsNullOrWhiteSpace($soapRoomNum)) `
        "SOAP BookCruiseRoom returned booking_id '$soapBookingId' and room_number '$soapRoomNum'"

    $testBodySucceeded = $true
} finally {
    # =========================================================================
    # 4. MANDATORY CLEANUP against (LocalDB)\MSSQLLocalDB CruiseSystem_Local
    # =========================================================================
    if ($script:CreatedBookingCodes.Count -gt 0) {
        $connStr = "Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=CruiseSystem_Local;Integrated Security=True;Connect Timeout=10"
        $conn = $null
        try {
            $conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
            $conn.Open()

            $deletedRows = 0
            foreach ($code in $script:CreatedBookingCodes) {
                $delCmd = $conn.CreateCommand()
                $delCmd.CommandText = "DELETE FROM dbo.CruiseBookings WHERE BookingCode = @BookingCode;"
                [void]$delCmd.Parameters.Add("@BookingCode", [System.Data.SqlDbType]::NVarChar, 25)
                $delCmd.Parameters["@BookingCode"].Value = $code
                $deletedRows += $delCmd.ExecuteNonQuery()

                $chkCmd = $conn.CreateCommand()
                $chkCmd.CommandText = "SELECT COUNT(*) FROM dbo.CruiseBookings WHERE BookingCode = @BookingCode AND Status = N'Confirmed';"
                [void]$chkCmd.Parameters.Add("@BookingCode", [System.Data.SqlDbType]::NVarChar, 25)
                $chkCmd.Parameters["@BookingCode"].Value = $code
                $remaining = [int]$chkCmd.ExecuteScalar()
                if ($remaining -ne 0) {
                    throw "Cleanup verification failed: BookingCode '$code' still has $remaining Confirmed row(s) in dbo.CruiseBookings."
                }
            }

            Write-Host "[CLEANUP] Removed $deletedRows temporary Cruise booking row(s) across $($script:CreatedBookingCodes.Count) BookingCode(s); 0 Confirmed rows remain." -ForegroundColor Yellow
        } catch {
            if ($testBodySucceeded) {
                throw "Mandatory Cruise test cleanup failed: $($_.Exception.Message)"
            } else {
                Write-Warning "Mandatory Cruise test cleanup encountered an error after test failure: $($_.Exception.Message)"
            }
        } finally {
            if ($null -ne $conn) {
                $conn.Close()
                $conn.Dispose()
            }
        }
    }
}

Write-Host "All $($script:PassedAssertions) Cruise Web Service checks passed cleanly!" -ForegroundColor Cyan

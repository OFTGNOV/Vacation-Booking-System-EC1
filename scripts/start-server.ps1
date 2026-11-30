param(
    [int]$HttpPort = 54381,
    [int]$HttpsPort = 44381,
    [switch]$OpenBrowser
)

$ErrorActionPreference = "Stop"

[string]$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
[string]$projectDir = [System.IO.Path]::Combine($repoRoot, "JTBVacationBooking")
$templateConfig = "C:\Program Files\IIS Express\config\templates\PersonalWebServer\applicationhost.config"
$iisExpressExe = "C:\Program Files\IIS Express\iisexpress.exe"

if (-not (Test-Path $projectDir)) {
    throw "Web project folder not found at $projectDir"
}

if (-not (Test-Path $iisExpressExe)) {
    throw "IIS Express not found at $iisExpressExe"
}

if (-not (Test-Path $templateConfig)) {
    throw "IIS Express template configuration not found at $templateConfig"
}

$configDir = Join-Path $repoRoot ".vs\JTBVacationBooking\config"
if (-not (Test-Path $configDir)) {
    New-Item -ItemType Directory -Path $configDir -Force | Out-Null
}

$configPath = Join-Path $configDir "applicationhost.config"

[xml]$xml = Get-Content -Path $templateConfig -Raw

$sitesNode = $xml.configuration.'system.applicationHost'.sites
$existingSite = $sitesNode.site | Where-Object { $_.name -eq "JTBVacationBooking" } | Select-Object -First 1

if ($null -eq $existingSite) {
    $siteNode = $sitesNode.site | Select-Object -First 1
    $siteNode.name = "JTBVacationBooking"
    $siteNode.id = "1"
    $siteNode.serverAutoStart = "true"
} else {
    $siteNode = $existingSite
}

$siteNode.application.virtualDirectory.SetAttribute("physicalPath", [string]$projectDir)

$bindingsNode = $siteNode.bindings
$bindingsNode.RemoveAll()

$httpBinding = $xml.CreateElement("binding")
$httpBinding.SetAttribute("protocol", "http")
$httpBinding.SetAttribute("bindingInformation", "*:${HttpPort}:localhost")
[void]$bindingsNode.AppendChild($httpBinding)

$httpsBinding = $xml.CreateElement("binding")
$httpsBinding.SetAttribute("protocol", "https")
$httpsBinding.SetAttribute("bindingInformation", "*:${HttpsPort}:localhost")
[void]$bindingsNode.AppendChild($httpsBinding)

$xml.Save($configPath)

Write-Host "JTB Vacation Booking + Airline System ready on IIS Express:" -ForegroundColor Cyan
Write-Host "  Main Vacation Site : http://localhost:$HttpPort/Default.aspx" -ForegroundColor Green
Write-Host "  Airline Portal     : http://localhost:$HttpPort/Airline/Default.aspx" -ForegroundColor Green
Write-Host "  JSON Availability  : http://localhost:$HttpPort/Airline/Services/AirlineAvailability.ashx" -ForegroundColor Yellow
Write-Host "  JSON Booking       : http://localhost:$HttpPort/Airline/Services/AirlineBooking.ashx" -ForegroundColor Yellow
Write-Host "  SOAP / ASMX WSDL   : http://localhost:$HttpPort/Airline/Services/AirlineWebService.asmx?WSDL" -ForegroundColor Yellow
Write-Host "  HTTPS Binding      : https://localhost:$HttpsPort/Default.aspx" -ForegroundColor DarkCyan

if ($OpenBrowser) {
    Start-Process "http://localhost:$HttpPort/Default.aspx"
}

Get-Process -Name "iisexpress" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

& $iisExpressExe "/config:$configPath" "/site:JTBVacationBooking"

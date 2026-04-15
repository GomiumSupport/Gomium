# Run this script as Administrator to register Gomium Browser
# so VS Code Live Server can find it

param([string]$ExePath = "$env:ProgramFiles\GomiumBrowser\GomiumBrowser.exe")

if (-not (Test-Path $ExePath)) {
    Write-Host "GomiumBrowser.exe not found at: $ExePath" -ForegroundColor Red
    Write-Host "Please provide the correct path: .\register-gomium-vscode.ps1 -ExePath 'C:\path\to\GomiumBrowser.exe'"
    exit 1
}

Write-Host "Registering Gomium Browser..." -ForegroundColor Cyan

# Register in HKCU
$regBase = "HKCU:\Software\Clients\StartMenuInternet\GomiumBrowser"
New-Item -Path $regBase -Force | Out-Null
Set-ItemProperty -Path $regBase -Name "(Default)" -Value "Gomium Browser"
New-Item -Path "$regBase\DefaultIcon" -Force | Out-Null
Set-ItemProperty -Path "$regBase\DefaultIcon" -Name "(Default)" -Value "$ExePath,0"
New-Item -Path "$regBase\shell\open\command" -Force | Out-Null
Set-ItemProperty -Path "$regBase\shell\open\command" -Name "(Default)" -Value "`"$ExePath`" `"%1`""

# Register capabilities
$capBase = "HKCU:\Software\GomiumBrowser\Capabilities"
New-Item -Path $capBase -Force | Out-Null
Set-ItemProperty -Path $capBase -Name "ApplicationName" -Value "Gomium Browser"
New-Item -Path "$capBase\URLAssociations" -Force | Out-Null
Set-ItemProperty -Path "$capBase\URLAssociations" -Name "http"  -Value "GomiumBrowser"
Set-ItemProperty -Path "$capBase\URLAssociations" -Name "https" -Value "GomiumBrowser"

Set-ItemProperty -Path "HKCU:\Software\RegisteredApplications" -Name "GomiumBrowser" `
    -Value "Software\GomiumBrowser\Capabilities"

# Register ProgId
New-Item -Path "HKCU:\Software\Classes\GomiumBrowser\shell\open\command" -Force | Out-Null
Set-ItemProperty -Path "HKCU:\Software\Classes\GomiumBrowser\shell\open\command" `
    -Name "(Default)" -Value "`"$ExePath`" `"%1`""

Write-Host "Done! Gomium Browser is now registered." -ForegroundColor Green
Write-Host "In VS Code settings.json add:" -ForegroundColor Yellow
Write-Host '  "liveServer.settings.CustomBrowser": "GomiumBrowser"' -ForegroundColor White

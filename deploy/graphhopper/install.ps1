<#
.SYNOPSIS
    Installs GraphHopper 11.1 on the server, next to the CleanCom API (Windows Server).

.DESCRIPTION
    Needs Java 17 or newer (Eclipse Temurin 21 JRE from https://adoptium.net). Run as Administrator, from this folder:

        powershell -ExecutionPolicy Bypass -File .\install.ps1

    1. Copies config.yml, the models and update-map.ps1 to $InstallDir and downloads graphhopper-web-11.1.jar.
    2. Downloads the map of Mexico and builds the graph (update-map.ps1; the first time can take a long while).
    3. Registers the task "CleanCom GraphHopper": starts with Windows, as SYSTEM, on http://localhost:8989 only.
    4. Registers the task "CleanCom GraphHopper mapa": refreshes the map every four weeks, Sunday 03:00.
    Then set Routing__TravelTimes=GraphHopper in the API and restart it (README.md).
#>
param(
    [string]$InstallDir = 'C:\CleanCom\graphhopper',
    [string]$ImportMemory = '8g',
    [string]$ServerMemory = '4g'
)

$ErrorActionPreference = 'Stop'
$Version = '11.1'
$Jar = "graphhopper-web-$Version.jar"
$TaskName = 'CleanCom GraphHopper'
$MapTaskName = 'CleanCom GraphHopper mapa'

$java = (Get-Command java -ErrorAction SilentlyContinue).Source
if (-not $java) {
    throw 'Java no está instalado. Instala Eclipse Temurin 21 (JRE) desde https://adoptium.net y abre una consola nueva.'
}

New-Item -ItemType Directory -Force $InstallDir, (Join-Path $InstallDir 'logs') | Out-Null
Copy-Item (Join-Path $PSScriptRoot '*') $InstallDir -Include config.yml, cleancom_turns.json, update-map.ps1 -Force
Set-Location $InstallDir
if (-not (Test-Path $Jar)) {
    Invoke-WebRequest "https://github.com/graphhopper/graphhopper/releases/download/$Version/$Jar" -OutFile $Jar -UseBasicParsing
}

# The server, kept running by the Task Scheduler (output to logs\server.log).
$serverCommand = "/c `"`"$java`" -Xms$ServerMemory -Xmx$ServerMemory -jar $Jar server config.yml >> logs\server.log 2>&1`""
$action = New-ScheduledTaskAction -Execute 'cmd.exe' -Argument $serverCommand -WorkingDirectory $InstallDir
$settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 10 -RestartInterval (New-TimeSpan -Minutes 1) -StartWhenAvailable
$system = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger (New-ScheduledTaskTrigger -AtStartup) -Settings $settings -Principal $system -Force | Out-Null

# The map: built now, then refreshed every four weeks.
& (Join-Path $InstallDir 'update-map.ps1') -InstallDir $InstallDir -ImportMemory $ImportMemory -NoStart
$mapAction = New-ScheduledTaskAction -Execute 'powershell.exe' -WorkingDirectory $InstallDir `
    -Argument "-NoProfile -ExecutionPolicy Bypass -File `"$InstallDir\update-map.ps1`" -InstallDir `"$InstallDir`" -ImportMemory $ImportMemory"
$every4Weeks = New-ScheduledTaskTrigger -Weekly -WeeksInterval 4 -DaysOfWeek Sunday -At '03:00'
Register-ScheduledTask -TaskName $MapTaskName -Action $mapAction -Trigger $every4Weeks -Principal $system -Force | Out-Null

Start-ScheduledTask -TaskName $TaskName
Write-Host 'Esperando a GraphHopper en http://localhost:8989/info ...'
$deadline = (Get-Date).AddMinutes(10)
while ((Get-Date) -lt $deadline) {
    try {
        $info = Invoke-RestMethod 'http://localhost:8989/info' -TimeoutSec 5
        Write-Host "GraphHopper $($info.version) listo. Mapa del $($info.import_date)."
        Write-Host 'Siguiente paso: Routing__TravelTimes=GraphHopper en el API y reiniciarlo.'
        return
    }
    catch { Start-Sleep -Seconds 10 }
}
throw 'GraphHopper no respondió en 10 minutos. Revisa logs\server.log.'

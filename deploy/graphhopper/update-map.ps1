<#
.SYNOPSIS
    Downloads the newest OpenStreetMap extract of Mexico and rebuilds the GraphHopper graph.

.DESCRIPTION
    Runs every four weeks (task "CleanCom GraphHopper mapa", created by install.ps1) and on install. GraphHopper is
    stopped while importing, so the import has the memory; meanwhile the API estimates in a straight line and says so.
    The new graph is built apart (graph-cache-new): if the download or the import fails, the previous graph stays.
#>
param(
    [string]$InstallDir = 'C:\CleanCom\graphhopper',
    [string]$ImportMemory = '8g',
    # On install: build the graph without starting the server (install.ps1 starts it).
    [switch]$NoStart
)

$ErrorActionPreference = 'Stop'
$TaskName = 'CleanCom GraphHopper'
$MapUrl = 'https://download.geofabrik.de/north-america/mexico-latest.osm.pbf'

Set-Location $InstallDir
New-Item -ItemType Directory -Force logs | Out-Null
$log = Join-Path $InstallDir 'logs\update-map.log'
function Write-Log([string]$text) { "$(Get-Date -Format s) $text" | Tee-Object -FilePath $log -Append }

$jar = Get-ChildItem graphhopper-web-*.jar | Sort-Object Name | Select-Object -Last 1
if (-not $jar) { throw "No está graphhopper-web-*.jar en $InstallDir. Corre install.ps1." }

Write-Log "Descargando $MapUrl"
Invoke-WebRequest $MapUrl -OutFile mexico-new.osm.pbf -UseBasicParsing

$task = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
if ($task) {
    Write-Log 'Deteniendo GraphHopper para importar'
    Stop-ScheduledTask -TaskName $TaskName
    Get-CimInstance Win32_Process -Filter "Name = 'java.exe'" |
        Where-Object { $_.CommandLine -like "*$($jar.Name)*server*" } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
}

try {
    if (Test-Path graph-cache-new) { Remove-Item graph-cache-new -Recurse -Force }
    Write-Log "Importando con $ImportMemory de memoria (puede tardar)"
    & java "-Xmx$ImportMemory" "-Ddw.graphhopper.datareader.file=mexico-new.osm.pbf" "-Ddw.graphhopper.graph.location=graph-cache-new" `
        -jar $jar.Name import config.yml *>> (Join-Path $InstallDir 'logs\import.log')
    if ($LASTEXITCODE -ne 0) { throw "La importación terminó con código $LASTEXITCODE; se queda el mapa anterior. Ver logs\import.log." }

    # Swap: the previous graph and map are kept one cycle as graph-cache-old and mexico-old.osm.pbf.
    if (Test-Path graph-cache-old) { Remove-Item graph-cache-old -Recurse -Force }
    if (Test-Path graph-cache) { Rename-Item graph-cache graph-cache-old }
    Rename-Item graph-cache-new graph-cache
    if (Test-Path mexico-latest.osm.pbf) { Move-Item mexico-latest.osm.pbf mexico-old.osm.pbf -Force }
    Move-Item mexico-new.osm.pbf mexico-latest.osm.pbf -Force
    Write-Log 'Mapa actualizado'
}
finally {
    if ($task -and -not $NoStart) {
        Write-Log 'Iniciando GraphHopper'
        Start-ScheduledTask -TaskName $TaskName
    }
}

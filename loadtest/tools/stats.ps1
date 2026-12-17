<#
.SYNOPSIS
  Eroforras-mintavetelezes a terheleses teszt alatt (a LAPTOPON fut, ahol a kontenerek).

.DESCRIPTION
  N masodpercenkent rogziti minden kontener CPU- es memoriahasznalatat (docker stats),
  valamint a PostgreSQL nyitott kapcsolatainak szamat. Az eredmeny egy CSV, amelyet a k6
  idobelyegeivel lehet osszevetni.

  Leallitas: Ctrl+C. A mar kiirt sorok megmaradnak.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File loadtest\tools\stats.ps1
  powershell -ExecutionPolicy Bypass -File loadtest\tools\stats.ps1 -IntervalSec 5 -Out loadtest\results\stats.csv
#>
param(
    [string]$Out = "loadtest\results\stats-$(Get-Date -Format yyyyMMdd-HHmmss).csv",
    [int]$IntervalSec = 5
)

$dir = Split-Path -Parent $Out
if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }

"time;container;cpu_percent;mem_used;mem_limit;pg_connections" | Out-File -Encoding utf8 -FilePath $Out
Write-Host "Mintavetelezes -> $Out (Ctrl+C a leallitashoz)"

while ($true) {
    $t = (Get-Date).ToString("yyyy-MM-ddTHH:mm:ss")

    # A PostgreSQL oldali kapcsolatszam: ezt veti ossze a 11.4. keszletmeretezesevel.
    $pg = docker exec lt-postgres psql -U loadtest -d loadtest -tAc "select count(*) from pg_stat_activity where datname = 'loadtest'"
    if ($pg) { $pg = "$pg".Trim() } else { $pg = "" }

    $lines = docker stats --no-stream --format "{{.Name}};{{.CPUPerc}};{{.MemUsage}}"
    foreach ($line in $lines) {
        $p = $line -split ';'
        $mem = $p[2] -split ' / '
        "$t;$($p[0]);$($p[1].TrimEnd('%'));$($mem[0]);$($mem[1]);$pg" | Out-File -Append -Encoding utf8 -FilePath $Out
    }

    Start-Sleep -Seconds $IntervalSec
}

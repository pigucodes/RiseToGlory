param([string]$LeagueDir, [string]$OutDir, [string]$Report)
# Clubs that already have a "crest" in the league data are skipped, so the script can be re-run to fill gaps.
# Looks up every club on TheSportsDB (free key) and downloads its 250px badge.
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $OutDir | Out-Null
$country = @{ 'eng' = 'England|Wales'; 'esp' = 'Spain'; 'ger' = 'Germany'; 'ita' = 'Italy'; 'fra' = 'France'; 'usa' = 'USA|United States|Canada'; 'sau' = 'Saudi Arabia' }
$rows = @()

function Search-Team([string]$q) {
    for ($try = 0; $try -lt 4; $try++) {
        try {
            $r = Invoke-RestMethod ("https://www.thesportsdb.com/api/v1/json/123/searchteams.php?t=" + [uri]::EscapeDataString($q)) -TimeoutSec 30
            Start-Sleep -Milliseconds 2100
            return @($r.teams | Where-Object { $_ -and $_.strSport -eq 'Soccer' })
        } catch {
            Start-Sleep -Seconds (10 * ($try + 1))
        }
    }
    return @()
}

function Norm([string]$s) { ($s.ToLowerInvariant() -replace '[^a-z0-9]', '') }

foreach ($file in Get-ChildItem "$LeagueDir\*.json") {
    $json = [IO.File]::ReadAllText($file.FullName) | ConvertFrom-Json
    $want = $country[$json.league.id.Split('-')[0]]
    foreach ($club in $json.clubs) {
        if ($club.crest) { continue }
        $terms = @($club.name, $club.shortName, ($club.name -replace '^(FC|AFC|AC|AS|SC|SV|RC|OGC|RCD|CA|TSG|VfB|1\. FC|1\. FSV|FSV) ', '') -replace ' (FC|AFC|CF)$', '') | Select-Object -Unique
        $best = $null; $used = ''
        foreach ($t in $terms) {
            $cands = Search-Team $t
            $inCountry = @($cands | Where-Object { $_.strCountry -match "^($want)$" })
            if ($inCountry.Count -gt 0) {
                $exact = $inCountry | Where-Object { (Norm $_.strTeam) -eq (Norm $club.name) -or (Norm $_.strTeam) -eq (Norm $club.shortName) } | Select-Object -First 1
                $best = if ($exact) { $exact } else { $inCountry[0] }
                $used = $t
                break
            }
        }
        $status = 'missing'; $bytes = 0
        if ($best -and $best.strBadge) {
            $file = if ($club.id -match '^(CON|PRN|AUX|NUL|COM\d|LPT\d)$') { $club.id + '_' } else { $club.id }  # reserved Windows device names
            $path = Join-Path $OutDir ($file + '.png')
            for ($try = 0; $try -lt 3; $try++) {
                try { Invoke-WebRequest ($best.strBadge + '/small') -OutFile $path -UseBasicParsing -TimeoutSec 60; break } catch { Start-Sleep -Seconds 5 }
            }
            if (Test-Path $path) {
                $head = [IO.File]::ReadAllBytes($path)[0..3]
                if ($head[0] -eq 0x89 -and $head[1] -eq 0x50) { $status = 'ok'; $bytes = (Get-Item $path).Length }
                else { Remove-Item $path; $status = 'not-png' }
            }
        }
        $rows += [pscustomobject]@{ league = $json.league.id; id = $club.id; club = $club.name; status = $status; matched = $best.strTeam; dbLeague = $best.strLeague; query = $used; bytes = $bytes }
        Write-Output ("{0,-6} {1,-4} {2,-28} {3,-8} {4} [{5}]" -f $json.league.id, $club.id, $club.name, $status, $best.strTeam, $best.strLeague)
    }
}
$rows | Export-Csv $Report -NoTypeInformation -Encoding UTF8
Write-Output "DONE ok=$(($rows | Where-Object status -eq 'ok').Count) total=$($rows.Count)"

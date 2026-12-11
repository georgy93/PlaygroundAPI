param([switch] $Detached)

# Relaunches itself in the background so the Visual Studio launch isn't held up while the containers start.
if (-not $Detached) {
    Start-Process powershell -WindowStyle Hidden -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Detached'
    return
}

$ProgressPreference = 'SilentlyContinue'

$pages = [System.Collections.Generic.List[object]]@(
    @{ Ready = 'http://localhost:3000/api/health'; Url = 'http://localhost:3000/d/playground-api' },
    @{ Ready = 'http://localhost:5601/api/data_views/data_view/playground-logs'; Url = 'http://localhost:5601/app/discover#/?_g=(time:(from:now-15m,to:now))' }
)

$deadline = (Get-Date).AddMinutes(10)

while ($pages.Count -gt 0 -and (Get-Date) -lt $deadline) {
    foreach ($page in @($pages)) {
        try {
            Invoke-WebRequest -Uri $page.Ready -UseBasicParsing -TimeoutSec 5 | Out-Null
            Start-Process $page.Url
            [void]$pages.Remove($page)
        }
        catch { }
    }

    Start-Sleep -Seconds 3
}

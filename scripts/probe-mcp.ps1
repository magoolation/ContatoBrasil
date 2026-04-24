param([string[]]$Urls = @("http://localhost:65022", "http://localhost:5480", "http://localhost:65028"))

foreach ($u in $Urls) {
    Write-Host "--- $u ---"
    try {
        $r = Invoke-WebRequest -UseBasicParsing -Method GET -TimeoutSec 3 $u
        Write-Host "GET / =>" $r.StatusCode
    }
    catch {
        $msg = $_.Exception.Message
        if ($msg.Length -gt 200) { $msg = $msg.Substring(0, 200) }
        Write-Host "GET / =>" $_.Exception.Response.StatusCode "err=" $msg
    }
}

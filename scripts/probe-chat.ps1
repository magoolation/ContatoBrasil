param(
    [string]$Url = "http://localhost:5180/chat/demo1",
    [string]$Message = "ola, quero ver minha fatura"
)

try {
    $body = @{ message = $Message } | ConvertTo-Json
    $r = Invoke-WebRequest -UseBasicParsing -Method POST -ContentType 'application/json' -Body $body $Url
    Write-Host "STATUS:" $r.StatusCode
    Write-Host "BODY:" $r.Content
}
catch {
    Write-Host "STATUS:" $_.Exception.Response.StatusCode
    $errMsg = $_.Exception.Message
    if ($errMsg.Length -gt 400) { $errMsg = $errMsg.Substring(0, 400) }
    Write-Host "ERR:" $errMsg
    if ($_.ErrorDetails) { Write-Host "DETAIL:" $_.ErrorDetails.Message }
}

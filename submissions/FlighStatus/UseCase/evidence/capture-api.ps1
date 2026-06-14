$ProgressPreference = 'SilentlyContinue'
$base = 'http://localhost:5080/flights/status'
$evidence = $PSScriptRoot
if (-not $evidence) { $evidence = (Get-Location).Path }

$flights = 'SK100', 'SK200', 'SK300', 'SK400', 'SK500', 'SK600', 'SK700', 'SK999'
$all = [ordered]@{}
foreach ($f in $flights) {
    $all[$f] = Invoke-RestMethod "${base}?flightNumber=${f}&date=2026-06-14"
}
$all | ConvertTo-Json -Depth 6 | Out-File (Join-Path $evidence '03-api-responses.json') -Encoding utf8

$val = [System.Collections.Generic.List[object]]::new()
function Capture($name, $url) {
    try {
        Invoke-RestMethod $url | Out-Null
        $code = 200; $body = '(unexpected 200)'
    } catch {
        $code = [int]$_.Exception.Response.StatusCode
        $body = $_.ErrorDetails.Message
    }
    $val.Add([pscustomobject]@{ case = $name; httpStatus = $code; body = $body })
}
Capture 'missing flightNumber' "${base}?date=2026-06-14"
Capture 'missing date' "${base}?flightNumber=SK100"
Capture 'bad date format' "${base}?flightNumber=SK100&date=14-06-2026"
$val | ConvertTo-Json -Depth 5 | Out-File (Join-Path $evidence '04-validation.json') -Encoding utf8

Write-Output '=== Flight responses ==='
$all.GetEnumerator() | ForEach-Object {
    '{0,-6} status={1,-10} source={2}' -f $_.Key, $_.Value.status, $_.Value.source
}
Write-Output '=== Validation ==='
$val | ForEach-Object { '{0,-22} => HTTP {1}' -f $_.case, $_.httpStatus }

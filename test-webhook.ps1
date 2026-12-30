# Sends a test enquiry. -PageId must be the Facebook Page / Instagram account ID saved in that company's Settings > Integrations.
# Usage: .\test-webhook.ps1 -Url http://localhost:PORT/Webhook.ashx -Secret <AppSecret> -PageId 123456 -Type facebook
param([Parameter(Mandatory)][string]$Url, [Parameter(Mandatory)][string]$Secret, [Parameter(Mandatory)][string]$PageId,
      [ValidateSet('facebook','instagram','leadad')][string]$Type = 'facebook')
$id = [guid]::NewGuid().ToString('N')
$msg = '{"sender":{"id":"100000004321"},"recipient":{"id":"1"},"message":{"mid":"' + $id + '","text":"I need a website. What are the charges?"}}'
switch ($Type) {
  'facebook'  { $json = '{"object":"page","entry":[{"id":"' + $PageId + '","messaging":[' + $msg + ']}]}' }
  'instagram' { $json = '{"object":"instagram","entry":[{"id":"' + $PageId + '","messaging":[' + $msg + ']}]}' }
  'leadad'    { $json = '{"object":"page","entry":[{"id":"' + $PageId + '","changes":[{"field":"leadgen","value":{"leadgen_id":"' + $id + '","field_data":[{"name":"full_name","values":["Test Customer"]},{"name":"phone_number","values":["+919800000001"]}]}}]}]}' }
}
$bytes = [Text.Encoding]::UTF8.GetBytes($json)
$hmac = [System.Security.Cryptography.HMACSHA256]::new([Text.Encoding]::UTF8.GetBytes($Secret))
$sig = 'sha256=' + ([BitConverter]::ToString($hmac.ComputeHash($bytes)) -replace '-', '').ToLower()
(Invoke-WebRequest -Uri $Url -Method Post -Body $bytes -ContentType 'application/json' -Headers @{ 'X-Hub-Signature-256' = $sig } -UseBasicParsing).StatusCode

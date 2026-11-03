param(
    [string]$Text,
    [string]$ConversationId,
    [string]$BaseUrl
)

$OutputEncoding = [Text.Encoding]::UTF8
[Console]::OutputEncoding = [Text.Encoding]::UTF8

if ([string]::IsNullOrWhiteSpace($Text)) {
    $Text = "check shipping status"
}
if ([string]::IsNullOrWhiteSpace($ConversationId)) {
    $guid = [guid]::NewGuid().ToString('N')
    $ConversationId = "cli-$guid"
}
if ([string]::IsNullOrWhiteSpace($BaseUrl)) {
    $BaseUrl = "http://127.0.0.1:8000"
}

$json = @{
    channel = "web"
    conversation_id = $ConversationId
    text = $Text
} | ConvertTo-Json -Compress

# PowerShell 5 may otherwise send Chinese JSON using the system code page.
$body = [Text.Encoding]::UTF8.GetBytes($json)
$result = Invoke-RestMethod `
    -Uri "$BaseUrl/demo/v1/messages" `
    -Method Post `
    -ContentType "application/json; charset=utf-8" `
    -Body $body

Write-Output "status: $($result.status)"
if ($result.metadata.route) {
    Write-Output "intent: $($result.metadata.route.intent)"
    Write-Output "agent: $($result.metadata.route.target_agent)"
}
if ($result.outbound_message) {
    Write-Output "reply: $($result.outbound_message.content)"
}
if ($result.handoff) {
    Write-Output "handoff: $($result.handoff.reason)"
}
if ($result.metadata.guardrail_reason) {
    Write-Output "guardrail: $($result.metadata.guardrail_reason)"
}

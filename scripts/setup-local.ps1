$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
$environmentFile = Join-Path $projectDirectory '.env'
if (Test-Path -LiteralPath $environmentFile) {
    Write-Host 'Existing .env preserved. Read its DEMO_PASSWORD locally for the demo account password.'
    exit 0
}
function New-LocalSecret([int] $byteCount) {
    $secretBytes = New-Object byte[] $byteCount
    $randomSource = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $randomSource.GetBytes($secretBytes) }
    finally { $randomSource.Dispose() }
    [Convert]::ToBase64String($secretBytes)
}
$databasePassword = New-LocalSecret 32
$signingSecret = New-LocalSecret 64
$demoPassword = New-LocalSecret 24
$settings = @(
    'FRONTEND_PORT=4100', 'API_PORT=5100', 'POSTGRES_PORT=5435', 'REDIS_PORT=6385',
    'MAILPIT_UI_PORT=8025', 'MAILPIT_SMTP_PORT=1025', 'SEQ_UI_PORT=5345', 'POSTGRES_DB=sinirlicarsi_db',
    'POSTGRES_USER=sinirli_admin', "POSTGRES_PASSWORD=$databasePassword", "JWT_SECRET=$signingSecret",
    'JWT_ISSUER=SinirliCarsi.Api', 'JWT_AUDIENCE=SinirliCarsi.Client',
    'SEED_DEMO_DATA=true', "DEMO_PASSWORD=$demoPassword", 'SEQ_ACCEPT_EULA=N', 'SEQ_SERVER_URL='
)
[System.IO.File]::WriteAllLines($environmentFile, $settings, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'Private local .env created. Keep it private; do not commit or screenshot it.'
Write-Host 'Demo logins use DEMO_PASSWORD from this file. Seq stays disabled unless explicitly configured.'

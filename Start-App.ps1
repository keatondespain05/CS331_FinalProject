$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

# Prefer this application's Node.js 22 installation over other system versions.
$nodeRoot = Join-Path $env:LOCALAPPDATA 'Programs\NodeJS22'
$nodeExe = Get-ChildItem -LiteralPath $nodeRoot -Filter node.exe -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
if (-not $nodeExe) {
    $nodeExe = (Get-Command node.exe -ErrorAction Stop).Source
}
if ((& $nodeExe --version) -notmatch '^v22\.') {
    throw 'This application requires Node.js 22. See README.md.'
}
$env:Path = (Split-Path -Parent $nodeExe) + ';' + $env:Path

foreach ($port in @(3310, 5059)) {
    if (Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue) {
        throw "Port $port is already in use. Stop the existing server before starting this application."
    }
}
if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'node_modules\express\package.json')) -or
    -not (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'node_modules\zxcvbn\dist\zxcvbn.js'))) {
    & (Join-Path (Split-Path -Parent $nodeExe) 'npm.cmd') ci
    if ($LASTEXITCODE -ne 0) { throw 'Frontend dependency installation failed.' }
}

$frontend = $null
try {
    $frontend = Start-Process -FilePath $nodeExe -ArgumentList 'server.js' -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -PassThru
    Write-Host 'Open http://localhost:3310 after the API reports that it is listening.'
    Write-Host 'Press Ctrl+C to stop the application.'
    & dotnet run --project (Join-Path $PSScriptRoot 'CS331_FinalProject\CS331_FinalProject.csproj') --launch-profile http
    if ($LASTEXITCODE -ne 0) { throw 'The API exited with an error.' }
}
finally {
    if ($frontend -and -not $frontend.HasExited) {
        Stop-Process -Id $frontend.Id -ErrorAction SilentlyContinue
    }
}

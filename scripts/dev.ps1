param(
    [ValidateSet('run','smoke','export','update')][string]$Mode = 'run'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $root
function Invoke-Checked {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program exited with code $LASTEXITCODE" }
}
if ($Mode -eq 'update') {
    if ((git branch --show-current) -ne 'main' -or $LASTEXITCODE -ne 0) { throw 'Switch to main first.' }
    $dirty = git status --porcelain --untracked-files=no
    if ($LASTEXITCODE -ne 0 -or $dirty) { throw 'Tracked files have changes.' }
    Invoke-Checked git @('pull','--ff-only','origin','main')
    $Mode = 'run'
}
$godot = if ($env:GODOT_BIN) { $env:GODOT_BIN } else { 'godot' }
$version = & $godot --version
if ($LASTEXITCODE -ne 0 -or $version -notmatch '^4\.7\.2\.stable\.mono') { throw 'Godot 4.7.2 .NET editor required (use its console executable on Windows).' }
$project = Join-Path $root 'game'
Invoke-Checked $godot @('--headless','--path',$project,'--editor','--import')
Invoke-Checked dotnet @('build',(Join-Path $project 'Tower.Game.csproj'),'--configuration','Debug')
switch ($Mode) {
    'smoke' {
        $output = & $godot --headless --path $project --quit-after 120 -- --smoke-test 2>&1
        $code = $LASTEXITCODE
        $output | Write-Host
        if ($code -ne 0 -or ($output -join "`n") -notmatch 'TOWER_BOOTSTRAP_SMOKE_OK') { throw 'Bootstrap smoke test failed.' }
    }
    'export' {
        $destination = Join-Path $root 'dist/windows'
        New-Item -ItemType Directory -Force $destination | Out-Null
        $exe = Join-Path $destination 'TheTower.exe'
        Invoke-Checked $godot @('--headless','--path',$project,'--export-release','Windows x86_64',$exe)
        if (-not (Test-Path $exe -PathType Leaf)) { throw 'Export missing.' }
    }
    'run' { Invoke-Checked $godot @('--path',$project) }
}

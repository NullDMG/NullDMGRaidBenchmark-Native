[CmdletBinding()]
param(
    [Parameter(Position=0)]
    [ValidateSet('Verify','Benchmark','Live','Record')]
    [string]$Mode = 'Verify',
    [string]$Tape,
    [ValidateRange(1024,65535)]
    [int]$Port = 42690
)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$out = $project + '-Output'
$player = Join-Path $out 'Windows\NullDMG.exe'
$artifacts = Join-Path $out 'Server'
$server = Join-Path $artifacts 'bin\RaidHost\release\RaidHost.exe'
$online = $Mode -in 'Live','Record'
$render = $Mode -in 'Live','Benchmark'

if ($render -and !(Test-Path -LiteralPath $player -PathType Leaf)) {
    throw "Build the Windows player in Unity first. Expected $player"
}
if ($online -and $Tape) { throw 'Use -Tape with Verify or Benchmark only.' }
if (!$online) {
    if (!$Tape) { $Tape = Join-Path $project 'Assets\StreamingAssets\Vanguard.ndmg' }
    $Tape = (Get-Item -LiteralPath $Tape).FullName
}
if ($Mode -ne 'Benchmark') {
    dotnet build "$PSScriptRoot\RaidHost.csproj" -c Release --artifacts-path $artifacts --nologo
    if ($LASTEXITCODE -ne 0) { throw 'RaidHost build failed.' }
}
function Test-Recording([string]$Path) {
    & $server verify --file $Path
    if ($LASTEXITCODE -ne 0) { throw "Recording verification failed for $Path" }
}
if ($Mode -eq 'Verify') {
    Test-Recording $Tape
    return
}

$run = Join-Path $out ('Runs\{0}-{1}-{2}' -f (Get-Date -Format 'yyyyMMdd-HHmmss-fff'),$Mode,$PID)
New-Item -ItemType Directory -Path $run | Out-Null
Write-Host "Run directory  $run"
$children = [Collections.Generic.List[System.Diagnostics.Process]]::new()

function Start-RaidService([string]$Role, [string]$Options) {
    $process = Start-Process -FilePath $server -WorkingDirectory $run -WindowStyle Hidden -PassThru -ArgumentList "$Role --port $Port $Options" -RedirectStandardOutput "$run\$Role.log" -RedirectStandardError "$run\$Role.err"
    $children.Add($process)
    return $process
}

try {
    if ($online) {
        $listener = Start-RaidService 'server' '--report server.json'
        # A TCP probe would consume one of the 513 connection slots.
        $timeout = [DateTime]::UtcNow.AddSeconds(15)
        while (!(Select-String -LiteralPath "$run\server.log" -Pattern 'Listening on loopback' -Quiet)) {
            if ($listener.HasExited -or [DateTime]::UtcNow -gt $timeout) {
                throw "Cannot start the local server on port $Port. See $run\server.err"
            }
            Start-Sleep -Milliseconds 100
        }
        Start-RaidService 'bots' '' | Out-Null
        if (!$render) { Start-RaidService 'record' '--file raid.ndmg' | Out-Null }
    }
    if ($render) {
        $options = '-screen-fullscreen 0 -screen-width 1600 -screen-height 900 -force-d3d11'
        $options += " -raidOut ""$run\run"" -logFile ""$run\player.log"""
        if ($online) { $options += " -raidLive $Port -raidRecord ""$run\raid.ndmg""" }
        else { $options += " -raidWarm 20 -raidTape ""$Tape""" }
        $game = Start-Process -FilePath $player -WorkingDirectory $run -ArgumentList $options -PassThru
        $children.Add($game)
    }

    $timeout = [DateTime]::UtcNow.AddMinutes(5)
    do {
        $running = $false
        foreach ($child in $children) {
            if (!$child.HasExited) { $running = $true }
            elseif ($child.ExitCode -ne 0) { throw "$($child.ProcessName) exited with $($child.ExitCode). See $run" }
        }
        if ([DateTime]::UtcNow -gt $timeout) { throw "Run timed out. See $run" }
        if ($running) { Start-Sleep -Milliseconds 500 }
    } while ($running)
}
finally {
    foreach ($child in $children) {
        if (!$child.HasExited) { $child.Kill() }
        $child.Dispose()
    }
}

if ($online) {
    $stats = Get-Content -LiteralPath "$run\server.json" -Raw | ConvertFrom-Json
    if ($stats.bots -ne 512 -or $stats.steps -ne 3600 -or $stats.minActive -ne 512) {
        throw "Incomplete server workload. See $run\server.json"
    }
    Test-Recording "$run\raid.ndmg"
}
if ($render) {
    $sample = Get-Content -LiteralPath "$run\run.json" -Raw | ConvertFrom-Json
    if (!$sample.complete -or !$sample.locked -or $sample.logicOnly -or $sample.firstMismatch -ne -1 -or
        $sample.steps -ne 3600 -or $sample.players -ne 512 -or $sample.bossCount -ne 6 -or
        $sample.frames -le 0 -or $sample.fullBattleFps -le 0 -or $sample.pendingAtEnd -ne 0 -or
        (!$online -and $sample.warmupSeconds -ne 20)) {
        throw "Invalid benchmark. See $run\run.json"
    }
    $sample | Select-Object variant, mode, fullBattleFps, fullBattleMeanMs, fullBattleP99Ms, fps, sequence, state, forecastEnd
}

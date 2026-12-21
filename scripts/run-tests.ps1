#requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateNotNullOrEmpty()]
    [string] $BaseRef = 'HEAD',
    [string] $UnityPath,
    [switch] $Plan,
    [switch] $DotNetPlan
)

$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$modulePlatforms = @{
    Arena = @('EditMode', 'PlayMode')
    Camera = @('PlayMode')
    Combat = @('EditMode', 'PlayMode')
    FlightControls = @('EditMode', 'PlayMode')
    Hud = @('PlayMode')
    Menu = @('PlayMode')
    TargetLock = @('PlayMode')
}
$portableModules = @('Arena', 'Combat', 'FlightControls')

$pathModules = [ordered]@{
    '^Assets/Scripts/Simulation/FlightSimulation\.cs$|^Assets/Tests/EditMode/FlightSimulationTests\.cs$' = 'FlightControls'
    '^Assets/Scripts/Simulation/ArenaBounds\.cs$|^Assets/Tests/EditMode/ArenaBoundsTests\.cs$|^Assets/Scripts/View/ArenaBoundaryView\.cs$' = 'Arena'
    '^Assets/Scripts/Simulation/(EnergyAttackCycle|EnergyBoltSimulation|SentinelState|SentinelTeamState)\.cs$|^Assets/Tests/EditMode/(EnergyBoltSimulation|SentinelCombat)Tests\.cs$|^Assets/Scripts/View/(EnergyAttack|FlightCombatAudio)View\.cs$|^Assets/Audio/' = 'Combat'
    '^Assets/Scripts/Simulation/SimulationMath\.cs$|^Assets/Scripts/Bridge/SimulationVectors\.cs$' = $portableModules
    '^Assets/Scripts/Bridge/PlayerInputReader\.cs$|^Assets/InputSystem_Actions\.inputactions$|^ProjectSettings/InputManager\.asset$' = @('FlightControls', 'Camera', 'Combat', 'TargetLock')
    '^Assets/Scripts/View/Fighter(View|MotionView)\.cs$' = @('Camera', 'FlightControls')
    '^Assets/Scripts/View/TargetLockView\.cs$' = @('TargetLock', 'Hud')
    '^Assets/Scripts/View/DuelHudView\.cs$' = 'Hud'
    '^Assets/Scripts/(View/FlightMenuView|Bridge/FlightMenuController)\.cs$' = 'Menu'
    '^Assets/Editor/WindowsRelease\.cs$' = 'Menu'
    '^Assets/Scripts/View/StormRingGeometry\.cs$' = @('Arena', 'Camera', 'TargetLock', 'Hud')
    '^Assets/Scripts/View/FlightPrototypeVisuals\.cs$|^Assets/(Shaders|Textures)/' = @('Arena', 'Camera', 'Combat', 'Hud')
    '^Assets/Scripts/Bridge/FighterSimulationRunner\.cs$' = @('FlightControls', 'Arena', 'Camera', 'Combat', 'TargetLock', 'Hud')
    '^Assets/Settings/FlightPrototypeSettings\.asset$|^Assets/Scripts/Bridge/FlightPrototypeSettings\.cs$' = @('FlightControls', 'Arena', 'Combat', 'TargetLock')
    '^ProjectSettings/TimeManager\.asset$' = @('FlightControls', 'Arena', 'Camera', 'Combat')
    '^Assets/Settings/' = @('Arena', 'Camera', 'Hud')
    '^Assets/Scenes/|^Assets/Scripts/Bridge/FlightPrototypeScene\.cs$|^Assets/Tests/PlayMode/SampleSceneFlightPlayModeTests\.cs$|\.asmdef$|^(Packages|ProjectSettings)/' = $modulePlatforms.Keys
}

function Get-GitPaths {
    param([string[]] $GitArguments)
    $stream = git -C $project @GitArguments
    if ($LASTEXITCODE -ne 0) { throw "Git failed: $($GitArguments -join ' ')." }
    ($stream -join "`n").Split([char]0, [System.StringSplitOptions]::RemoveEmptyEntries)
}

$base = git -C $project rev-parse --verify --end-of-options "$BaseRef^{commit}"
if ($LASTEXITCODE -ne 0) { throw "Git could not resolve '$BaseRef' to a commit." }
$changedPaths = if ($DotNetPlan) {
    Get-GitPaths @('diff', '--no-renames', '--name-only', '-z', $base, 'HEAD', '--')
} else {
    Get-GitPaths @('diff', '--cached', '--no-renames', '--name-only', '-z', $base, '--')
    Get-GitPaths @('diff', '--no-renames', '--name-only', '-z', '--')
    Get-GitPaths @('ls-files', '--others', '--exclude-standard', '-z')
}

$unmapped = @()
$requestedModules = foreach ($change in ($changedPaths | Sort-Object -Unique)) {
    $path = $change -replace '\.meta$', ''
    if ($DotNetPlan -and $path -match '^(DotNet/|\.github/workflows/pull-request-tests\.yml$|scripts/run-tests\.ps1$)') {
        $portableModules
        continue
    }
    if ($path -notmatch '^(Assets|Packages|ProjectSettings)/') { continue }
    $rule = $pathModules.Keys.Where({ $path -match $_ }, 'First')
    if ($rule.Count -gt 0) {
        $pathModules[$rule[0]]
    } elseif ($DotNetPlan -and $path -match '^Assets/(Scripts/Simulation|Tests/EditMode)/.+\.cs$') {
        $portableModules
    } elseif ($path -match '/[^/]+\.[^/]+$') {
        $unmapped += $change
    }
}
if (-not $DotNetPlan -and $unmapped.Count -gt 0) {
    throw "No test rules for: $($unmapped -join ', '). Add the paths to the map in scripts/run-tests.ps1."
}

$selected = @($modulePlatforms.Keys | Where-Object { $_ -in $requestedModules } | Sort-Object)
if ($DotNetPlan) {
    $portable = @($selected | Where-Object { $_ -in $portableModules })
    $filter = if ($portable.Count -gt 0 -and $portable.Count -lt $portableModules.Count) {
        ($portable | ForEach-Object { "TestCategory=$_" }) -join '|'
    } else { '' }
    @{ run = $portable.Count -gt 0; filter = $filter } | ConvertTo-Json -Compress
    return
}
$requiresCI = $selected.Count -eq $modulePlatforms.Count

$runs = foreach ($mode in @('EditMode', 'PlayMode')) {
    $categories = @($selected | Where-Object { $mode -in $modulePlatforms[$_] })
    if ($categories.Count -gt 0) {
        [pscustomobject]@{ Platform = $mode; Categories = $categories; RequiresCI = $requiresCI }
    }
}
if ($Plan) { $runs; return }
if (-not $runs) {
    Write-Host 'No Unity changes require tests.'
    return
}
if ($requiresCI) {
    throw 'Git changes affect all test modules. The full suite must run in CI.'
}

if (-not $UnityPath) {
    $versionLine = Get-Content (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -TotalCount 1
    $version = $versionLine -replace '^m_EditorVersion:\s*', ''
    $UnityPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw 'Unity was not found. Pass its executable with -UnityPath.'
}
if (Test-Path -LiteralPath (Join-Path $project 'Temp/UnityLockfile')) {
    throw 'Close this project in Unity before running its tests from the command line.'
}

$resultsDirectory = Join-Path $project "Logs/ModuleTests/$([Guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $resultsDirectory | Out-Null
$failures = foreach ($run in $runs) {
    $mode = $run.Platform
    $results = Join-Path $resultsDirectory "$mode.xml"
    $log = Join-Path $resultsDirectory "$mode.log"
    $categories = $run.Categories -join ';'
    $arguments = @('-batchmode', '-projectPath', $project, '-runTests', '-testPlatform', $mode,
        '-testCategory', $categories, '-testResults', $results, '-logFile', $log)

    Write-Host "$mode [$categories]"
    $launch = [System.Diagnostics.ProcessStartInfo]::new((Resolve-Path -LiteralPath $UnityPath).Path)
    $launch.UseShellExecute = $false
    $launch.CreateNoWindow = $true
    if ($IsWindows -and -not $launch.Environment['ALLUSERSPROFILE']) {
        # Some Windows launchers omit ALLUSERSPROFILE, which Unity Package Manager uses for both config paths.
        $upmConfigRoot = Join-Path ([Environment]::GetFolderPath('CommonApplicationData')) 'Unity/config'
        if (-not $launch.Environment['UPM_GLOBAL_CONFIG_FILE']) {
            $launch.Environment['UPM_GLOBAL_CONFIG_FILE'] = Join-Path $upmConfigRoot 'upmconfig.toml'
        }
        if (-not $launch.Environment['UPM_CONFIG_FILE']) {
            $launch.Environment['UPM_CONFIG_FILE'] = Join-Path $upmConfigRoot 'upm-config.json'
        }
    }
    foreach ($argument in $arguments) { $launch.ArgumentList.Add($argument) }
    $process = [System.Diagnostics.Process]::Start($launch)
    try {
        $process.WaitForExit()
        $exitCode = $process.ExitCode
    } finally {
        $process.Dispose()
    }

    if (Test-Path -LiteralPath $results) {
        [xml] $report = Get-Content -LiteralPath $results -Raw
        $summary = $report.'test-run'
        if ($exitCode -eq 0 -and $summary.result -eq 'Passed' -and [int]$summary.passed -gt 0) {
            Write-Host "$mode passed $($summary.passed) tests. $results"
            continue
        }
    }
    "$mode failed or selected no passing tests (Unity exit $exitCode). $log"
}

if ($failures) { throw ($failures -join [Environment]::NewLine) }

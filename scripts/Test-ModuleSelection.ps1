#requires -Version 7.0
$ErrorActionPreference = 'Stop'

function Invoke-FixtureGit {
    & git -C $fixture @args | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Fixture Git command failed: $($args -join ' ')."
    }
}

function Commit-Fixture {
    param([string] $Message)
    Invoke-FixtureGit -c user.name='Module selection test' -c user.email=fixture@example.invalid -c commit.gpgsign=false commit --quiet -m $Message
}

function Set-FixtureFile {
    param([string] $Path, [string] $Content)
    $fullPath = Join-Path $fixture $Path
    New-Item -ItemType Directory -Path (Split-Path $fullPath -Parent) -Force | Out-Null
    Set-Content -LiteralPath $fullPath -Value $Content
}

function Assert-Selection {
    param([string] $Scenario, [string[]] $Expected, [object[]] $Plan)
    $actual = @($Plan | ForEach-Object { "$($_.Platform)=$($_.Categories -join ';')" })
    if (($actual -join ',') -cne ($Expected -join ',') -or ($Plan.RequiresCI -contains $true)) {
        throw "$Scenario expected [$($Expected -join ',')], got [$($actual -join ',')]."
    }
}

function Assert-DotNetPlan {
    param([string] $Scenario, [bool] $Run, [string] $Filter, [string] $BaseRef)
    $output = @(& $runner -DotNetPlan -BaseRef $BaseRef)
    if ($output.Count -ne 1 -or $output[0] -isnot [string] -or $output[0] -match '[\r\n]') {
        throw "$Scenario expected a single line of JSON."
    }

    $plan = ConvertFrom-Json -InputObject $output[0] -AsHashtable
    if ($plan -isnot [System.Collections.IDictionary] -or $plan.Count -ne 2 -or
        $plan.run -isnot [bool] -or $plan.filter -isnot [string]) {
        throw "$Scenario expected a JSON object with a boolean run and string filter."
    }

    if ($plan.run -ne $Run -or $plan.filter -cne $Filter) {
        throw "$Scenario expected run=$Run and filter=[$Filter], got $($output[0])."
    }
}

$tempDirectory = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path
$fixture = Join-Path $tempDirectory "module-selection-$([Guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $fixture | Out-Null

try {
    $flight = 'Assets/Scripts/Simulation/FlightSimulation.cs'
    $combat = 'Assets/Scripts/Simulation/EnergyBoltSimulation.cs'
    $menu = 'Assets/Scripts/View/FlightMenuView.cs'
    $scene = 'Assets/Scenes/SampleScene.unity'
    $unknown = 'Assets/Scripts/Simulation/NewModule.cs'
    $docs = 'docs/specs/012-tests-by-module.md'
    $baseline = 'fixture baseline'
    $changed = 'fixture change'
    $flightSelection = @('EditMode=FlightControls', 'PlayMode=FlightControls')

    New-Item -ItemType Directory -Path (Join-Path $fixture 'scripts') | Out-Null
    $runner = Join-Path $fixture 'scripts/run-tests.ps1'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'run-tests.ps1') -Destination $runner

    Invoke-FixtureGit init --quiet
    Invoke-FixtureGit config core.autocrlf false
    Set-FixtureFile $flight $baseline
    Set-FixtureFile $menu $baseline
    Invoke-FixtureGit add -- .
    Commit-Fixture baseline

    Assert-Selection 'Clean checkout' @() @(& $runner -Plan)
    Set-FixtureFile $docs $changed
    Assert-Selection 'Docs-only changes' @() @(& $runner -Plan)

    Set-FixtureFile $flight $changed
    Assert-Selection 'Unstaged FlightControls' $flightSelection @(& $runner -Plan)

    Set-FixtureFile $menu $changed
    Invoke-FixtureGit add -- $menu
    Set-FixtureFile $combat $changed
    Assert-Selection 'Unstaged, staged and untracked union' @(
        'EditMode=Combat;FlightControls', 'PlayMode=Combat;FlightControls;Menu'
    ) @(& $runner -Plan)

    Invoke-FixtureGit restore -- $flight
    Assert-Selection 'Staged Menu and untracked Combat union' @(
        'EditMode=Combat', 'PlayMode=Combat;Menu'
    ) @(& $runner -Plan)

    Remove-Item -LiteralPath (Join-Path $fixture $combat)
    Invoke-FixtureGit restore --staged --worktree -- $menu
    Set-FixtureFile $flight $changed
    Invoke-FixtureGit add -- $flight
    Set-FixtureFile $flight $baseline
    Assert-Selection 'Staged change with worktree equal to HEAD' $flightSelection @(& $runner -Plan)

    Invoke-FixtureGit restore --staged --worktree -- $flight
    Invoke-FixtureGit mv -- $flight $combat
    Assert-Selection 'Rename includes old and new paths' @(
        'EditMode=Combat;FlightControls', 'PlayMode=Combat;FlightControls'
    ) @(& $runner -Plan)

    Invoke-FixtureGit restore --staged --worktree -- $flight $combat
    Remove-Item -LiteralPath (Join-Path $fixture $flight)
    Assert-Selection 'Deletion includes old path' $flightSelection @(& $runner -Plan)
    Invoke-FixtureGit restore -- $flight

    Set-FixtureFile $scene $changed
    $broadPlan = @(& $runner -Plan)
    if ($broadPlan.Count -eq 0 -or @($broadPlan | Where-Object { $_.RequiresCI -ne $true }).Count -gt 0) {
        throw 'A shared scene change must produce a plan marked RequiresCI.'
    }
    Remove-Item -LiteralPath (Join-Path $fixture $scene)

    Set-FixtureFile $unknown $changed
    try {
        & $runner -Plan | Out-Null
        throw 'Expected an explicit unmapped Unity path error.'
    } catch {
        if ($_.Exception.Message -notlike "No test rules for: $unknown*") {
            throw
        }
    }
    Remove-Item -LiteralPath (Join-Path $fixture $unknown)

    $baseSha = & git -C $fixture rev-parse HEAD
    if ($LASTEXITCODE -ne 0) {
        throw 'Could not resolve the fixture base commit.'
    }

    Invoke-FixtureGit add -- $docs
    Commit-Fixture docs
    Assert-DotNetPlan 'Committed docs only' $false '' $baseSha

    Set-FixtureFile $menu $changed
    Invoke-FixtureGit add -- $menu
    Commit-Fixture menu
    Assert-DotNetPlan 'Committed docs and Menu' $false '' $baseSha

    Set-FixtureFile $flight $changed
    Invoke-FixtureGit add -- $flight
    Set-FixtureFile $flight 'unstaged fixture change'
    Set-FixtureFile $combat $changed
    Assert-DotNetPlan 'CI ignores staged, unstaged and untracked changes' $false '' $baseSha
    Invoke-FixtureGit restore -- $flight
    Remove-Item -LiteralPath (Join-Path $fixture $combat)

    Commit-Fixture flight
    Assert-DotNetPlan 'Committed FlightControls' $true 'TestCategory=FlightControls' 'HEAD^'

    Invoke-FixtureGit mv -- $flight $combat
    Commit-Fixture rename
    Assert-DotNetPlan 'Committed rename includes old and new paths' $true 'TestCategory=Combat|TestCategory=FlightControls' 'HEAD^'

    foreach ($sharedPath in @(
        $scene
        'Assets/Scripts/Simulation/SimulationMath.cs'
        'DotNet/PowerFantasy.Logic.Tests.csproj'
        '.github/workflows/pull-request-tests.yml'
    )) {
        Set-FixtureFile $sharedPath $changed
        Invoke-FixtureGit add -- $sharedPath
        Commit-Fixture "change $sharedPath"
        Assert-DotNetPlan "Committed $sharedPath" $true '' 'HEAD^'
    }
} finally {
    $resolvedFixture = (Resolve-Path -LiteralPath $fixture).Path
    if ((Split-Path $resolvedFixture -Parent) -ne $tempDirectory.TrimEnd([IO.Path]::DirectorySeparatorChar)) {
        throw "Refusing to delete fixture outside the temp directory: $resolvedFixture."
    }
    Remove-Item -LiteralPath $resolvedFixture -Recurse -Force
}

Write-Host 'Module selection checks passed.'

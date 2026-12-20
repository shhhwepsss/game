#requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][ValidateSet('Build','PublishDev','PublishStable')][string]$Action,
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$')][string]$Version,
    [ValidatePattern('^[a-z0-9][a-z0-9-]*/[a-z0-9][a-z0-9-]*$')][string]$ItchProject,
    [string]$UnityPath,
    [string]$ButlerPath = 'butler',
    [switch]$Approved
)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot

function Read-Git {
    $result = & git -C $project @args
    if ($LASTEXITCODE -ne 0) { throw "Git failed: $($args -join ' ')." }
    $result
}

$branch = Read-Git branch --show-current
$commit = Read-Git rev-parse HEAD
$expected = if ($Action -eq 'PublishStable') { 'stable' } else { 'dev' }
if ($branch -cne $expected) { throw "Check out '$expected' before using $Action." }
if (Read-Git status --porcelain) { throw 'Commit or stash local changes before building or publishing.' }

$release = Join-Path $project "Builds/windows/$Version"
$archive = Join-Path $release "StormRing-$Version-windows.zip"
$manifest = Join-Path $release 'build.json'
$receipt = Join-Path $release 'dev-upload.json'

if ($Action -eq 'Build') {
    if (-not $IsWindows) { throw 'Use this build command on a Windows PC with the pinned Unity Editor.' }
    if (Test-Path -LiteralPath $release) { throw "Build folder already exists. Use a new version: $release" }
    $pinLine = Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -TotalCount 1
    if ($pinLine -notmatch '^m_EditorVersion:\s+(\S+)$') { throw 'Cannot read the Unity editor version.' }
    $pin = $Matches[1]
    if (-not $UnityPath) { $UnityPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$pin/Editor/Unity.exe" }
    if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) { throw "Install Unity $pin or provide -UnityPath." }
    if (Test-Path -LiteralPath (Join-Path $project 'Temp/UnityLockfile')) { throw 'Close this Unity project before building.' }
    if ((Read-Git lfs ls-files) -match '^[0-9a-f]+ - ') {
        throw 'Run git lfs pull to materialize the Unity assets before building.'
    }
    if (-not $PSCmdlet.ShouldProcess("Storm Ring $Version ($commit)", 'Build Windows player locally')) { return }

    $player = Join-Path $release 'player'
    $log = Join-Path $release 'unity.log'
    New-Item -ItemType Directory -Path $player | Out-Null
    $start = [System.Diagnostics.ProcessStartInfo]::new((Resolve-Path -LiteralPath $UnityPath).Path)
    $start.UseShellExecute = $false
    foreach ($arg in @('-batchmode','-quit','-projectPath',$project,'-buildTarget','StandaloneWindows64',
        '-executeMethod','PowerFantasy.Editor.WindowsRelease.Build','-logFile',$log)) {
        $start.ArgumentList.Add($arg)
    }
    $start.Environment['STORM_RING_BUILD_OUTPUT'] = $player
    $start.Environment['STORM_RING_UNITY_VERSION'] = $pin
    $process = [System.Diagnostics.Process]::Start($start)
    try { $process.WaitForExit(); $exit = $process.ExitCode } finally { $process.Dispose() }
    if ($exit -ne 0) { throw "Unity build failed; see $log" }
    foreach ($entry in @('StormRing.exe','UnityPlayer.dll','StormRing_Data')) {
        if (-not (Test-Path -LiteralPath (Join-Path $player $entry))) { throw "Missing $entry; see $log" }
    }
    if ((Read-Git rev-parse HEAD) -ne $commit -or (Read-Git status --porcelain)) {
        throw 'The source checkout changed during the build. Do not publish this output.'
    }
    Get-ChildItem -LiteralPath $player -Directory |
        Where-Object { $_.Name -match 'BackUpThisFolder_ButDontShipItWithYourGame|BurstDebugInformation_DoNotShip' } |
        Remove-Item -Recurse
    [System.IO.Compression.ZipFile]::CreateFromDirectory($player, $archive)
    @{ version = $Version; commit = $commit; sha256 = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash } |
        ConvertTo-Json | Set-Content -LiteralPath $manifest -Encoding utf8
    Write-Output "Built $archive. Test the extracted ZIP before publishing."
    return
}

if (-not $ItchProject) { throw 'Provide -ItchProject with the single itch.io project, in account/project form.' }
if (-not $Approved) { throw 'Use -Approved only after testing this exact build.' }
$build = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
if ($build.version -cne $Version -or $build.sha256 -ne $hash -or $build.commit -notmatch '^[0-9a-f]{40}$') {
    throw 'Build metadata or archive checksum mismatch.'
}
$channel = 'windows-dev'
if ($Action -eq 'PublishDev') {
    if ($build.commit -ne $commit) { throw 'PublishDev requires an artifact from the current dev commit.' }
} else {
    $channel = 'windows-stable'
    $dev = Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json
    if ($dev.project -cne $ItchProject -or $dev.sha256 -ne $hash -or $dev.commit -ne $build.commit) {
        throw 'Stable must promote the exact archive already uploaded to the dev channel for this project.'
    }
    $buildTree = Read-Git rev-parse "$($build.commit)^{tree}"
    $stableTree = Read-Git rev-parse 'HEAD^{tree}'
    if ($stableTree -ne $buildTree) { throw 'Stable source must exactly match the tested dev source.' }
    & git -C $project merge-base --is-ancestor $build.commit HEAD
    if ($LASTEXITCODE -ne 0) { throw 'The tested commit has not been merged into this stable branch.' }
}
$target = "${ItchProject}:$channel"
if (-not $PSCmdlet.ShouldProcess($target, "Upload Storm Ring $Version ($($build.commit))")) { return }
& $ButlerPath push $archive $target --userversion $Version
if ($LASTEXITCODE -ne 0) { throw "Butler upload failed for $target." }
if ($Action -eq 'PublishDev') {
    @{ project = $ItchProject; sha256 = $hash; commit = $build.commit } |
        ConvertTo-Json | Set-Content -LiteralPath $receipt -Encoding utf8
}
& $ButlerPath status $target
if ($LASTEXITCODE -ne 0) { Write-Warning 'Butler reported upload success; check the upload status in the itch.io dashboard.' }

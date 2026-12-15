[CmdletBinding()]
param(
    [ValidateSet('All', 'Init', 'Compile', 'Test', 'Open')]
    [string]$Action = 'All',
    [string]$UnityPath
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$version = ((Get-Content (Join-Path $root 'ProjectSettings/ProjectVersion.txt') -TotalCount 1) -split ': ', 2)[1]
if ($version -notmatch '^6000\.7\.\d+[abfp]\d+$') {
    throw "ProjectVersion.txt must pin a Unity 6.7 editor version. Found: $version"
}
if (-not $UnityPath) {
    $UnityPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Install Unity $version using Unity Hub or supply -UnityPath."
}
$actualVersion = (Get-Item -LiteralPath $UnityPath).VersionInfo.ProductVersion
if ($actualVersion -notmatch ("^" + [regex]::Escape($version) + "(\s|$)")) {
    throw "Expected Unity $version, found $actualVersion."
}
$reports = Join-Path $root ("Artifacts/local/" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $reports -Force | Out-Null
Write-Host "Reports: $reports"

function Invoke-Editor([string[]]$Arguments) {
    # Start-Process quotes file paths for the Windows Editor.
    $process = Start-Process -FilePath $UnityPath -ArgumentList $Arguments -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        throw "Unity exited $($process.ExitCode). See $reports."
    }
}

Push-Location $root
try {
    if ($Action -in @('All', 'Init')) {
        & dotnet restore Dotnet/Tests --locked-mode
        if ($LASTEXITCODE -ne 0) { throw 'dotnet restore failed.' }
    }
    if ($Action -in @('All', 'Init', 'Compile')) {
        Invoke-Editor @('-batchmode', '-nographics', '-quit', '-projectPath', "`"$root`"", '-logFile', "`"$reports/compile.log`"")
    }
    if ($Action -in @('All', 'Test')) {
        & dotnet test Dotnet/Tests -c Release --logger 'trx;LogFileName=tests.trx' --results-directory "$reports"
        if ($LASTEXITCODE -ne 0) { throw 'C# tests failed.' }
        foreach ($mode in @('EditMode', 'PlayMode')) {
            $result = Join-Path $reports "$mode.xml"
            Invoke-Editor @('-batchmode', '-nographics', '-projectPath', "`"$root`"", '-runTests', '-testPlatform', $mode, '-testResults', "`"$result`"", '-logFile', "`"$reports/$mode.log`"")
            [xml]$report = Get-Content -LiteralPath $result -Raw
            if ($report.'test-run'.result -ne 'Passed' -or [int]$report.'test-run'.passed -lt 1) {
                throw "Unity $mode reported no passing suite. See $result."
            }
        }
    }
    if ($Action -in @('All', 'Open')) {
        Start-Process -FilePath $UnityPath -ArgumentList @('-projectPath', "`"$root`"", '-logFile', "`"$reports/editor.log`"")
    }
}
finally {
    Pop-Location
}

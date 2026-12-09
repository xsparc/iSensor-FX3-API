param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug',
    [string]$MSBuildPath
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
if (-not $MSBuildPath) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $MSBuildPath = & $vswhere -latest -prerelease -products '*' -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
}
if (-not $MSBuildPath -or -not (Test-Path -LiteralPath $MSBuildPath -PathType Leaf)) {
    throw 'Visual Studio MSBuild with managed desktop build tools is required.'
}
$resourceFiles = Get-ChildItem -LiteralPath (Join-Path $repository 'Resources') -File
$before = @{}
foreach ($file in $resourceFiles) { $before[$file.Name] = (Get-FileHash -LiteralPath $file.FullName).Hash }
$metadata = Join-Path $repository 'bin'
New-Item -ItemType Directory -Force -Path $metadata | Out-Null
$commit = (& git -C $repository rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $commit -notmatch '^[0-9a-f]{40}$') { throw 'A source commit is required.' }
$epoch = & git -C $repository show -s --format=%ct HEAD
if ($LASTEXITCODE -ne 0 -or $epoch -notmatch '^\d+$') { throw 'A source timestamp is required.' }
$date = [DateTimeOffset]::FromUnixTimeSeconds([long]$epoch).UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ssZ')
# Fixed public provenance never reads a credential-bearing or local Git remote.
@{ BuildDate=$date; CurrentCommit=$commit; CurrentBranch='source-build'; CurrentURL='https://github.com/xsparc/iSensor-FX3-API' }.GetEnumerator() | ForEach-Object {
    Set-Content -LiteralPath (Join-Path $metadata ($_.Key + '.txt')) -Value $_.Value -Encoding ascii
}
$output = Join-Path $repository ('artifacts/' + $Configuration)
$project = Join-Path $repository 'tests/HostTests/HostTests.csproj'
# Disable legacy events that copy generated DLLs or firmware into Resources.
& $MSBuildPath $project /restore /nologo /verbosity:minimal "/p:Configuration=$Configuration" /p:RestoreLockedMode=true /p:PreBuildEvent= /p:PostBuildEvent= "/p:OutputPath=$output/"
if ($LASTEXITCODE -ne 0) { throw 'Source build failed.' }
& (Join-Path $output 'FX3Api.HostTests.exe')
if ($LASTEXITCODE -ne 0) { throw 'Host regression tests failed.' }
foreach ($file in $resourceFiles) {
    if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne $before[$file.Name]) {
        throw ('Bundled resource changed during verification: ' + $file.Name)
    }
}
Write-Output 'Source build, host regressions and bundled-resource preservation passed.'

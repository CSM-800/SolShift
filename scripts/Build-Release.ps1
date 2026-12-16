$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$project = Join-Path $root 'src/SolShift/SolShift.csproj'
$checks = Join-Path $root 'tests/SolShift.Checks/SolShift.Checks.csproj'
$metadata = [xml](Get-Content -LiteralPath $project -Raw)
$version = [string]$metadata.Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+(\.\d+)?$') { throw 'Ungueltige Projektversion.' }
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -cne "v$version") {
    throw "Tag $env:GITHUB_REF_NAME passt nicht zur Projektversion $version."
}

$staging = Join-Path $artifacts ([Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Force -Path $staging

function Build-Project($projectPath, $outputPath) {
    & msbuild $projectPath -nologo -restore -t:Build -p:Configuration=Release "-p:OutDir=$outputPath"
    if ($LASTEXITCODE -ne 0) { throw "MSBuild fuer $projectPath fehlgeschlagen ($LASTEXITCODE)." }
}

try {
    $checkOutput = Join-Path $staging 'checks'
    Build-Project $checks $checkOutput
    & (Join-Path $checkOutput 'SolShift.Checks.exe')
    if ($LASTEXITCODE -ne 0) { throw "Logiktests fehlgeschlagen ($LASTEXITCODE)." }

    $appOutput = Join-Path $staging 'app'
    Build-Project $project $appOutput
    $exe = Join-Path $appOutput 'SolShift.exe'
    if (!(Test-Path -LiteralPath $exe -PathType Leaf)) {
        throw 'SolShift.exe fehlt.'
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $name = "SolShift-$version-net481-win-x64.zip"
    $stagedZip = Join-Path $staging $name
    Compress-Archive -LiteralPath $exe -DestinationPath $stagedZip -CompressionLevel Optimal
    $entries = [IO.Compression.ZipFile]::OpenRead($stagedZip)
    try {
        if ($entries.Entries.Count -ne 1 -or $entries.Entries[0].FullName -cne 'SolShift.exe') {
            throw 'Das Release-ZIP muss genau eine Datei namens SolShift.exe enthalten.'
        }
        $sizes = $entries.Entries | Measure-Object Length -Sum
    }
    finally { $entries.Dispose() }

    $zip = Join-Path $artifacts $name
    Move-Item -LiteralPath $stagedZip -Destination $zip -Force
    $summary = @(
        '## SolShift Release-Build'
        ''
        '| ZIP | ZIP (Bytes) | Entpackt (Bytes) | Dateien |'
        '| --- | ---: | ---: | ---: |'
        "| $name | $((Get-Item -LiteralPath $zip).Length) | $($sizes.Sum) | $($sizes.Count) |"
    )
    $summary | Write-Output
    if ($env:GITHUB_STEP_SUMMARY) { $summary | Out-File -Append -Encoding utf8 $env:GITHUB_STEP_SUMMARY }
    if ($env:GITHUB_OUTPUT) {
        "zip-name=$name", "version=$version" | Out-File -Append -Encoding utf8 $env:GITHUB_OUTPUT
    }
}
finally {
    $artifactRoot = (Resolve-Path -LiteralPath $artifacts).Path
    $stagingPath = (Resolve-Path -LiteralPath $staging).Path
    if ((Split-Path -Parent $stagingPath) -eq $artifactRoot) {
        Remove-Item -LiteralPath $stagingPath -Recurse -Force
    }
}

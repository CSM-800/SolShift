$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$project = Join-Path $root 'src/SolShift/SolShift.csproj'
$checks = Join-Path $root 'tests/SolShift.Checks/SolShift.Checks.csproj'
$staging = Join-Path $artifacts ([Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Force -Path $staging

function Invoke-DotNet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $args fehlgeschlagen ($LASTEXITCODE)." }
}

Push-Location $root
try {
    Invoke-DotNet run --project $checks -c Release -f net481
    Invoke-DotNet run --project $checks -c Release -f net10.0

    $net481 = Join-Path $staging 'SolShift-net481-win-x64'
    $net10 = Join-Path $staging 'SolShift-net10-win-x64-self-contained'
    Invoke-DotNet publish $project -c Release -f net481 '-p:TargetFrameworks=net481' -o $net481
    Invoke-DotNet publish $project -c Release -f net10.0-windows '-p:TargetFrameworks=net10.0-windows' -r win-x64 --self-contained true -o $net10

    foreach ($file in 'coreclr.dll', 'hostfxr.dll', 'hostpolicy.dll', 'System.Windows.Forms.dll') {
        if (!(Test-Path -LiteralPath (Join-Path $net10 $file) -PathType Leaf)) { throw "$file fehlt." }
    }
    $runtime = Get-Content -Raw -LiteralPath (Join-Path $net10 'SolShift.runtimeconfig.json') | ConvertFrom-Json
    if ('Microsoft.WindowsDesktop.App' -notin $runtime.runtimeOptions.includedFrameworks.name) {
        throw 'Die Windows-Desktop-Laufzeit fehlt in der Self-contained-Konfiguration.'
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $summary = @(
        '## SolShift Release-Builds'
        ''
        '| Download | ZIP (Bytes) | Entpackt (Bytes) | Dateien |'
        '| --- | ---: | ---: | ---: |'
    )
    foreach ($folder in $net481, $net10) {
        if (!(Test-Path -LiteralPath (Join-Path $folder 'SolShift.exe') -PathType Leaf)) {
            throw "SolShift.exe fehlt in $folder."
        }
        $name = (Split-Path -Leaf $folder) + '.zip'
        $temporaryZip = Join-Path $staging $name
        [IO.Compression.ZipFile]::CreateFromDirectory($folder, $temporaryZip,
            [IO.Compression.CompressionLevel]::Optimal, $false)
        $zip = Join-Path $artifacts $name
        Move-Item -LiteralPath $temporaryZip -Destination $zip -Force
        $entries = [IO.Compression.ZipFile]::OpenRead($zip)
        try {
            if (!$entries.GetEntry('SolShift.exe')) { throw "SolShift.exe fehlt in $name." }
            $files = $entries.Entries | Where-Object Name
            $sizes = $files | Measure-Object -Property Length -Sum
            $summary += "| $name | $((Get-Item -LiteralPath $zip).Length) | $($sizes.Sum) | $($sizes.Count) |"
        }
        finally { $entries.Dispose() }
    }
    $summary | Write-Output
    if ($env:GITHUB_STEP_SUMMARY) { $summary | Out-File -Append -Encoding utf8 $env:GITHUB_STEP_SUMMARY }
}
finally {
    Pop-Location
    # The GUID staging directory was created under artifacts for this invocation.
    $artifactRoot = (Resolve-Path -LiteralPath $artifacts).Path
    $stagingPath = (Resolve-Path -LiteralPath $staging).Path
    if ((Split-Path -Parent $stagingPath) -eq $artifactRoot) {
        Remove-Item -LiteralPath $stagingPath -Recurse -Force
    }
}

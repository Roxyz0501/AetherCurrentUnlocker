param(
    [ValidateSet('Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$pluginRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $pluginRoot 'AetherCurrentUnlocker\AetherCurrentUnlocker.csproj'
$outputDirectory = Join-Path $pluginRoot 'AetherCurrentUnlocker\bin\Release\AetherCurrentUnlocker'
$latestZip = Join-Path $outputDirectory 'latest.zip'
$artifactDirectory = Join-Path $pluginRoot 'artifacts'

& (Join-Path $PSScriptRoot 'Test-Localization.ps1')
if ($LASTEXITCODE -ne 0) {
    throw "Localization checks failed with exit code $LASTEXITCODE."
}

[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$version = [string]$projectXml.Project.PropertyGroup.Version
$assemblyName = [string]$projectXml.Project.PropertyGroup.AssemblyName
if ([string]::IsNullOrWhiteSpace($version) -or [string]::IsNullOrWhiteSpace($assemblyName)) {
    throw 'Version or AssemblyName is missing from the project file.'
}

dotnet restore $project --locked-mode
if ($LASTEXITCODE -ne 0) {
    throw "dotnet restore --locked-mode failed with exit code $LASTEXITCODE."
}

dotnet build $project -c $Configuration --no-restore
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE."
}
if (-not (Test-Path -LiteralPath $latestZip -PathType Leaf)) {
    throw "Dalamud package was not generated: $latestZip"
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($latestZip)
try {
    $expected = @("$assemblyName.deps.json", "$assemblyName.dll", "$assemblyName.json")
    $actual = @($archive.Entries | Where-Object { -not $_.FullName.EndsWith('/') } | ForEach-Object FullName | Sort-Object)
    $difference = Compare-Object ($expected | Sort-Object) $actual
    if ($difference) {
        $entries = $actual -join ', '
        throw "Unexpected Release ZIP contents: $entries"
    }
    $reader = [IO.StreamReader]::new($archive.GetEntry("$assemblyName.json").Open())
    try { $packaged = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
    $source = Get-Content -LiteralPath (Join-Path $pluginRoot "$assemblyName\$assemblyName.json") -Raw -Encoding utf8 | ConvertFrom-Json
    $metadata = Get-Content -LiteralPath (Join-Path $pluginRoot 'distribution\plugin-metadata.template.json') -Raw -Encoding utf8 | ConvertFrom-Json
    foreach ($key in @('InternalName', 'Name', 'Author', 'DalamudApiLevel', 'Punchline', 'Description', 'RepoUrl', 'IconUrl')) {
        if (-not $source.$key -or $source.$key -cne $packaged.$key -or $source.$key -cne $metadata.$key) {
            throw "Release manifest mismatch: $key"
        }
    }
    $url = "$($source.RepoUrl)/releases/download/v$version/$assemblyName-$version.zip"
    if ($source.InternalName -cne $assemblyName -or $packaged.AssemblyVersion -cne $version -or
        $metadata.AssemblyVersion -cne $version -or $metadata.DownloadLinkInstall -cne $url -or $metadata.DownloadLinkUpdate -cne $url) {
        throw 'Release identity, version or download URLs do not match the project.'
    }
    Write-Output "Verified source, packaged manifest and distribution metadata for $assemblyName $version."
} finally {
    $archive.Dispose()
}

New-Item -ItemType Directory -Force -Path $artifactDirectory | Out-Null
$artifact = Join-Path $artifactDirectory "$assemblyName-$version.zip"
Copy-Item -LiteralPath $latestZip -Destination $artifact -Force
$hash = Get-FileHash -LiteralPath $artifact -Algorithm SHA256
Write-Output "Artifact: $artifact"
Write-Output "SHA256: $($hash.Hash)"

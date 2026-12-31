$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$catalogPath = Join-Path $root 'AetherCurrentUnlocker\LocalizationCatalog.cs'
$catalog = Get-Content -LiteralPath $catalogPath -Raw
$sources = Get-ChildItem (Join-Path $root 'AetherCurrentUnlocker') -Recurse -Filter '*.cs' |
    Where-Object FullName -ne $catalogPath |
    ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw }
$source = $sources -join "`n"

$staticKeys = [regex]::Matches($source, 'L\.T\(\s*"((?:\\.|[^"\\])*)"', 'Singleline') |
    ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
$missingStatic = @($staticKeys | Where-Object { $catalog -notmatch [regex]::Escape('A("' + $_ + '"') })
if ($missingStatic.Count -gt 0) { throw "Missing static translations: $($missingStatic -join ', ')" }

$formatKeys = [regex]::Matches($source, 'L\.F\("([^"]+)"') |
    ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
$missingFormats = @($formatKeys | Where-Object { $catalog -notmatch [regex]::Escape('A("' + $_ + '"') })
if ($missingFormats.Count -gt 0) { throw "Missing format translations: $($missingFormats -join ', ')" }

if ([regex]::IsMatch($source, 'L\.T\(\$')) { throw 'Interpolated L.T call remains; use a shared L.F format key.' }
$languageSource = Get-Content -LiteralPath (Join-Path $root 'AetherCurrentUnlocker\Localization.cs') -Raw
foreach ($sample in @('日本語', 'Français', '한국어', '简体中文', '繁體中文')) {
    if (-not ($catalog + $languageSource).Contains($sample)) { throw "Required glyph sample is missing: $sample" }
}

$sharedTabs = Join-Path $root 'AetherCurrentUnlocker\Windows\StandardPluginTabs.cs'
foreach ($file in @('StandardPluginTabs.cs', 'StandardPluginCommands.cs', 'StandardPluginInfo.cs')) {
    $canonical = Join-Path $root "..\templates\Dalamud\$file"
    if (Test-Path -LiteralPath $canonical) {
        $pluginHash = (Get-FileHash -LiteralPath (Join-Path $root "AetherCurrentUnlocker\Windows\$file")).Hash
        if ($pluginHash -ne (Get-FileHash -LiteralPath $canonical).Hash) { throw "$file differs from the canonical workspace template." }
    }
}
$windowSource = Get-Content -LiteralPath (Join-Path $root 'AetherCurrentUnlocker\Windows\MainWindow.cs') -Raw
foreach ($required in @('StandardPluginTabs.DrawStandardTrailingTabs', 'StandardPluginTabs.DrawLanguageSelector', 'StandardPluginTabs.DrawSupportContent',
        'StandardPluginCommands.Title(L.Code)', 'commandsTab.Draw(L.Code)', 'dependencyInfo.Draw(pluginInterface, L.Code)')) {
    if (-not $windowSource.Contains($required)) { throw "Required shared-tab integration is missing: $required" }
}
$sharedTabsSource = Get-Content -LiteralPath $sharedTabs -Raw
$position = -1
foreach ($id in @('{settingsLabel}###{settingsStableId}', '{commandsLabel}###PluginCommandReference',
        '{infoLabel}###DependencyInfo', '{languageSettingsLabel}###LanguageSettings', '{supportLabel}###Support')) {
    $next = $sharedTabsSource.IndexOf($id, [StringComparison]::Ordinal)
    if ($next -le $position) { throw "Missing or out-of-order shared tab: $id" }
    $position = $next
}

dotnet run --project (Join-Path $root 'AetherCurrentUnlocker.LocalizationTests\AetherCurrentUnlocker.LocalizationTests.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw "Localization test executable failed with exit code $LASTEXITCODE." }
Write-Output "Static coverage passed: $($staticKeys.Count) literals and $($formatKeys.Count) format keys."

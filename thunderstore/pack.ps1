# Builds, tests and creates dist/ChestQuota-<version>.zip, ready for Thunderstore. It does not upload anything.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\ChestQuota'

# The version is written in three places: they must match.
$version = (Get-Content "$PSScriptRoot\manifest.json" -Raw | ConvertFrom-Json).version_number
$projectVersion = ([xml](Get-Content "$project\ChestQuota.csproj" -Raw)).SelectSingleNode('//Version').InnerText
$plugin = Get-Content "$project\ChestQuotaPlugin.cs" -Raw
$pluginVersion = [regex]::Match($plugin, 'BepInPlugin\([^)]*"([\d.]+)"\)').Groups[1].Value
if ($version -ne $projectVersion -or $version -ne $pluginVersion) {
    throw "Versions differ: manifest $version, csproj $projectVersion, plugin $pluginVersion"
}

dotnet build "$root\ChestQuota.sln" -c Release
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
dotnet test "$root\ChestQuota.sln" -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$zip = Join-Path $dist "ChestQuota-$version.zip"
$files = @(
    "$PSScriptRoot\manifest.json", "$PSScriptRoot\icon.png", "$PSScriptRoot\README.md",
    "$PSScriptRoot\CHANGELOG.md", "$root\LICENSE", "$project\bin\Release\netstandard2.1\ChestQuota.dll"
)
Compress-Archive -Path $files -DestinationPath $zip -Force
Write-Host "Created $zip"

# Increment app version script for VincoMobileApp

$projectFile = "VincoMobileApp.csproj"
$versionFile = "version.json"

if (-not (Test-Path $projectFile)) {
    Write-Error "Project file not found: $projectFile"
    exit 1
}

# 1. Read Current Versions
Write-Host "Reading current version from $projectFile..."
[xml]$xml = Get-Content $projectFile

$displayVersion = $xml.Project.PropertyGroup.ApplicationDisplayVersion
$internalVersion = $xml.Project.PropertyGroup.ApplicationVersion

Write-Host "Current Display Version: $displayVersion"
Write-Host "Current Internal Version: $internalVersion"

# 2. Increment Versions
# Increment internal version (integer)
$newInternalVersion = [int]$internalVersion + 1

# Increment display version (1.1 -> 1.2)
$versionParts = $displayVersion.Split('.')
if ($versionParts.Length -ge 2) {
    $patch = [int]$versionParts[-1] + 1
    $versionParts[-1] = $patch.ToString()
    $newDisplayVersion = [string]::Join(".", $versionParts)
} else {
    $newDisplayVersion = $displayVersion + ".1"
}

Write-Host "New Display Version: $newDisplayVersion"
Write-Host "New Internal Version: $newInternalVersion"

# 3. Update Project File
$content = Get-Content $projectFile -Raw
$content = $content -replace "<ApplicationDisplayVersion>.*?</ApplicationDisplayVersion>", "<ApplicationDisplayVersion>$newDisplayVersion</ApplicationDisplayVersion>"
$content = $content -replace "<ApplicationVersion>.*?</ApplicationVersion>", "<ApplicationVersion>$newInternalVersion</ApplicationVersion>"
Set-Content $projectFile $content

# 4. Update local version.json
$jsonContent = @"
{
  "Version": "$newDisplayVersion",
  "DownloadUrl": "http://richmondaddo-001-site1.smarterasp.net/vincoconstruction/apk/com.companyname.vincomobileapp.apk",
  "ReleaseNotes": "Auto-incremented build. New features and fixes included.",
  "MandatoryUpdate": false
}
"@
Set-Content $versionFile $jsonContent

Write-Host "Success! version.json and .csproj updated."
Write-Host "Ready to publish. Run: dotnet publish -c Release -f net9.0-android -p:AndroidPackageFormat=apk"

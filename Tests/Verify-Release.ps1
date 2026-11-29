$ErrorActionPreference = 'Stop'

$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$aboutPath = Join-Path $projectRoot 'About\About.xml'
$loadFoldersPath = Join-Path $projectRoot 'LoadFolders.xml'
$assemblyPath = Join-Path $projectRoot '1.7\Assemblies\Dreadarm.SimpleSidearms.dll'
$sourcePath = Join-Path $projectRoot 'Source\Dreadarm.SimpleSidearms.Utilities\SidearmEligibility.cs'

[xml]$about = Get-Content -Raw -LiteralPath $aboutPath
[xml]$loadFolders = Get-Content -Raw -LiteralPath $loadFoldersPath

if ($about.ModMetaData.packageId -ne 'worldleader.simplesidearmsreworked') {
    throw 'Unexpected packageId.'
}
if (@($about.ModMetaData.supportedVersions.li) -notcontains '1.7') {
    throw 'RimWorld 1.7 is not declared as supported.'
}
if (@($about.ModMetaData.supportedVersions.li).Count -ne 1) {
    throw 'This release must declare RimWorld 1.7 only.'
}
if ($null -eq $loadFolders.loadFolders.'v1.7') {
    throw 'LoadFolders.xml has no RimWorld 1.7 entry.'
}
if (Test-Path -LiteralPath (Join-Path $projectRoot 'About\PublishedFileId.txt')) {
    throw 'A copied Workshop PublishedFileId.txt must not be present.'
}
if (-not (Test-Path -LiteralPath $assemblyPath -PathType Leaf)) {
    throw 'Release assembly is missing.'
}

$source = Get-Content -Raw -LiteralPath $sourcePath
if ($source -notmatch 'CanTakeFromMap\(pawn, weapon, exemptSingleLimit: true\)') {
    throw 'Remembered sidearms do not receive the retrieval exemption.'
}
if ($source -match 'CanTakeFromMap\(pawn, weapon, memory\.IsPrimaryChoice\(pair\)\)') {
    throw 'The upstream primary-only retrieval condition is still present.'
}

$version = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($assemblyPath)
if ($version.FileVersion -ne '1.6.1.0') {
    throw "Unexpected assembly file version: $($version.FileVersion)"
}

Write-Output 'Release verification passed.'

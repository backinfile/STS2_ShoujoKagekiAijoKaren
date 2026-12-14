#requires -Version 7.0
param(
    [Parameter(Mandatory)][ValidateSet('public', 'public-beta')][string]$WorkshopBranch,
    [Parameter(Mandatory)][string]$PreviewImage,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$CorePackage = $env:SHOUJO_CORE_PACKAGE,
    [string]$ModDirectory,
    [ValidatePattern('^[1-9][0-9]*$')][string]$WorkshopId,
    [string]$ChangeNote
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'core-package.ps1')
$root = Join-Path $PSScriptRoot '..'
$modId = 'ShoujoKagekiAijoKaren'
if (-not $ModDirectory) {
    $kind = if ($WorkshopBranch -eq 'public') { 'workshop-public' } else { 'manifest-loading' }
    $ModDirectory = Join-Path $root "artifacts/$kind/$modId"
}
$manifest = Get-Content -LiteralPath (Join-Path $ModDirectory "$modId.json") -Raw -Encoding UTF8 | ConvertFrom-Json
$core = Get-CorePackage $CorePackage ($manifest.dependencies | Where-Object id -eq 'ShoujoKagekiCore').min_version
$config = Get-Content -LiteralPath (Join-Path $root 'workshop.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
if (-not $WorkshopId) {
    $config.title = $manifest.name
    $config.description = $manifest.description
}
if ($ChangeNote) { $config.changeNote = $ChangeNote }
$argsForSdk = @{
    CorePackage=$core.Root; RoleDirectory=$ModDirectory; ModId=$modId; WorkshopBranch=$WorkshopBranch
    OutputDirectory=$OutputDirectory; PreviewImage=$PreviewImage; WorkshopConfig=$config
}
if ($WorkshopId) { $argsForSdk.WorkshopId = $WorkshopId }
& (Join-Path $core.SdkPath 'prepare-role-workshop.ps1') @argsForSdk

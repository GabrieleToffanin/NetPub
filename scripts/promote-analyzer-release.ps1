#!/usr/bin/env pwsh

<#
.SYNOPSIS
    Promotes the analyzer rules tracked in AnalyzerReleases.Unshipped.md to
    AnalyzerReleases.Shipped.md.

.DESCRIPTION
    The release tracking analyzers require every diagnostic id to be listed either as unshipped
    or under a shipped release. Run this script as part of the release commit, right before
    tagging: it moves the pending rules under a new "## Release <version>" heading and empties
    the unshipped file.

.PARAMETER Version
    The release the pending rules belong to, for example "1.0". Analyzer releases are tracked
    with a major.minor heading.

.EXAMPLE
    ./scripts/promote-analyzer-release.ps1 -Version 1.0
#>

[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)]
    [string] $Version
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$generatorDirectory = Join-Path $PSScriptRoot '..' 'src' 'NetPub.SourceGenerators'
$shippedPath = Join-Path $generatorDirectory 'AnalyzerReleases.Shipped.md'
$unshippedPath = Join-Path $generatorDirectory 'AnalyzerReleases.Unshipped.md'

foreach ($path in @($shippedPath, $unshippedPath)) {
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Analyzer release file not found: $path"
    }
}

# Everything that is not a leading ';' comment is the payload to promote.
$unshippedLines = @(Get-Content -LiteralPath $unshippedPath)
$header = @($unshippedLines | Where-Object { $_.StartsWith(';') })
$payload = @($unshippedLines | Where-Object { -not $_.StartsWith(';') })

if (@($payload | Where-Object { $_.Trim().Length -gt 0 }).Count -eq 0) {
    Write-Host 'AnalyzerReleases.Unshipped.md has no pending rules: nothing to promote.'
    return
}

$releaseHeading = "## Release $Version"
$shippedContent = (Get-Content -LiteralPath $shippedPath -Raw).TrimEnd()
if ($shippedContent -match [regex]::Escape($releaseHeading)) {
    throw "Release '$Version' is already present in AnalyzerReleases.Shipped.md."
}

$promoted = $payload
while ($promoted.Count -gt 0 -and $promoted[0].Trim().Length -eq 0) {
    $promoted = @($promoted | Select-Object -Skip 1)
}

while ($promoted.Count -gt 0 -and $promoted[-1].Trim().Length -eq 0) {
    $promoted = @($promoted | Select-Object -First ($promoted.Count - 1))
}

$newShipped = @($shippedContent, '', $releaseHeading, '') + $promoted
$newUnshipped = $header + @('')

if ($PSCmdlet.ShouldProcess($shippedPath, "Promote the pending rules to release $Version")) {
    Set-Content -LiteralPath $shippedPath -Value $newShipped
    Set-Content -LiteralPath $unshippedPath -Value $newUnshipped

    Write-Host "Promoted the pending analyzer rules to release $Version."
}

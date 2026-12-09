<#
.SYNOPSIS
    Runs all checks: format, build (typecheck), unit/integration tests and E2E tests.
.DESCRIPTION
    Prints only failing output and a summary. Exits with 1 if any step fails.
    Unit and integration tests exclude the categories Audio and Live.
    The build covers the app; MSBuild rebuilds it only when files under src/ changed.
.PARAMETER Filter
    Runs only unit/integration tests whose fully qualified name contains this text.
.PARAMETER E2EFilter
    Runs only E2E tests whose fully qualified name contains this text.
.PARAMETER SkipE2E
    Skips the E2E tests.
.EXAMPLE
    powershell -File scripts/check.ps1 -E2EFilter MainWindowTests
.NOTES
    Author: Stefan <stefan.wendrich@gmail.com>
    Version: 1.0.0
#>
#Requires -Version 5.1
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidUsingWriteHost', '', Justification = 'Console report for the developer.')]
[CmdletBinding()]
param(
    [string]$Filter,
    [string]$E2EFilter,
    [switch]$SkipE2E
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$root = Split-Path -Path $PSScriptRoot -Parent
$results = New-Object System.Collections.Generic.List[object]

function Invoke-Step {
    param(
        [Parameter(Mandatory)][string]$Name,
        [Parameter(Mandatory)][string[]]$Arguments
    )
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    # Native stderr must not turn into terminating errors under 'Stop' (Windows PowerShell 5.1).
    $ErrorActionPreference = 'Continue'
    $output = & dotnet @Arguments 2>&1 | ForEach-Object { "$_" } | Out-String
    $exitCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    $passed = $exitCode -eq 0
    if (-not $passed) {
        Write-Host "---- $Name failed (exit code $exitCode) ----" -ForegroundColor Red
        Write-Host $output
    }
    $results.Add([pscustomobject]@{ Step = $Name; Result = $(if ($passed) { 'OK' } else { 'FAILED' }); Seconds = [int]$watch.Elapsed.TotalSeconds })
    return $passed
}

function Get-TestFilter {
    param([string[]]$Conditions)
    $parts = @($Conditions | Where-Object { $_ })
    if ($parts.Count -eq 0) { return @() }
    return @('--filter', ($parts -join '&'))
}

Push-Location -Path $root
try {
    Invoke-Step -Name 'Lint (dotnet format)' -Arguments @('format', '--verify-no-changes') | Out-Null
    $built = Invoke-Step -Name 'Typecheck (dotnet build)' -Arguments @('build', '-warnaserror', '-nologo', '-v', 'q')

    if ($built) {
        $unitArguments = @(Get-TestFilter -Conditions @('TestCategory!=Audio', 'TestCategory!=Live', $(if ($Filter) { "FullyQualifiedName~$Filter" })))
        Invoke-Step -Name 'Unit/Integration' -Arguments (@('test', '--project', 'tests/MeetingAssist.Tests', '--no-build', '--no-progress') + $unitArguments) | Out-Null

        if (-not $SkipE2E) {
            $e2eArguments = @(Get-TestFilter -Conditions @($(if ($E2EFilter) { "FullyQualifiedName~$E2EFilter" })))
            Invoke-Step -Name 'E2E' -Arguments (@('test', '--project', 'tests/MeetingAssist.UITests', '--no-build', '--no-progress') + $e2eArguments) | Out-Null
        }
    }
} finally {
    Pop-Location
}

$results | Format-Table -AutoSize | Out-String | Write-Host
if (@($results | Where-Object { $_.Result -ne 'OK' }).Count -gt 0) {
    exit 1
}

<#
.SYNOPSIS
    Removes leftovers of test runs.
.DESCRIPTION
    Stops app instances still running from test profiles (PID file app.pid written by AppDriver)
    and deletes the test profile folders %TEMP%\MeetingAssist.Test.*.
    Only processes named MeetingAssist.App are stopped, so a reused PID never hits another program.
.EXAMPLE
    powershell -File scripts/clean-test.ps1 -WhatIf
.NOTES
    Author: Stefan <stefan.wendrich@gmail.com>
    Version: 1.0.0
    Runs without -Execute: the folders are temporary test data only and the project documents this call as the cleanup.
#>
#Requires -Version 5.1
[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'Medium')]
param()

$ErrorActionPreference = 'Stop'

foreach ($profileFolder in @(Get-ChildItem -Path $env:TEMP -Directory -Filter 'MeetingAssist.Test.*')) {
    $pidFile = Join-Path -Path $profileFolder.FullName -ChildPath 'app.pid'
    if (Test-Path -Path $pidFile) {
        $process = Get-Process -Id ([int](Get-Content -Path $pidFile -Raw)) -ErrorAction SilentlyContinue
        if ($process -and $process.ProcessName -eq 'MeetingAssist.App' -and $PSCmdlet.ShouldProcess("PID $($process.Id)", 'Stop test app')) {
            Stop-Process -Id $process.Id -Force
            $process.WaitForExit(10000) | Out-Null
        }
    }
    if ($PSCmdlet.ShouldProcess($profileFolder.FullName, 'Remove test profile')) {
        Remove-Item -Path $profileFolder.FullName -Recurse -Force
    }
}

<#
.SYNOPSIS
    Builds the Store package (x64, Release) into artifacts/.
.DESCRIPTION
    Sets version and identity in Package.appxmanifest for the build and restores the file afterwards.
    Without -SelfSigned the result is an unsigned .msixupload for the Store, which signs it itself.
    With -SelfSigned a .msix signed with a test certificate and the certificate (.cer) are created
    for local acceptance; installing them needs administrator rights.
.PARAMETER Version
    Version X.Y.Z; the package version becomes X.Y.Z.0.
.PARAMETER IdentityName
    Identity name from the Partner Center. Defaults to the value in the manifest.
.PARAMETER Publisher
    Publisher (CN=...) from the Partner Center. Defaults to the value in the manifest.
.PARAMETER PublisherDisplayName
    Publisher display name from the Partner Center. Defaults to the value in the manifest.
.PARAMETER SelfSigned
    Also creates a test-signed .msix and its certificate.
.EXAMPLE
    powershell -File scripts/build-msix.ps1 -Version 1.0.0
.NOTES
    Author: Stefan <stefan.wendrich@gmail.com>
    Version: 1.0.0
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$IdentityName,
    [string]$Publisher,
    [string]$PublisherDisplayName,
    [switch]$SelfSigned
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Path $PSScriptRoot -Parent
$project = Join-Path -Path $root -ChildPath 'src\MeetingNotes.App\MeetingNotes.App.csproj'
$manifestPath = Join-Path -Path $root -ChildPath 'src\MeetingNotes.App\Package.appxmanifest'
$artifacts = Join-Path -Path $root -ChildPath 'artifacts'
$certificateSubject = 'CN=MeetingNotes Test'

function Invoke-Native {
    param([Parameter(Mandatory)][string]$Command, [string[]]$Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Command failed with exit code $LASTEXITCODE."
    }
}

function Find-SdkTool {
    param([Parameter(Mandatory)][string]$Name)
    $packages = Join-Path -Path $env:USERPROFILE -ChildPath '.nuget\packages\microsoft.windows.sdk.buildtools'
    $tool = Get-ChildItem -Path $packages -Recurse -Filter $Name -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -like '*\x64\*' } | Sort-Object -Property FullName -Descending | Select-Object -First 1
    if (-not $tool) { throw "$Name not found; run dotnet restore first." }
    return $tool.FullName
}

if (Test-Path -Path $artifacts) { Remove-Item -Path $artifacts -Recurse -Force }
New-Item -Path $artifacts -ItemType Directory | Out-Null

if ($SelfSigned) {
    $Publisher = $certificateSubject
    $certificate = New-SelfSignedCertificate -Type Custom -Subject $certificateSubject -KeyUsage DigitalSignature `
        -FriendlyName 'MeetingNotes Test' -CertStoreLocation 'Cert:\CurrentUser\My' `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
    Export-Certificate -Cert $certificate -FilePath (Join-Path -Path $artifacts -ChildPath 'MeetingNotes-Test.cer') | Out-Null
}

$original = [System.IO.File]::ReadAllBytes($manifestPath)
try {
    $manifest = New-Object System.Xml.XmlDocument
    $manifest.PreserveWhitespace = $true
    $manifest.Load($manifestPath)
    $identity = $manifest.DocumentElement.Identity
    $identity.SetAttribute('Version', "$Version.0")
    if ($IdentityName) { $identity.SetAttribute('Name', $IdentityName) }
    if ($Publisher) { $identity.SetAttribute('Publisher', $Publisher) }
    if ($PublisherDisplayName) { $manifest.DocumentElement.Properties.PublisherDisplayName = $PublisherDisplayName }
    $manifest.Save($manifestPath)

    $output = Join-Path -Path $artifacts -ChildPath 'build'
    # A trailing backslash would escape the closing quote of the argument, so MSBuild gets forward slashes.
    $packageDirectory = $output.Replace([string][char]92, '/') + '/'
    $buildArguments = @('build', $project, '-c', 'Release', '-p:Platform=x64', '-p:WindowsPackageType=MSIX',
        '-p:GenerateAppxPackageOnBuild=true', "-p:AppxPackageDir=$packageDirectory", '-p:AppxBundle=Never',
        '-p:AppxSymbolPackageEnabled=false', '-p:AppxPackageSigningEnabled=false', "-p:Version=$Version", '-nologo', '-v', 'q')
    Invoke-Native -Command 'dotnet' -Arguments $buildArguments
} finally {
    [System.IO.File]::WriteAllBytes($manifestPath, $original)
}

$msix = Get-ChildItem -Path $output -Recurse -Filter '*.msix' | Select-Object -First 1
if (-not $msix) { throw 'The build produced no .msix.' }
# The Store upload container of the build tools does not run under the dotnet CLI; a .msixupload is a zip holding the .msix.
$zip = Join-Path -Path $artifacts -ChildPath 'MeetingNotes.zip'
Compress-Archive -Path $msix.FullName -DestinationPath $zip
Move-Item -Path $zip -Destination (Join-Path -Path $artifacts -ChildPath "MeetingNotes_$Version.msixupload")

if ($SelfSigned) {
    $signed = Join-Path -Path $artifacts -ChildPath 'MeetingNotes-Test.msix'
    Copy-Item -Path $msix.FullName -Destination $signed
    Invoke-Native -Command (Find-SdkTool -Name 'signtool.exe') -Arguments @('sign', '/fd', 'SHA256', '/sha1', $certificate.Thumbprint, $signed)
    Remove-Item -Path ('Cert:\CurrentUser\My\' + $certificate.Thumbprint)
}

Get-ChildItem -Path $artifacts -File | ForEach-Object { Write-Host $_.FullName }

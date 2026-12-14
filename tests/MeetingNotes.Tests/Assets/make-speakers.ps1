<#
.SYNOPSIS
    Creates sprecher-a1.wav, sprecher-a2.wav, sprecher-b1.wav and sprecher-b2.wav for the voice print tests.
.DESCRIPTION
    Speaks two different sentences with each of two installed Windows speech synthesis voices
    (speaker a: the first de-DE voice, speaker b: the first voice of another culture, otherwise any other voice)
    at 16 kHz, mono, 16 bit, trims the silence around them and checks that each file holds at least 4 s.
.PARAMETER Folder
    Target folder; defaults to the folder of this script.
.EXAMPLE
    powershell -File tests/MeetingNotes.Tests/Assets/make-speakers.ps1
.NOTES
    Author: Stefan
    Version: 1.0
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string] $Folder
)

$ErrorActionPreference = 'Stop'
if (-not $Folder) {
    # $PSScriptRoot is empty in parameter defaults under Windows PowerShell 5.1.
    $Folder = $PSScriptRoot
}
Add-Type -AssemblyName System.Speech

$sampleRate = 16000
$minimumSamples = 4 * $sampleRate
$silenceThreshold = 300

function Get-SpeechSample {
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseOutputTypeCorrectly', '', Justification = 'The unary comma returns the int16 array as one object.')]
    [OutputType([int16[]])]
    param(
        [Parameter(Mandatory)]
        [System.Speech.Synthesis.SpeechSynthesizer] $Synthesizer,
        [Parameter(Mandatory)]
        [string] $Text
    )

    $format = New-Object -TypeName System.Speech.AudioFormat.SpeechAudioFormatInfo -ArgumentList $sampleRate, ([System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen), ([System.Speech.AudioFormat.AudioChannel]::Mono)
    $stream = New-Object -TypeName System.IO.MemoryStream
    try {
        $Synthesizer.SetOutputToAudioStream($stream, $format)
        $Synthesizer.Speak($Text)
        $Synthesizer.SetOutputToNull()
        $bytes = $stream.ToArray()
    } finally {
        $stream.Dispose()
    }

    $samples = [int16[]]::new(($bytes.Length / 2))
    [System.Buffer]::BlockCopy($bytes, 0, $samples, 0, $bytes.Length)
    $first = 0
    while ($first -lt $samples.Length -and [Math]::Abs([int]$samples[$first]) -lt $silenceThreshold) { $first++ }
    $last = $samples.Length - 1
    while ($last -gt $first -and [Math]::Abs([int]$samples[$last]) -lt $silenceThreshold) { $last-- }
    $length = $last - $first + 1
    if ($length -lt $minimumSamples) {
        throw "Sentence '$Text' takes $($length / $sampleRate) s, less than 4 s."
    }

    $trimmed = [int16[]]::new($length)
    [System.Array]::Copy($samples, $first, $trimmed, 0, $length)
    return , $trimmed
}

function Write-PcmWav {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]
        [string] $Path,
        [Parameter(Mandatory)]
        [int16[]] $Samples
    )

    $dataBytes = $Samples.Length * 2
    $file = [System.IO.File]::Create($Path)
    $writer = New-Object -TypeName System.IO.BinaryWriter -ArgumentList $file
    try {
        $writer.Write([System.Text.Encoding]::ASCII.GetBytes('RIFF'))
        $writer.Write([int](36 + $dataBytes))
        $writer.Write([System.Text.Encoding]::ASCII.GetBytes('WAVEfmt '))
        $writer.Write([int]16)
        $writer.Write([int16]1)
        $writer.Write([int16]1)
        $writer.Write([int]$sampleRate)
        $writer.Write([int]($sampleRate * 2))
        $writer.Write([int16]2)
        $writer.Write([int16]16)
        $writer.Write([System.Text.Encoding]::ASCII.GetBytes('data'))
        $writer.Write([int]$dataBytes)
        foreach ($sample in $Samples) { $writer.Write($sample) }
    } finally {
        $writer.Dispose()
    }
}

$synthesizer = New-Object -TypeName System.Speech.Synthesis.SpeechSynthesizer
try {
    $voices = @($synthesizer.GetInstalledVoices() | Where-Object { $_.Enabled } | ForEach-Object { $_.VoiceInfo })
    if ($voices.Count -lt 2) {
        throw "Two different speech synthesis voices are needed, but only $($voices.Count) is installed."
    }

    $speakerA = @($voices | Where-Object { $_.Culture.Name -eq 'de-DE' })[0]
    if (-not $speakerA) {
        $speakerA = $voices[0]
    }
    $others = @($voices | Where-Object { $_.Name -ne $speakerA.Name })
    $speakerB = @($others | Where-Object { $_.Culture.Name -ne $speakerA.Culture.Name })[0]
    if (-not $speakerB) {
        $speakerB = $others[0]
    }

    $files = @(
        @{ Name = 'sprecher-a1.wav'; Voice = $speakerA; Text = 'Wir besprechen heute den Projektplan und verteilen die offenen Aufgaben im Team.' }
        @{ Name = 'sprecher-a2.wav'; Voice = $speakerA; Text = 'Bitte sende mir die Unterlagen bis Freitag, damit ich sie vor dem Termin lesen kann.' }
        @{ Name = 'sprecher-b1.wav'; Voice = $speakerB; Text = 'Let us review the budget for the next quarter and agree on the three most important priorities.' }
        @{ Name = 'sprecher-b2.wav'; Voice = $speakerB; Text = 'I will send the updated slides and the open questions to everyone after the meeting this afternoon.' }
    )
    foreach ($file in $files) {
        $synthesizer.SelectVoice($file.Voice.Name)
        $samples = Get-SpeechSample -Synthesizer $synthesizer -Text $file.Text
        $path = Join-Path -Path $Folder -ChildPath $file.Name
        Write-PcmWav -Path $path -Samples $samples
        Write-Information -MessageData "Wrote $path ($($file.Voice.Name), $([Math]::Round($samples.Length / $sampleRate, 1)) s)" -InformationAction Continue
    }
} finally {
    $synthesizer.Dispose()
}

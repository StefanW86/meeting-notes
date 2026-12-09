<#
.SYNOPSIS
    Creates sprache-de.wav, the German speech sample for the segmentation tests.
.DESCRIPTION
    Speaks two German sentences with the Windows speech synthesis (voice de-DE) at 16 kHz, mono, 16 bit,
    trims the silence around each sentence and lays them out as: 1 s silence, sentence 1 (3 s),
    2 s silence, sentence 2 (3 s). Each sentence starts exactly at the beginning of its 3 s slot.
.PARAMETER Path
    Target file; defaults to sprache-de.wav next to this script.
.EXAMPLE
    powershell -File tests/MeetingAssist.Tests/Assets/make-speech.ps1
.NOTES
    Author: Stefan
    Version: 1.0
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string] $Path
)

$ErrorActionPreference = 'Stop'
if (-not $Path) {
    # $PSScriptRoot is empty in parameter defaults under Windows PowerShell 5.1.
    $Path = Join-Path -Path $PSScriptRoot -ChildPath 'sprache-de.wav'
}
Add-Type -AssemblyName System.Speech

$sampleRate = 16000
$slotSamples = 3 * $sampleRate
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
    if ($length -gt $slotSamples) {
        throw "Sentence '$Text' takes $($length / $sampleRate) s, more than the 3 s slot."
    }

    $slot = [int16[]]::new($slotSamples)
    [System.Array]::Copy($samples, $first, $slot, 0, $length)
    return , $slot
}

$synthesizer = New-Object -TypeName System.Speech.Synthesis.SpeechSynthesizer
try {
    $voice = $synthesizer.GetInstalledVoices() | Where-Object { $_.VoiceInfo.Culture.Name -eq 'de-DE' } | Select-Object -First 1
    if (-not $voice) {
        throw 'No German (de-DE) voice is installed.'
    }

    $synthesizer.SelectVoice($voice.VoiceInfo.Name)
    $first = Get-SpeechSample -Synthesizer $synthesizer -Text 'Wir besprechen heute den Projektplan.'
    $second = Get-SpeechSample -Synthesizer $synthesizer -Text 'Bitte sende mir die Unterlagen bis Freitag.'
} finally {
    $synthesizer.Dispose()
}

$track = [int16[]]::new((9 * $sampleRate))
[System.Array]::Copy($first, 0, $track, 1 * $sampleRate, $slotSamples)
[System.Array]::Copy($second, 0, $track, 6 * $sampleRate, $slotSamples)

$dataBytes = $track.Length * 2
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
    foreach ($sample in $track) { $writer.Write($sample) }
} finally {
    $writer.Dispose()
}

Write-Information -MessageData "Wrote $Path" -InformationAction Continue

# Run with PowerShell and FFmpeg in the same project as the two original OGGs.
$ErrorActionPreference = 'Stop'

function Write-MochiSound {
    param([string]$Name, [string[]]$Source, [string]$Filter)
    $output = Join-Path $PSScriptRoot "$Name.wav"
    & ffmpeg -v error -nostdin -y @Source -af $Filter -ac 1 -ar 24000 -c:a pcm_s16le -map_metadata -1 -fflags +bitexact $output
    if ($LASTEXITCODE -ne 0) { throw "Could not prepare $Name.wav" }
}

& python (Join-Path $PSScriptRoot 'clean-audio.py')
if ($LASTEXITCODE -ne 0) { throw 'Audio cleanup failed' }

# Two small bell strikes, each with softly beating fundamentals and
# faster decays on its upper partials. Both start from zero amplitude.
function Get-MochiChime {
    param([int]$Hz, [string]$Delay, [string]$Gain)
    $x = "max(0,t-$Delay)"
    $a = "(2*PI*$Hz*$x)"
    return "($Gain*(1-exp(-500*$x))*((sin($a)+0.27*sin(1.004*$a))*exp(-9*$x)+0.24*sin(2.032*$a)*exp(-19*$x)+0.09*sin(3.92*$a)*exp(-33*$x)))"
}
$low = Get-MochiChime 880 '0' '0.065'
$high = Get-MochiChime 1175 '0.115' '0.047'
$chime = @('-f', 'lavfi', '-i', "aevalsrc='$low+$high':s=24000:d=0.67")
Write-MochiSound bell $chime 'afade=t=out:st=0.56:d=0.11'

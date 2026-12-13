param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    $common = @('/nologo', '/codepage:65001', '/platform:anycpu', '/optimize+', '/win32icon:Tabby.ico',
        '/resource:kitten3d.dat,art.dat', '/resource:tabby.dat,tabby.dat',
        '/resource:bell.wav', '/resource:meow.wav', '/resource:mew.wav', '/resource:purr.wav',
        '/r:System.Drawing.dll','/r:System.Windows.Forms.dll', "/r:$framework\WPF\System.Speech.dll",
        'Layer.cs','Meal.cs','Mochi.cs','Motion.cs','Chatter.cs','Input.cs','Activities.cs','Sounds.cs','Yarn.cs')
    if($Test) {
        & $compiler /target:exe /main:Check /out:Check.exe @common Check.cs
        if($LASTEXITCODE -ne 0){ throw 'Test compile error' }
        & .\Check.exe
        if($LASTEXITCODE -ne 0){ throw 'Check failed' }
    }
    & $compiler /target:winexe /out:Mochi.exe @common
    if($LASTEXITCODE -ne 0){ throw 'Build error' }
    Get-FileHash -LiteralPath .\Mochi.exe -Algorithm SHA256
} finally { Pop-Location }

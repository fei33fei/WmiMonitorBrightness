$ErrorActionPreference = 'Stop'

$parent = Split-Path -Parent $PSScriptRoot
$cs = Get-ChildItem -Path $parent -Filter '*.cs' | Select-Object -First 1
$ico = Get-ChildItem -Path $parent -Filter '*.ico' | Select-Object -First 1
if (-not $cs) { throw 'source .cs not found' }
if (-not $ico) { throw 'icon .ico not found (run tools\make-icon.ps1 first)' }

$exe = [System.IO.Path]::ChangeExtension($cs.FullName, '.exe')
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found: $csc" }

Push-Location $parent
try {
    & $csc /nologo /target:winexe /optimize+ `
        /out:"$exe" /win32icon:"$($ico.FullName)" `
        /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Management.dll `
        "$($cs.FullName)"
    if ($LASTEXITCODE -ne 0) { throw "csc failed with exit code $LASTEXITCODE" }
}
finally { Pop-Location }

$fi = Get-Item $exe
"built: $($fi.FullName) ($($fi.Length) bytes)"

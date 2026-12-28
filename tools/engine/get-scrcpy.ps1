# Unduh scrcpy resmi (mesin Android djendela) dan cocokkan checksum-nya.
# Pakai: powershell -ExecutionPolicy Bypass -File tools/engine/get-scrcpy.ps1 [-Out <folder>]
param([string]$Out = (Join-Path $env:LOCALAPPDATA 'djendela\scrcpy'))

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$version = '5.2'
$sha256 = 'f5f70ed1f7fa09577f1b6d79743623bfd52f325c5e4d3c37eec6771d8234e0fa'

$work = Join-Path ([IO.Path]::GetTempPath()) ('djendela-scrcpy-' + [Guid]::NewGuid())
New-Item -ItemType Directory $work | Out-Null
try {
    $zip = Join-Path $work 'scrcpy.zip'
    Invoke-WebRequest "https://github.com/Genymobile/scrcpy/releases/download/v$version/scrcpy-win64-v$version.zip" -OutFile $zip -UseBasicParsing
    if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $sha256) { throw 'Checksum scrcpy tidak cocok, file tidak dipakai.' }
    Expand-Archive $zip (Join-Path $work 'isi')
    New-Item -ItemType Directory -Force $Out | Out-Null
    Copy-Item (Join-Path $work "isi\scrcpy-win64-v$version\*") $Out -Recurse -Force
    Write-Output "Selesai: $(Join-Path $Out 'scrcpy.exe')"
}
finally {
    Remove-Item $work -Recurse -Force
}

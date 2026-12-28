# Bikin installer djendela ke folder dist/ (tidak ikut ke repo).
#
# Yang harus sudah ada: .NET 10 SDK, Inno Setup 6, dan
#   - mesin iPhone  : tools/engine/build-engine.sh
#   - mesin Android : tools/engine/get-scrcpy.ps1
#
# Pakai: powershell -ExecutionPolicy Bypass -File tools/release/build-release.ps1
param(
    [string]$Engine = (Join-Path $env:LOCALAPPDATA 'djendela\engine'),
    [string]$Scrcpy = (Join-Path $env:LOCALAPPDATA 'djendela\scrcpy'),
    [string]$Iscc,
    [switch]$FilesOnly
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$project = Join-Path $repo 'src\djendela\djendela.csproj'
$dist = Join-Path $repo 'dist'
$files = Join-Path $dist 'files'
$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

foreach ($need in "$Engine\uxplay.exe", "$Engine\dnssd.dll", "$Engine\packages.txt", "$Engine\licenses", "$Scrcpy\scrcpy.exe", "$Scrcpy\adb.exe") {
    if (-not (Test-Path $need)) { throw "Belum ada: $need" }
}

# Daftar komponen di THIRD_PARTY_NOTICES.md harus cocok dengan mesin yang dibungkus.
$notices = Get-Content (Join-Path $repo 'THIRD_PARTY_NOTICES.md') -Raw
foreach ($line in Get-Content "$Engine\packages.txt") {
    $name, $packageVersion = $line -replace '^mingw-w64-ucrt-x86_64-' -split ' '
    if (-not $notices.Contains("| $name | $packageVersion |")) { throw "THIRD_PARTY_NOTICES.md belum memuat $name $packageVersion" }
}

if (Test-Path $files) { Remove-Item $files -Recurse -Force }
dotnet publish $project -c Release -r win-x64 --self-contained true -p:DebugType=none -o $files --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build djendela gagal.' }

Copy-Item $Engine (Join-Path $files 'engine') -Recurse
Remove-Item (Join-Path $files 'engine\packages.md') -ErrorAction SilentlyContinue
New-Item -ItemType Directory (Join-Path $files 'scrcpy') | Out-Null
# Hanya file yang dipakai djendela; skrip bantu scrcpy tidak perlu.
Get-ChildItem $Scrcpy -File | Where-Object { $_.Extension -in '.exe', '.dll', '.png', '.txt' -or $_.Name -eq 'scrcpy-server' } |
    Copy-Item -Destination (Join-Path $files 'scrcpy')
Copy-Item (Join-Path $repo 'licenses') (Join-Path $files 'licenses') -Recurse
Copy-Item (Join-Path $repo 'LICENSE') (Join-Path $files 'LICENSE.txt')
Copy-Item (Join-Path $repo 'THIRD_PARTY_NOTICES.md') $files

# Lisensi .NET diambil dari runtime yang benar-benar ikut dibungkus.
$runtime = (Get-Content (Join-Path $files 'djendela.runtimeconfig.json') -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks[0].version
$dotnet = Split-Path (Get-Command dotnet).Source
foreach ($name in 'LICENSE.txt', 'ThirdPartyNotices.txt') {
    Copy-Item (Join-Path $dotnet $name) (Join-Path $files "licenses\dotnet-$name")
}
# Jaga-jaga: nama user Windows tidak boleh ikut ke rilis publik.
$name = [regex]::Escape($env:USERNAME)
foreach ($file in Get-ChildItem $files -Recurse -File) {
    $text = [Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($file.FullName))
    if ($text -match "Users[\\/]+$name\b") { throw "Ada nama user Windows di dalam $($file.FullName)" }
}

Write-Output "djendela $version, .NET $runtime"
if ($FilesOnly) { return }

if (-not $Iscc) {
    $Iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $Iscc) { throw 'Inno Setup 6 belum terpasang.' }

# Terjemahan Indonesia dari repo resmi Inno Setup.
$languages = Join-Path $dist 'languages'
New-Item -ItemType Directory -Force $languages | Out-Null
$isl = Join-Path $languages 'Indonesian.isl'
if (-not (Test-Path $isl)) {
    Invoke-WebRequest 'https://raw.githubusercontent.com/jrsoftware/issrc/is-6_7_3/Files/Languages/Unofficial/Indonesian.isl' -OutFile $isl -UseBasicParsing
}

& $Iscc /Qp "/DVersion=$version" "/DFiles=$files" "/DOut=$dist" "/DLanguages=$languages" (Join-Path $PSScriptRoot 'djendela.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup gagal.' }
$setup = Join-Path $dist "djendela-$version-setup.exe"
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLower()
"$hash  $(Split-Path $setup -Leaf)" | Set-Content "$setup.sha256" -Encoding ascii
Write-Output "Selesai: $setup ($([math]::Round((Get-Item $setup).Length / 1MB)) MB)"

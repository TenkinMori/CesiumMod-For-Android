param(
    [Parameter(Mandatory = $true)] [string] $Ndk
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$clang = Join-Path $Ndk "toolchains\llvm\prebuilt\windows-x86_64\bin\clang.exe"
if (!(Test-Path $clang)) { throw "clang not found: $clang" }
$out = Join-Path $root "dist\libcesium.so"
$tmp = Join-Path $root "dist\.clangtmp"
New-Item -ItemType Directory -Force $tmp | Out-Null
$env:TMP = $tmp; $env:TEMP = $tmp
& $clang --target=aarch64-linux-android26 -shared -fPIC -O2 -o $out (Join-Path $root "src\native\libcesium.c") -llog -ldl -pthread
Write-Host "OK -> $out"

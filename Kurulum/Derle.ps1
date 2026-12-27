$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$bundle = Join-Path $env:TEMP ("Saha-" + [guid]::NewGuid() + ".zip")
$out = Join-Path $root 'Teslim'
New-Item -ItemType Directory -Force -Path $out | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
try {
    $zip = [IO.Compression.ZipFile]::Open($bundle,'Create')
    try {
        foreach ($file in Get-Content "$PSScriptRoot\Dosyalar.txt" -Encoding UTF8) {
            if ($file -notmatch '^HalisahaRezervasyon/[\w./-]+$' -or $file.Contains('..')) {throw "Geçersiz yol: $file"}
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $root $file),$file) | Out-Null
        }
    } finally { $zip.Dispose() }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/resource:$bundle,app.zip" "/win32icon:$root\HalisahaRezervasyon\Assets\Futbol.ico" "/out:$out\Setup.exe" "$PSScriptRoot\Kurulum.cs"
    if ($LASTEXITCODE) {throw 'Kurulum derlenemedi.'}
} finally {if(Test-Path -LiteralPath $bundle){Remove-Item -LiteralPath $bundle}}

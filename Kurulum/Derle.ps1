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
    [xml]$proje=Get-Content "$root/HalisahaRezervasyon/HalisahaRezervasyon.csproj" -Raw -Encoding UTF8
    $dll=@($proje.Project.ItemGroup.Reference | ForEach-Object { if($_.Include -like 'DevExpress.*'){ $_.Include.Split(';') | ForEach-Object { "$_.dll" } } })
    if(!$dll.Count){throw 'DevExpress başvuruları bulunamadı.'}
    $liste=$bundle+'.txt'
    [IO.File]::WriteAllLines($liste,[string[]]$dll)
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/resource:$bundle,app.zip" "/resource:$liste,dx.txt" "/win32icon:$root\HalisahaRezervasyon\Assets\Futbol.ico" "/out:$out\Setup.exe" "$PSScriptRoot\Kurulum.cs"
    if ($LASTEXITCODE) {throw 'Kurulum derlenemedi.'}
} finally {if($liste -and (Test-Path -LiteralPath $liste)){Remove-Item -LiteralPath $liste};if(Test-Path -LiteralPath $bundle){Remove-Item -LiteralPath $bundle}}

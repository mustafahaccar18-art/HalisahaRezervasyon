param([switch]$Full)

$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot\..\HalisahaRezervasyon"
try {
    dotnet build HalisahaRezervasyon.csproj -v:q "-p:CustomAfterMicrosoftCommonTargets=$PSScriptRoot\Check.targets" -p:StartupObject=HalisahaRezervasyon.Check -p:AssemblyName=Check -p:OutputType=Exe -p:OutputPath=bin/Check/
    if ($LASTEXITCODE) { throw 'Test derlenemedi.' }
    & .\bin\Check\Check.exe
    if ($LASTEXITCODE) { throw 'Test başarısız.' }
    if ($Full) {
        Write-Host 'DevExpress deneme bilgi penceresi açılırsa kapatın.'
        foreach ($suite in 'Setup', 'Subscription', 'Notification', 'Workflow', 'Price') {
            Write-Host "Test grubu $suite"
            & .\bin\Check\Check.exe $suite
            if ($LASTEXITCODE) { throw "$suite testi başarısız." }
        }
    }
} finally { Pop-Location }

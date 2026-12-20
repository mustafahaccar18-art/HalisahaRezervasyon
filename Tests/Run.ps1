$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot\..\HalisahaRezervasyon"
try {
    dotnet build HalisahaRezervasyon.csproj -v:q "-p:CustomAfterMicrosoftCommonTargets=$PSScriptRoot\Check.targets" -p:StartupObject=HalisahaRezervasyon.Check -p:AssemblyName=Check -p:OutputType=Exe -p:OutputPath=bin/Check/
    if ($LASTEXITCODE) { throw 'Test derlenemedi.' }
    & .\bin\Check\Check.exe
    if ($LASTEXITCODE) { throw 'Test başarısız.' }
} finally { Pop-Location }

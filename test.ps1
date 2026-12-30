$ErrorActionPreference='Stop'
$folder=Join-Path ([IO.Path]::GetTempPath()) ("ZmiiThemes-"+[Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $folder | Out-Null
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$line = (dotnet --list-sdks | Select-Object -Last 1)
if ($line -notmatch '^([^ ]+) \[(.+)\]') {throw 'Install .NET SDK 6 or newer'}
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$refs = @('mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Web.Extensions') | ForEach-Object { "/r:$fx\$_.dll" }
$sources = (Get-ChildItem -LiteralPath $PSScriptRoot -Filter *.cs).FullName
& dotnet $csc /nologo /target:exe /platform:x64 /nostdlib /utf8output /langversion:10 /optimize+ "/out:$folder\ThemesTest.exe" @refs @sources "$PSScriptRoot\tests\ThemesTest.cs"
if($LASTEXITCODE){throw 'build theme test'}
Push-Location $folder
Write-Output $folder
try{& .\ThemesTest.exe;if($LASTEXITCODE){throw 'test failed'}}finally{Pop-Location}

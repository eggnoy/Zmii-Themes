$ErrorActionPreference = 'Stop'
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$line = (dotnet --list-sdks | Select-Object -Last 1)
if ($line -notmatch '^([^ ]+) \[(.+)\]') {throw 'Install .NET SDK 6 or newer'}
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$refs = @('mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Web.Extensions') | ForEach-Object { "/r:$fx\$_.dll" }
$sources = (Get-ChildItem -LiteralPath $PSScriptRoot -Filter *.cs | Sort-Object Name).FullName
$file=Join-Path $PSScriptRoot 'Zmii-Themes.zmiiplugin'
& dotnet $csc /nologo /target:library /deterministic+ /platform:anycpu /nostdlib /utf8output /langversion:10 /optimize+ "/out:$file" @refs @sources
if ($LASTEXITCODE) {throw 'Theme plugin build failed'}
(Get-FileHash -LiteralPath $file).Hash

$d=Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
& "$d\csc.exe" /nologo /target:winexe "/resource:$PSScriptRoot\readers.py,readers.py" "/win32icon:$PSScriptRoot\TokenMeter.ico" /lib:"$d\WPF" /r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.Web.Extensions.dll "/out:$PSScriptRoot\TokenMeter.exe" "$PSScriptRoot\TokenMeter.cs"
if($LASTEXITCODE -ne 0){throw "Build failed"}



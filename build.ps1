$ErrorActionPreference = 'Stop'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs = @("$fx\WPF\PresentationCore.dll", "$fx\WPF\PresentationFramework.dll", "$fx\WPF\WindowsBase.dll", "$fx\System.Xaml.dll", "$fx\System.Windows.Forms.dll", "$fx\System.Xml.dll", "$fx\System.Core.dll")
& "$fx\csc.exe" /nologo /target:winexe "/out:$PSScriptRoot\StickyWidget.exe" ($refs | ForEach-Object { "/reference:$_" }) "$PSScriptRoot\StickyWidget.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }

# Builds Azusa.exe (the pet) and AzusaTest.exe (the checks), then runs the checks.
# Needs only the C# compiler that ships with Windows (.NET Framework 4.x).
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$src = Get-ChildItem src\*.cs | ForEach-Object { $_.FullName }
$wpf = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"       # the Windows imaging codecs (fast JPEG and PNG decoding)
$common = '/nologo', '/unsafe', '/optimize', '/warn:4', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
    "/r:$wpf\PresentationCore.dll", "/r:$wpf\WindowsBase.dll", '/r:System.Xaml.dll', '/r:System.Numerics.dll', '/r:System.Web.Extensions.dll'
$icon = if (Test-Path azusa.ico) { '/win32icon:azusa.ico' } else { $null }       # made once with: AzusaTest.exe icon azusa.ico
& $csc @common $icon /target:winexe /out:Azusa.exe $src
if ($LASTEXITCODE) { throw 'Build failed' }
& $csc @common /target:exe /out:AzusaTest.exe $src
if ($LASTEXITCODE) { throw 'Test build failed' }
.\AzusaTest.exe test
if ($LASTEXITCODE) { throw 'Checks failed' }

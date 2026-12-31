$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$kits = "${env:ProgramFiles(x86)}\Windows Kits\10"
$meta = Get-ChildItem "$kits\UnionMetadata\10.*\Windows.winmd" | Sort-Object FullName -Descending | Select-Object -First 1
if (!$meta) { throw 'Install Windows 11 SDK' }
$sdk = (dotnet --list-sdks | Select-Object -Last 1) -split ' \['
$csc = Join-Path ($sdk[1].TrimEnd(']')) "$($sdk[0])\Roslyn\bincore\csc.dll"
$refs = 'mscorlib','System','System.Core','System.Xml','System.Net.Http','System.Runtime.Serialization','System.Xaml','System.Drawing','System.Windows.Forms','System.Runtime','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime','System.ObjectModel','System.Collections','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase' | ForEach-Object { "/r:$fx\$_.dll" }
New-Item -ItemType Directory -Force bin | Out-Null


Copy-Item AppxManifest.xml bin
Add-Type -AssemblyName System.Drawing
foreach ($size in 44,50,150) {
    $bmp = [Drawing.Bitmap]::new($size,$size)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([Drawing.Color]::Transparent)
    $brush = [Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Rectangle]::new(0,0,$size,$size),[Drawing.Color]::FromArgb(112,225,255),[Drawing.Color]::FromArgb(66,99,255),[single]60)
    $pen = [Drawing.Pen]::new($brush,($size*.12))
    $g.DrawEllipse($pen,[single]($size*.12),[single]($size*.12),[single]($size*.76),[single]($size*.76))
    $bmp.Save("$PWD\bin\Logo$size.png",[Drawing.Imaging.ImageFormat]::Png)
    $pen.Dispose()
    $brush.Dispose()
    $g.Dispose()
    $bmp.Dispose()
}

New-Item -ItemType Directory -Force obj | Out-Null
$png = [IO.File]::ReadAllBytes("$PWD\bin\Logo150.png")
$writer = [IO.BinaryWriter]::new([IO.File]::Create("$PWD\obj\Halo.ico"))
try {
    $writer.Write([byte[]](0,0,1,0,1,0,150,150,0,0,1,0,32,0))
    $writer.Write([int]$png.Length)
    $writer.Write([int]22)
    $writer.Write($png)
} finally { $writer.Dispose() }
$version = [version]([xml](Get-Content -Raw AppxManifest.xml)).Package.Identity.Version
if ($version.Revision -ne 0) { throw 'Expected a Windows package version X.Y.Z.0' }
$channel = (Get-Content -Raw release-channel.txt).Trim()
if ($channel -cnotmatch '^(stable|beta\.[1-9][0-9]*)$') { throw 'Expected stable or beta.N' }
$release = $version.ToString(3)
if ($channel -ne 'stable') { $release += "-$channel" }
@"
[assembly: System.Reflection.AssemblyVersion("$version")]
[assembly: System.Reflection.AssemblyInformationalVersion("$release")]
"@ | Set-Content obj\Version.cs -Encoding ASCII
dotnet $csc /deterministic /nullable:enable /nologo /win32icon:obj\Halo.ico /nostdlib /target:winexe /platform:x64 /out:bin\HaloNotify.exe $refs "/r:$meta" obj\Version.cs src\*.cs tests\*.cs
if ($LASTEXITCODE) { throw "Compilation failed" }

# The setup preview shares UI code but carries its own immutable application payload.
New-Item -ItemType Directory -Force dist | Out-Null
$payload = 'HaloNotify.exe','AppxManifest.xml','Logo44.png','Logo50.png','Logo150.png' | ForEach-Object { "/resource:bin\$_,$_" }
dotnet $csc /deterministic /nullable:enable /nologo /win32icon:obj\Halo.ico /nostdlib /target:winexe /platform:x64 /main:Setup "/out:dist\HaloNotify-Setup-$release.exe" $refs "/r:$meta" $payload obj\Version.cs src\*.cs tests\*.cs setup\Setup.cs
if ($LASTEXITCODE) { throw 'Setup compilation failed' }

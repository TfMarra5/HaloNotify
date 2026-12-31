# Run after build.ps1. This checks only the build selected by the manifest and channel.
[CmdletBinding()]
param([string]$Tag)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $package = [version]([xml](Get-Content -Raw AppxManifest.xml)).Package.Identity.Version
    $channel = (Get-Content -Raw release-channel.txt).Trim()
    $version = $package.ToString(3)
    if ($channel -cmatch '^beta\.[1-9][0-9]*$') { $version += "-$channel" }
    elseif ($channel -cne 'stable') { throw 'Unknown release channel' }
    if ($Tag -and $Tag -cne "v$version") { throw "Expected tag v$version" }

    $setup = Get-Item -LiteralPath ".\dist\HaloNotify-Setup-$version.exe"
    $app = Get-Item -LiteralPath '.\bin\HaloNotify.exe'
    foreach ($file in $setup, $app) {
        if ($file.VersionInfo.ProductVersion -cne $version -or
            [Reflection.AssemblyName]::GetAssemblyName($file.FullName).Version -ne $package) {
            throw "Version mismatch in $($file.Name)"
        }
    }

    function Invoke-HaloCheck([string]$Executable, [string]$Option) {
        $process = Start-Process -FilePath $Executable -ArgumentList $Option -PassThru -WindowStyle Hidden
        if (!$process.WaitForExit(45000)) { throw "$Option timed out" }
        if ($process.ExitCode -ne 0) { throw "$Option failed with exit code $($process.ExitCode)" }
    }
    Invoke-HaloCheck $setup.FullName '--verify'
    $embedded = ".\dist\verify\$package"
    foreach ($name in 'HaloNotify.exe','AppxManifest.xml','Logo44.png','Logo50.png','Logo150.png') {
        if ((Get-FileHash ".\bin\$name").Hash -ne (Get-FileHash "$embedded\$name").Hash) {
            throw "Setup payload mismatch in $name"
        }
    }
    Invoke-HaloCheck "$embedded\HaloNotify.exe" '--test'

    # Keep old installers, local Git backups and intermediate files out of releases.
    $out = New-Item -ItemType Directory -Force -Path ".\dist\packages\$version"
    $files = @($setup)
    if ($channel -ceq 'stable') { $files += $app }
    $checksums = foreach ($file in $files) {
        Copy-Item -LiteralPath $file.FullName -Destination $out.FullName -Force
        $digest = (Get-FileHash $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$digest  $($file.Name)"
    }
    $checksums | Set-Content -LiteralPath "$out\SHA256SUMS.txt" -Encoding ASCII
    $expected = @($files.Name) + 'SHA256SUMS.txt'
    if (Compare-Object $expected (Get-ChildItem -Force $out.FullName).Name) {
        throw "Unexpected files in $out"
    }
    Write-Host "Verified HaloNotify $version in $out"
    if ($env:GITHUB_OUTPUT) {
        "version=$version" >> $env:GITHUB_OUTPUT
        "channel=$channel" >> $env:GITHUB_OUTPUT
    }
} finally {
    Pop-Location
}

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$project = Join-Path $root 'Feature_Manager.csproj'
$version = '1.0.0'

if (Test-Path -LiteralPath $artifacts) { Remove-Item -LiteralPath $artifacts -Recurse -Force }
$guiOut = Join-Path $artifacts 'gui'
$cliOut = Join-Path $artifacts 'cli'
$installOut = Join-Path $artifacts 'install'
New-Item -ItemType Directory -Path $guiOut, $cliOut, $installOut -Force | Out-Null

Write-Host 'Building Feature_Manager.exe (GUI + --cli)...'
& dotnet build $project -c Release -o $guiOut -v:minimal -clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { throw 'Feature_Manager.exe build failed.' }

Write-Host 'Building msi-profile.exe (console entry point)...'
& dotnet build $project -c Release -t:Rebuild -p:AssemblyName=msi-profile -p:OutputType=Exe -o $cliOut -v:minimal -clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { throw 'msi-profile.exe build failed.' }

$copy = @(
    (Join-Path $guiOut 'Feature_Manager.exe'),
    (Join-Path $guiOut 'Feature_Manager.exe.config'),
    (Join-Path $cliOut 'msi-profile.exe'),
    (Join-Path $cliOut 'msi-profile.exe.config'),
    (Join-Path $cliOut 'System.Resources.Extensions.dll'),
    (Join-Path $cliOut 'System.Memory.dll'),
    (Join-Path $cliOut 'System.Buffers.dll'),
    (Join-Path $cliOut 'System.Numerics.Vectors.dll'),
    (Join-Path $cliOut 'System.Runtime.CompilerServices.Unsafe.dll')
)
foreach ($source in $copy) {
    if (-not (Test-Path -LiteralPath $source)) { throw "Build output missing: $source" }
    Copy-Item -LiteralPath $source -Destination $installOut -Force
}

$iscc = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 (ISCC.exe) was not found. Install it or compile installer\FeatureManagerCli.iss manually.' }

Write-Host 'Building Inno Setup installer...'
& $iscc /Q /DPackageVersion=$version (Join-Path $root 'installer\FeatureManagerCli.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compile failed.' }

$setup = Join-Path $root "dist\MsiFeatureManagerCliSetup-$version.exe"
if (-not (Test-Path -LiteralPath $setup)) { throw "Expected installer not found: $setup" }
Get-Item -LiteralPath $setup | Select-Object FullName, Length

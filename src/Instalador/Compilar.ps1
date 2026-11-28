[CmdletBinding()]
param(
    [string] $AdvancedInstaller = $env:ADVINST_COM,
    [string] $DevExpressWinFormsPath
)

$ErrorActionPreference = 'Stop'

if (-not $AdvancedInstaller) {
    $AdvancedInstaller = (Get-Command AdvancedInstaller.com -ErrorAction SilentlyContinue).Source
}
if (-not $AdvancedInstaller) {
    throw 'Instala Advanced Installer o indica la ruta a AdvancedInstaller.com con -AdvancedInstaller.'
}
$AdvancedInstaller = (Resolve-Path -LiteralPath $AdvancedInstaller).Path

$source = Join-Path $PSScriptRoot '..\Presenter\Presentador.csproj'
$project = Join-Path $PSScriptRoot 'HosannaPro.aip'
$workingDirectory = Join-Path $PSScriptRoot 'obj'
$publishDirectory = Join-Path $workingDirectory 'publicacion'
$commandFile = Join-Path $workingDirectory 'Compilar.aic'
$packageName = 'HosannaPro-x64.msi'
$stagedPackage = Join-Path $workingDirectory "paquete\$packageName"
$distributionDirectory = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\inst'))
$package = Join-Path $distributionDirectory $packageName

foreach ($directory in @($workingDirectory, $distributionDirectory)) {
    $workingItem = New-Item -ItemType Directory -Path $directory -Force
    if (($workingItem.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $workingItem.FullName -ne $directory) {
        throw "La carpeta $directory debe estar en su ubicacion prevista."
    }
}

$lockPath = Join-Path $workingDirectory 'Compilar.lock'
try {
    $buildLock = [IO.File]::Open($lockPath, 'OpenOrCreate', 'ReadWrite', 'None')
} catch [IO.IOException] {
    throw "No se pudo abrir $lockPath en modo exclusivo. $($_.Exception.Message)"
}

try {
    if (Test-Path -LiteralPath $publishDirectory) {
        $publishItem = Get-Item -LiteralPath $publishDirectory -Force
        if (($publishItem.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $publishItem.FullName -ne $publishDirectory) {
            throw 'La carpeta de publicacion debe estar dentro de Instalador\obj.'
        }
        Remove-Item -LiteralPath $publishDirectory -Recurse -Force
    }

    $publishArguments = @(
        'publish', $source, '-c', 'Release', '-p:PublishProfile=InstallerWinX64',
        '-p:CopyOutputSymbolsToPublishDirectory=false', "-p:PublishDir=$publishDirectory"
    )
    if ($DevExpressWinFormsPath) {
        $publishArguments += "-p:DevExpressWinFormsPath=$DevExpressWinFormsPath"
    }

    & dotnet @publishArguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish fallo con el codigo $LASTEXITCODE."
    }

    $runtimeConfig = Get-Content -Raw -LiteralPath (Join-Path $publishDirectory 'Presentador.runtimeconfig.json') |
        ConvertFrom-Json
    if ($runtimeConfig.runtimeOptions.includedFrameworks.name -notcontains 'Microsoft.WindowsDesktop.App') {
        throw 'La publicacion debe incluir .NET Desktop Runtime.'
    }

    $projectConfig = [xml]::new()
    $projectConfig.Load($project)
    $packageVersion = $projectConfig.SelectSingleNode("//ROW[@Property='ProductVersion']").GetAttribute('Value')
    $appFile = Join-Path $publishDirectory 'Presentador.dll'
    $appVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($appFile)
    $expectedVersion = '{0}.{1}.{2}' -f $appVersion.FileMajorPart, $appVersion.FileMinorPart, $appVersion.FileBuildPart
    if ($packageVersion -ne $expectedVersion) {
        throw "Actualiza ProductVersion en HosannaPro.aip de $packageVersion a $expectedVersion."
    }

    $commands = @(
        ';aic'
        foreach ($file in Get-ChildItem -LiteralPath $publishDirectory -File | Where-Object Name -ne 'Presentador.exe') {
            'AddFile APPDIR "{0}"' -f $file.FullName
        }
        foreach ($directory in Get-ChildItem -LiteralPath $publishDirectory -Directory) {
            'AddFolder APPDIR "{0}"' -f $directory.FullName
        }
        'Build'
    )
    Set-Content -LiteralPath $commandFile -Value $commands -Encoding UTF8

    if (Test-Path -LiteralPath $stagedPackage -PathType Leaf) {
        Remove-Item -LiteralPath $stagedPackage
    }

    & $AdvancedInstaller /execute $project $commandFile
    if ($LASTEXITCODE -ne 0) {
        throw "Advanced Installer fallo con el codigo $LASTEXITCODE."
    }

    & (Join-Path $PSScriptRoot 'AplicarImagenes.ps1') -Package $stagedPackage

    if ([IO.File]::Exists($package)) {
        [IO.File]::Replace($stagedPackage, $package, [NullString]::Value)
    } else {
        [IO.File]::Move($stagedPackage, $package)
    }

    Get-Item -LiteralPath $package
} finally {
    $buildLock.Dispose()
}

$ErrorActionPreference = 'Stop'

$presenter = Join-Path $PSScriptRoot '..\Presenter'
$staging = Join-Path $presenter 'obj\TranscriptionSetup'
$destination = Join-Path $presenter 'Transcripcion'
[void][IO.Directory]::CreateDirectory($staging)

function Get-VerifiedDownload($name, $url, $expectedHash) {
    $path = Join-Path $staging $name
    if ((Test-Path -LiteralPath $path) -and (Get-FileHash -LiteralPath $path).Hash -eq $expectedHash) {
        return $path
    }

    $download = "$path.download"
    Write-Host "Descargando $name..."
    curl.exe --fail --silent --show-error --location --retry 2 --max-time 300 --output $download $url
    if ($LASTEXITCODE -ne 0 -or (Get-FileHash -LiteralPath $download).Hash -ne $expectedHash) {
        throw "No se pudo verificar la descarga de $name."
    }

    [IO.File]::Copy($download, $path, $true)
    return $path
}

function Install-Whisper($archive, $stagedFolder, $targetFolder) {
    Expand-Archive -LiteralPath $archive -DestinationPath $stagedFolder -Force
    $executable = Get-ChildItem -LiteralPath $stagedFolder -Recurse -File -Filter 'whisper-cli.exe' | Select-Object -First 1
    if (-not $executable) {
        throw 'No se encontró whisper-cli.exe en la publicación de Whisper.cpp.'
    }

    [void][IO.Directory]::CreateDirectory($targetFolder)
    Copy-Item -LiteralPath $executable.FullName -Destination $targetFolder -Force
    Get-ChildItem -LiteralPath $executable.DirectoryName -File -Filter '*.dll' | Copy-Item -Destination $targetFolder -Force
}

$whisper = Get-VerifiedDownload 'whisper-bin-x64.zip' `
    'https://github.com/ggml-org/whisper.cpp/releases/download/v1.8.3/whisper-bin-x64.zip' `
    'd824b1e37599f882b396e73f1ee0bfd5d0529f700314c48311dcbd00b803321d'
$whisperBlas = Get-VerifiedDownload 'whisper-blas-bin-x64.zip' `
    'https://github.com/ggml-org/whisper.cpp/releases/download/v1.8.3/whisper-blas-bin-x64.zip' `
    '2c9e6b95d9b679120553631d07b97d4bb1a56668a592052838dc9e7e24769c04'
$whisperLicense = Get-VerifiedDownload 'Whisper-LICENSE.txt' `
    'https://raw.githubusercontent.com/ggml-org/whisper.cpp/v1.8.3/LICENSE' `
    'e562a2ddfaf8280537795ac5ecd34e3012b6582a147ef69ba6a6a5c08c84757d'
$openBlasLicense = Get-VerifiedDownload 'OpenBLAS-LICENSE.txt' `
    'https://raw.githubusercontent.com/OpenMathLib/OpenBLAS/v0.3.29/LICENSE' `
    '190b5a9c8d9723fe958ad33916bd7346d96fab3c5ea90832bb02d854f620fcff'
$ffmpeg = Get-VerifiedDownload 'ffmpeg-9.1-essentials_build.7z' `
    'https://www.gyan.dev/ffmpeg/builds/packages/ffmpeg-9.1-essentials_build.7z' `
    '835b9a733445ba7a56a37a26cf7bde84e2f3ce7da2a8ec984276bb2abb1b922c'
$model = Get-VerifiedDownload 'ggml-base-q5_1.bin' `
    'https://huggingface.co/ggerganov/whisper.cpp/resolve/f281eb4/ggml-base-q5_1.bin' `
    '422f1ae452ade6f30a004d7e5c6a43195e4433bc370bf23fac9cc591f01a8898'
$accurateModel = Get-VerifiedDownload 'ggml-small-q5_1.bin' `
    'https://huggingface.co/ggerganov/whisper.cpp/resolve/f281eb4/ggml-small-q5_1.bin?download=true' `
    'ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb'

tar.exe -xf $ffmpeg -C $staging 'ffmpeg-9.1-essentials_build/bin/ffmpeg.exe' 'ffmpeg-9.1-essentials_build/LICENSE'
if ($LASTEXITCODE -ne 0) {
    throw 'No se pudo extraer FFmpeg.'
}

$optimizedDestination = Join-Path $destination 'OpenBLAS'
Install-Whisper $whisper (Join-Path $staging 'whisper-1.8.3') $destination
Install-Whisper $whisperBlas (Join-Path $staging 'whisper-blas-1.8.3') $optimizedDestination
Copy-Item -LiteralPath $openBlasLicense -Destination $optimizedDestination -Force
Copy-Item -LiteralPath $model,$accurateModel,$whisperLicense -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $staging 'ffmpeg-9.1-essentials_build\bin\ffmpeg.exe') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $staging 'ffmpeg-9.1-essentials_build\LICENSE') `
    -Destination (Join-Path $destination 'FFmpeg-LICENSE.txt') -Force
Write-Host "Motor de transcripción local preparado en $destination."

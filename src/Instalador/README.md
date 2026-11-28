# Instalador de HosannaPro

## Ruta de distribución

El archivo que se entrega al usuario queda en **`inst\HosannaPro-x64.msi`**. La carpeta [inst](../../inst/) está en la raíz del repositorio, al mismo nivel que `src`. El script crea la carpeta si hace falta. El MSI es un artefacto generado y está excluido de Git.

## Archivos del instalador

| Ruta relativa a `src\Instalador` | Función |
| --- | --- |
| `HosannaPro.aip` | Proyecto editable de Advanced Installer. Define la identidad del producto, la ubicación de instalación, el icono, el acceso directo y las reglas de actualización. |
| `Compilar.ps1` | Publica HosannaPro, valida el runtime y la versión, construye el paquete con Advanced Installer y entrega el MSI en `inst`. |
| `AplicarImagenes.ps1` | Incorpora el banner y el panel lateral a los diálogos clásicos del MSI mediante la API de Windows Installer. `Compilar.ps1` lo ejecuta de forma automática. |
| `Imagenes\` | Archivos `HosannaPro-Banner.bmp` y `HosannaPro-Asistente.bmp` para el asistente. El MSI también instala los logos, la imagen de inicio y el icono de `Presenter\Resources`. |
| `obj\publicacion\`, `obj\Compilar.aic` y `obj\Compilar.lock` | Publicación autocontenida, comandos generados y archivo que impide compilar en paralelo. |
| `obj\paquete\` | Salida de trabajo de Advanced Installer. El script traslada el MSI terminado a la ruta de distribución. |
| `HosannaPro-backups\` y `HosannaPro-cache\` | Copias del proyecto y caché de Advanced Installer, si la herramienta las genera. |

## Compilar y publicar

Instala Advanced Installer 24.0 o posterior, el SDK de .NET 10 y DevExpress WinForms 26.1. Desde la raíz del repositorio, ejecuta el script de compilación.

```powershell
.\src\Instalador\Compilar.ps1
```

Usa `-AdvancedInstaller` para indicar la ruta a `AdvancedInstaller.com` y `-DevExpressWinFormsPath` para indicar una instalación de DevExpress en una ruta distinta a la predeterminada. El proyecto AIP contiene la configuración y el script incorpora los archivos de la publicación al construir el paquete. Si ejecutaste `support\Install-Transcription.ps1`, la publicación incluye `Transcripcion`, con Whisper, FFmpeg y los modelos preparados en esa máquina.

Cada compilación prepara una publicación nueva. Después de generar el MSI, el script incrusta las imágenes en la tabla `Binary` y vincula los controles correspondientes de la tabla `Control`. Si la compilación o la incorporación de las imágenes falla, el MSI anterior sigue disponible en `inst`. Si se incorpora una etapa de firma, debe ejecutarse después de aplicar las imágenes. [Controles de imagen de Windows Installer](https://learn.microsoft.com/windows/win32/msi/bitmap-control)

Para una versión nueva, actualiza las versiones de `src\Presenter\Properties\AssemblyInfo.cs` y la versión del AIP con `/SetVersion`. El script exige que la versión del MSI coincida con los tres primeros campos de la versión de archivo de `Presentador.dll`. Advanced Installer genera un `ProductCode` nuevo y conserva el `UpgradeCode`. [Versionado de Windows Installer](https://learn.microsoft.com/windows/win32/msi/productversion)

## Qué instala

- Instala HosannaPro en `Program Files\iNextsoft\HosannaPro` de forma predeterminada y crea un acceso directo en el menú Inicio.
- Incluye .NET Desktop Runtime 10 x64 junto al ejecutable, las dependencias de la aplicación y los recursos necesarios para ejecutarla sin conexión.
- Crea `Ayuda`, `Biblias`, `Himnos` e `Imagenes` con la guía de uso, el contenido inicial y los recursos gráficos. También instala `Transcripcion` cuando forma parte de la publicación.
- En el primer inicio, HosannaPro prepara `Documentos\HosannaPro` para cada usuario, con `Songs`, `Backgrounds\[Thumbnails]`, `Bibles`, `Setlists`, `Sermons` y `Subtitles`. La configuración y los registros se guardan en `%LOCALAPPDATA%\Presentador`.

## Imágenes del asistente

El panel lateral se muestra en la bienvenida y el cierre. El banner aparece en las pantallas de selección de carpeta, confirmación y progreso. Para actualizar la marca, reemplaza los BMP de `Imagenes` con las mismas dimensiones y vuelve a ejecutar `Compilar.ps1`.

La sección [Instalación y primer inicio](../Presenter/Ayuda/Guia-de-uso.html#instalacion) explica este recorrido en la guía que se abre desde **Ayuda → Guía de uso**.

## Verificar una entrega

Desde la raíz del repositorio, puedes consultar la huella SHA-256 y la firma del archivo.

```powershell
$msi = Resolve-Path -LiteralPath '.\inst\HosannaPro-x64.msi'
Get-FileHash -LiteralPath $msi.Path -Algorithm SHA256
Get-AuthenticodeSignature -FilePath $msi.Path
```

Para validar una versión antes de distribuirla, instala el MSI en una máquina virtual Windows x64 sin .NET Desktop Runtime 10 global. Abre HosannaPro desde el menú Inicio con un usuario estándar, comprueba los recursos iniciales y prueba la reparación y la desinstalación. Para probar la actualización, empieza con la última versión distribuida y comprueba que se conservan las carpetas de trabajo y la configuración del usuario. Puedes guardar un registro del instalador con `msiexec.exe /i "$($msi.Path)" /L*v "$env:TEMP\HosannaPro-instalacion.log"`.

## Deuda técnica y limitaciones

| Pendiente | Estado |
| --- | --- |
| Pruebas del ciclo de instalación | Se comprobaron la extracción del MSI y la disposición del ejecutable, el runtime y los recursos. Queda pendiente ejecutar instalación, primer inicio, reparación, actualización y desinstalación en una VM limpia. |
| Firma del paquete | El MSI actual carece de firma Authenticode. Firmarlo requiere un certificado o servicio de firma de iNextsoft. |
| Compatibilidad de Windows | Las condiciones del AIP permiten instalar en algunas versiones anteriores a las compatibles con el runtime incluido. Falta ajustar y probar las condiciones de instalación. [Compatibilidad de .NET en Windows](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions) |
| Versiones y reproducibilidad | El SDK, DevExpress y los archivos locales de transcripción afectan el contenido. Falta fijar esos insumos y establecer cómo aplicar las actualizaciones del runtime que se distribuye con la aplicación. Para publicar cambios en una versión ya entregada, aumenta la versión del producto. |

El alcance de esta revisión es el instalador de Windows.

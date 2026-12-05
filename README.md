![HosannaPro, presentador de alabanzas y pasajes bíblicos](src/Presenter/Ayuda/imagenes/portada-hosannapro.png)

# HosannaPro

Aplicación de escritorio para Windows que ayuda a preparar y proyectar alabanzas, pasajes bíblicos, avisos, imágenes y subtítulos durante cultos y otros eventos. El operador controla la salida desde la cabina. La vista de músicos puede mostrar los acordes de la diapositiva activa en una pantalla aparte.

[Guía de uso ilustrada](src/Presenter/Ayuda/Guia-de-uso.html) · [Instalar desde una distribución](#instalar-desde-una-distribución) · [Preparar el entorno de desarrollo](#preparar-el-entorno-de-desarrollo) · [Manual rápido](#manual-rápido)

## Novedades de HosannaPro 1.6.0

- **Alabanzas favoritas.** Selecciona una alabanza y pulsa la estrella. Activa **Solo favoritas** para mostrar únicamente las canciones marcadas y buscar entre ellas. Las marcas se guardan en tu perfil por archivo, de modo que dos alabanzas con el mismo título se pueden marcar por separado.
- **Buscar y preparar con el teclado.** Pulsa **F2**, escribe la búsqueda y usa **↓** o **Enter** para ir a los resultados. Usa **↑** y **↓** para elegir una canción y **Enter** para enfocar su primera estrofa. Pulsa **Enter** o **Espacio** sobre una estrofa para presentarla.
- **Búsqueda más flexible.** Las palabras del título pueden escribirse en cualquier orden. `pena cristo` encuentra **CRISTO ES LA PEÑA**. En el modo **Título y texto** también puedes buscar una frase de la letra.
- **Espacio para la letra.** Pulsa **Minimizar fondo** en **Fondos e imágenes** para ampliar **Primer plano**. Pulsa **Mostrar fondo** para recuperar el panel y su cola de imágenes.

## Instalar desde una distribución

### Instalador de Windows (MSI)

En Windows x64, abre **HosannaPro-x64.msi** y sigue el asistente. El instalador incluye .NET Desktop Runtime y crea un acceso en el menú Inicio. Al abrir **HosannaPro** por primera vez se prepara la carpeta de datos con las Biblias y los himnos incluidos.

### Distribución portable

1. Usa un equipo Windows **x64**. Si la distribución depende del runtime de Windows, instala **.NET Desktop Runtime 10 x64**. [Descarga de .NET 10](https://dotnet.microsoft.com/es-es/download/dotnet/10.0)
2. Extrae la carpeta publicada completa en una ubicación estable. Conserva junto al ejecutable los archivos DLL y las carpetas `Ayuda`, `Biblias`, `Himnos` y, si viene incluida, `Transcripcion`.
3. Abre `Presentador.exe`. En el primer inicio se preparan la carpeta de datos, el himnario inicial y las Biblias incluidas.
4. En **Configuración → Carpeta de datos**, comprueba dónde se guardará el contenido. Abre **Ayuda → Guía de uso** para consultar el manual sin conexión.
5. Si tienes un proyector, elige **Extender estas pantallas** en Windows y selecciona la salida en **Configuración → Elegir pantallas** antes de iniciar la reunión.

Una publicación autocontenida lleva su propio runtime. Puedes comprobar si un equipo tiene el runtime de escritorio instalado con `dotnet --list-runtimes`. Busca `Microsoft.WindowsDesktop.App 10.0.x`. [Instalación de .NET en Windows](https://learn.microsoft.com/dotnet/core/install/windows)

## Preparar el entorno de desarrollo

| Componente | Para qué se usa |
| --- | --- |
| Windows x64 y PowerShell | Compilar, ejecutar y probar la aplicación WinForms y WPF. |
| SDK de .NET 10 x64 | Restauración de paquetes, compilación, pruebas y publicación. |
| DevExpress WinForms 26.1 | Controles de escritorio. El proyecto referencia los ensamblados del instalador de DevExpress. |
| Visual Studio con **Desarrollo de escritorio de .NET** | Opcional. Permite abrir la solución y usar el diseñador de formularios. |
| `curl.exe` y `tar.exe` | El script de preparación del motor local de subtítulos los utiliza. |

Instala el SDK y, con el instalador unificado de DevExpress, los componentes de **Windows Forms 26.1**. Comprueba que existan los ensamblados `DevExpress.*.v26.1.dll` en `C:\Program Files\DevExpress 26.1\Components\Bin\NetCore`. [Requisitos de WinForms](https://docs.devexpress.com/WindowsForms/8092/prerequisites) · [Instalación de DevExpress](https://docs.devexpress.com/GeneralInformation/116042/installation/install-products)

Abre PowerShell en la raíz del repositorio para restaurar, compilar y ejecutar la aplicación.

```powershell
Set-Location .\src
dotnet --info
dotnet restore .\HosannaPro.sln
dotnet build .\Presenter\Presentador.csproj -c Release --no-restore
dotnet run --project .\Presenter\Presentador.csproj -c Release --no-build
```

La solución para Visual Studio se abre desde [src/HosannaPro.sln](src/HosannaPro.sln). Configura **Presentador** como proyecto de inicio. `src/NuGet.Config` apunta a NuGet.org para las dependencias públicas. Las referencias locales de DevExpress se configuran en [DevExpress.WinForms.props](src/Presenter/DevExpress.WinForms.props).

Si los ensamblados están en otra ubicación, indica la misma ruta en las operaciones de compilación, pruebas y publicación.

```powershell
$devExpressPath = 'D:\DevExpress\Components\Bin\NetCore'
dotnet build .\Presenter\Presentador.csproj -c Release "-p:DevExpressWinFormsPath=$devExpressPath"
dotnet test .\Test\CoreLibrariesTest.csproj -c Release "-p:DevExpressWinFormsPath=$devExpressPath"
```

### Preparar la transcripción local

La carga de subtítulos SRT, VTT y LRC funciona con la aplicación. Para el reconocimiento automático, prepara Whisper.cpp, FFmpeg y los modelos de voz antes de compilar o publicar.

```powershell
# Desde src
Get-Command curl.exe, tar.exe
& .\support\Install-Transcription.ps1
dotnet build .\Presenter\Presentador.csproj -c Release
```

El script descarga y verifica los archivos. También prepara las licencias y deja el motor en `src/Presenter/Transcripcion`. La compilación y la publicación incluyen esa carpeta cuando está presente. Después de preparar el motor, el reconocimiento se ejecuta en el equipo local. [Script de preparación](src/support/Install-Transcription.ps1)

### Ejecutar pruebas y preparar una distribución

Ejecuta las pruebas de escritorio en Windows desde `src`.

```powershell
dotnet test .\Test\CoreLibrariesTest.csproj -c Release
```

Este comando publica una carpeta x64 que usa el runtime del equipo.

```powershell
dotnet publish .\Presenter\Presentador.csproj -c Release -r win-x64 --self-contained false -o .\Presenter\bin\Distribucion\win-x64
```

Para incluir el runtime en la distribución, publica en otra carpeta con `--self-contained true`. Copia o comprime la carpeta de salida completa. Antes de entregarla, abre `Presentador.exe`, verifica una canción y un pasaje, y comprueba que **Ayuda → Guía de uso** abra el documento local. [Modalidades de publicación de .NET](https://learn.microsoft.com/dotnet/core/deploying/)

### Generar el instalador MSI

Desde la raíz del repositorio, ejecuta `.\src\Instalador\Compilar.ps1` para publicar HosannaPro y generar el MSI x64 con Advanced Installer. El archivo queda en **inst/HosannaPro-x64.msi**. [Proyecto, requisitos y opciones de compilación](src/Instalador/README.md)

## Manual rápido

| Tarea | Pasos |
| --- | --- |
| Elegir el monitor del público | Abre **Configuración → Elegir pantallas**. Revisa el cuadro **Vista previa** y usa **F8** para probar la salida. |
| Encontrar una alabanza habitual | Activa **Solo favoritas** y escribe parte del título o de la letra según el modo de búsqueda elegido. |
| Armar una lista de la reunión | En **Letras de alabanzas** busca una canción y pulsa **Añadir a la lista**. Ordénala y guarda con **Ctrl+S**. Las listas admiten JSON y XML `.pbpl`. |
| Presentar una canción | Selecciona una diapositiva desde **Estructura** o **Secuencia**. Usa **F7** para poner la salida en negro y **F6** para ocultarla. |
| Editar letras y acordes | Pulsa **F3** para abrir el editor. Escribe acordes como `[Lam]Canta al [Fa]Señor`. Abre **Inicio → Vista de músicos** para mostrarlos en una ventana independiente. |
| Presentar un pasaje | En **Biblia** elige una edición, escribe una referencia como `Juan 3:16-18` y pulsa **Proyectar**. **Preparar** conserva el pasaje en la cola de la sesión. |
| Añadir una edición bíblica | Usa **Biblia → Descargar** para elegir una edición en línea. También puedes importar archivos compatibles con Zefania, OSIS o USFX. |
| Cambiar un fondo | Usa el panel **Fondos e imágenes** o el botón **Fondo** en Biblia. Los controles de la vista previa ajustan la duración de las transiciones. |
| Proyectar avisos o una cuenta regresiva | En **Comunicación** escribe un aviso y elige **Presentar**. En **Multimedia → Cuenta regresiva** configura la duración. |
| Sincronizar audio y subtítulos | En **Multimedia**, abre un audio o usa **Analizar carpeta**. HosannaPro reutiliza los subtítulos asociados o ya generados para ese audio. Si hace falta, analiza los archivos pendientes. |

La [guía de uso ilustrada](src/Presenter/Ayuda/Guia-de-uso.html) incluye ejemplos, atajos y un apartado de diagnóstico. Si consultas el código desde GitHub, abre la guía desde una copia local del repositorio para que el navegador encuentre las imágenes.

## Capturas

**Ventana principal**  
![Biblioteca, lista de canciones, paneles de proyección y barra de estado](src/Presenter/Ayuda/imagenes/ventana-principal.png)

**Editor con acordes**  
![Editor con estructura de la canción y una letra escrita con acordes](src/Presenter/Ayuda/imagenes/editor-canciones.png)

**Biblia**  
![Selector de ediciones, búsqueda por referencia y vista previa de un pasaje](src/Presenter/Ayuda/imagenes/biblia.png)

**Multimedia**  
![Ribbon Multimedia y líneas de un archivo de subtítulos de demostración](src/Presenter/Ayuda/imagenes/multimedia.png)

**Identidad del producto**  
[Pantalla de carga](src/Presenter/Ayuda/imagenes/inicio.png) · [Acerca de HosannaPro](src/Presenter/Ayuda/imagenes/acerca-de.png)

## Datos, respaldo y diagnóstico

Desde **Configuración → Directorios** puedes llegar a la biblioteca y a las carpetas de trabajo. La ruta predeterminada es `Documentos\HosannaPro`. En el primer inicio se crean las carpetas de la tabla. Las rutas personalizadas se conservan.

| Ubicación | Contenido |
| --- | --- |
| `Songs` | Canciones y datos de sus diapositivas. |
| `Backgrounds` | Fondos e imágenes de la biblioteca. |
| `Setlists` | Ubicación de trabajo para listas nuevas. El diálogo de guardado permite elegir otras. |
| `Bibles` | Ediciones que se descargan o importan. |
| `Sermons` | Carpeta de trabajo para audios que se reproducen o analizan. |
| `Subtitles` | Archivos SRT generados o guardados desde el programa. |
| `%LOCALAPPDATA%\Presentador\configuracion.sqlite3` | Preferencias y alabanzas favoritas del usuario. |
| `%LOCALAPPDATA%\Presentador\Registros` | Registros de actividad y errores. Abre el registro desde **Ayuda**. |

Para respaldar el contenido, copia la carpeta de datos. Para respaldar la configuración, usa **Configuración → Guardar copia de configuración**. En **Biblioteca → Mantenimiento de la biblioteca** puedes localizar canciones con títulos duplicados o archivos que no pudieron leerse.

## Estructura del código

| Proyecto | Responsabilidad |
| --- | --- |
| [Presenter](src/Presenter) | Aplicación WinForms, proyección WPF, integración de escritorio, recursos visuales y guía. |
| [Application](src/Application) | Casos de uso y contratos para bibliotecas, persistencia y formato. |
| [Domain](src/Domain) | Modelos de canciones, listas, Biblias y formato de presentación. |
| [Infrastructure](src/Infrastructure) | Lectura y escritura de formatos, SQLite y descargas bíblicas. |
| [Test](src/Test) | Pruebas de persistencia, proyección y flujos del escritorio. |

## Créditos y licencia

**HosannaPro** es la edición de **iNextsoft**, desarrollada por **Ing. Rogger David Mera Obaco**. El código se distribuye bajo la GNU GPL v2 o posterior. Las ediciones bíblicas conservan los avisos de sus fuentes. [Avisos de autoría](src/Presenter/NOTICE) · [Licencia](src/Presenter/COPYING) · [Procedencia de la Reina-Valera 1909](src/Presenter/Biblias/Origen-Reina-Valera-1909.txt) · [Procedencia de la Reina-Valera Gómez 2023](src/Presenter/Biblias/Origen-Reina-Valera-Gomez-2023.txt)

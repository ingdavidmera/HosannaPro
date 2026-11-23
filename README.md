# Presentador

Presentador es una aplicación de escritorio para Windows que ayuda a preparar y proyectar alabanzas, pasajes bíblicos, anuncios e imágenes durante cultos y otros eventos. El operador organiza el contenido en el equipo de control y decide qué aparece en la pantalla del público.

## Qué puedes hacer

- **Preparar canciones.** Crea, importa y edita letras por estrofas y coros. Ajusta el orden, el fondo y el formato de cada canción. Guarda los cambios, una copia o todos los documentos abiertos.
- **Organizar una reunión.** Busca canciones en la biblioteca y ordénalas en una lista reutilizable. Puedes elegir JSON (`.json`) o XML (`.pbpl`) como formato preferido para las listas. JSON facilita la lectura y edición manual. XML conserva la compatibilidad con listas existentes.
- **Proyectar en vivo.** Muestra letras, versículos, imágenes y texto libre con vista previa, transiciones y oscurecimiento. Presentador detecta los monitores y adapta la salida a la resolución del monitor de proyección. Si solo hay una pantalla, puede usar la principal.
- **Consultar Biblias.** Busca un pasaje por libro, capítulo y versículo. La aplicación incluye la Reina-Valera 1909 de dominio público y admite la importación de archivos XML compatibles con Zefania, OSIS y USFX. También ofrece acceso a la edición moderna en el sitio de la Sociedad Bíblica Trinitaria. [Procedencia de la Reina-Valera 1909](src/Presenter/Biblias/Origen-Reina-Valera-1909.txt) · [Reina-Valera SBT](https://www.reinavalera.online/app/)
- **Mantener la biblioteca.** Revisa títulos duplicados y archivos que no pudieron cargarse. Abre las canciones desde el diagnóstico para corregirlas en el editor.

## Capturas

Las imágenes se renderizaron con la aplicación y datos de demostración.

**Ventana principal.** Biblioteca de canciones, lista de la reunión y controles de proyección con datos de ejemplo.

![Ventana principal de Presentador con la biblioteca y la lista de una reunión de ejemplo](src/Imgenes/vista-principal.png)

**Editor de canciones.** Edición de la letra y su distribución en estrofas, coros y diapositivas.

![Editor de Presentador con las partes y la letra de una canción de ejemplo](src/Imgenes/editor-canciones.png)

## Cómo iniciar

Para compilar desde el código, instala el **SDK de .NET 10** en Windows. Si vas a ejecutar una compilación que requiere el entorno de ejecución de Windows, instala el **.NET Desktop Runtime 10**. [Descarga oficial de .NET 10](https://dotnet.microsoft.com/es-es/download/dotnet/10.0)

Ejecuta estos comandos en PowerShell desde la raíz del repositorio.

```powershell
cd src
dotnet restore Presentador.sln --packages packages/.nuget
dotnet run --project Presenter/Presentador.csproj --no-restore
```

Ejecuta las pruebas de la solución desde `src`.

```powershell
dotnet test Presentador.sln -c Release --no-restore
```

### Configuración y registros

- **Preferencias.** SQLite almacena la configuración en `%LOCALAPPDATA%\Presentador\configuracion.sqlite3`. Desde **Configuración** puedes elegir el formato de las listas y exportar una copia de los ajustes.
- **Diagnóstico.** Serilog registra actividad y excepciones en `%LOCALAPPDATA%\Presentador\Registros\presentador-*.log`. El menú **Ayuda** permite acceder a los registros desde el programa.

## Arquitectura

La solución usa .NET 10 y separa las responsabilidades en cuatro proyectos. [Tablero editable en FigJam](https://www.figma.com/board/WnN71vHglkjDIFzhCWHQQG)

```mermaid
flowchart LR
    subgraph presentador["Presentador para Windows"]
        desktop["Presentación · WinForms y WPF"]
        app["Aplicación · casos de uso y contratos"]
        domain["Dominio · canciones, listas y Biblias"]
        adapters["Infraestructura · persistencia"]
    end
    screen["Monitor de proyección"]
    files[("Canciones, listas y Biblias")]
    sqlite[("Configuración SQLite")]
    logs[("Registros de Serilog")]
    desktop -->|"Usa casos de uso"| app
    desktop -->|"Configura adaptadores"| adapters
    app -->|"Usa modelos"| domain
    adapters -->|"Implementa contratos"| app
    adapters -->|"Usa modelos"| domain
    adapters -->|"Lee y guarda"| files
    adapters -->|"Lee y guarda"| sqlite
    desktop -->|"Proyecta"| screen
    desktop -->|"Registra actividad"| logs
```

| Proyecto | Responsabilidad |
| --- | --- |
| [Dominio](src/Domain) | Modelos de canciones, listas de presentación y Biblias. |
| [Aplicación](src/Application) | Casos de uso y contratos de persistencia y formato de diapositivas. |
| [Infraestructura](src/Infrastructure) | Adaptadores para leer y escribir archivos y almacenar las preferencias en SQLite. |
| [Presentación](src/Presenter) | Interfaz WinForms, proyección WPF, detección de pantallas y configuración de Serilog. |

Las interfaces de servicio documentan sus capacidades mediante comentarios XML en español. [Contratos de persistencia](src/Application/Persistence) · [Contratos de proyección](src/Application/Projection)

## Línea de tiempo

Los hitos describen la evolución del proyecto desde el código original hasta las capacidades de la edición actual. [Línea de tiempo editable en FigJam](https://www.figma.com/board/WnN71vHglkjDIFzhCWHQQG)

```mermaid
flowchart LR
    upstream["PraiseBase Presenter · origen del código"]
    local["Adaptación iNextsoft · interfaz en español"]
    architecture[".NET 10 · arquitectura limpia"]
    persistence["SQLite, JSON y XML · persistencia local"]
    current["Edición actual · proyección adaptable y biblioteca bíblica"]
    upstream --> local --> architecture --> persistence --> current
```

## Créditos y derechos

**iNextsoft** identifica la edición en español que se muestra en la ventana principal. La atribución a iNextsoft en este README corresponde a esa edición y a sus aportes propios. [Nombre de la edición en la interfaz](src/Presenter/Presenter/MainWindow.resx)

El código base procede de **PraiseBase Presenter**. Los avisos heredados acreditan a PraiseBase.org y conservan los términos de la GNU General Public License en los archivos que los incluyen. Las traducciones bíblicas y otros contenidos conservan los avisos y condiciones de sus respectivas fuentes. [Proyecto original](https://github.com/PraiseBase-Presenter/PraiseBase-Presenter) · [Aviso de autoría heredado](src/Presenter/Properties/AssemblyInfo.cs) · [Ejemplo de cabecera de licencia](src/Domain/Model/Song/Song.cs)

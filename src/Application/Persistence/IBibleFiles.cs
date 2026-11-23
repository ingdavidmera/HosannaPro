using System.Collections.Generic;
using Presentador.Model.Bible;

namespace Presentador.Persistence;

/// <summary>
/// Localiza, carga e incorpora traducciones a la biblioteca bíblica local.
/// </summary>
public interface IBibleFiles
{
    /// <summary>Devuelve las rutas de los archivos bíblicos compatibles en el directorio indicado.</summary>
    List<string> List(string directory);
    /// <summary>Lee los datos que identifican una traducción sin cargar sus versículos.</summary>
    Bible ReadMetadata(string path);
    /// <summary>Carga los libros, capítulos y versículos en la instancia de la traducción indicada.</summary>
    void LoadContent(string path, Bible bible);
    /// <summary>Valida un archivo bíblico e incorpora una copia en el directorio de la biblioteca.</summary>
    void Import(string source, string directory);
}

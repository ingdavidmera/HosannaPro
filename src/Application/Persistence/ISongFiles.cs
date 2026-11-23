using System.Collections.Generic;
using Presentador.Model.Song;

namespace Presentador.Persistence;

/// <summary>
/// Coordina el acceso a una biblioteca de canciones mediante los adaptadores de archivo disponibles.
/// </summary>
public interface ISongFiles
{
    /// <summary>Enumera las rutas de canciones en el directorio de la biblioteca y sus subdirectorios.</summary>
    IReadOnlyList<string> List(string directory);
    /// <summary>Selecciona el adaptador que reconoce el archivo indicado.</summary>
    ISongFilePlugin Resolve(string path);
    /// <summary>Guarda la canción en la ruta indicada con el adaptador de escritura elegido.</summary>
    void Save(Song song, string path, ISongFilePlugin format);
    /// <summary>Adaptadores que pueden guardar canciones.</summary>
    IReadOnlyList<ISongFilePlugin> Writers { get; }
    /// <summary>Adaptadores disponibles para importar archivos a la biblioteca.</summary>
    IReadOnlyList<ISongFilePlugin> Importers { get; }
}

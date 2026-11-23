using Presentador.Model;

namespace Presentador.Persistence;

/// <summary>
/// Lee y guarda listas de presentación. El adaptador de archivos selecciona el formato por extensión.
/// </summary>
public interface ISetlistStore
{
    /// <summary>Recupera la lista con sus elementos en el orden guardado.</summary>
    Setlist Read(string path);
    /// <summary>Guarda la lista y su secuencia de elementos en la ruta indicada.</summary>
    void Write(string path, Setlist setlist);
}

using System.Collections.Generic;
using Presentador.Model.Song;

namespace Presentador.Persistence
{
    /// <summary>Convierte archivos de un formato de origen en canciones del dominio.</summary>
    public interface ISongImporter
    {
        /// <summary>Extrae las canciones del archivo indicado para incorporarlas a la biblioteca.</summary>
        List<Song> ImportFromFile(string path);
    }
}

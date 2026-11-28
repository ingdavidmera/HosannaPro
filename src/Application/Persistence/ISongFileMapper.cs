using Presentador.Model.Song;

namespace Presentador.Persistence
{
    /// <summary>Convierte canciones entre el modelo de dominio y una representación de archivo.</summary>
    /// <typeparam name="T">Tipo que representa la canción en el formato de intercambio.</typeparam>
    public interface ISongFileMapper<in T> where T : ISongFile
    {
        /// <summary>Crea una canción del dominio a partir de los datos del archivo.</summary>
        Song Map(T source);
        /// <summary>Copia la canción del dominio a la representación de destino para su escritura.</summary>
        void Map(Song song, T target);
    }
}

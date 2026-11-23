using Presentador.Model.Song;

namespace Presentador.Persistence
{
    /// <summary>Expone las capacidades de un formato de canción para el catálogo de adaptadores.</summary>
    public interface ISongFilePlugin
    {
        /// <summary>Lee el archivo y convierte su contenido en una canción del dominio.</summary>
        /// <param name="filePath">Ruta del archivo de canción.</param>
        Song Load(string filePath);

        /// <summary>Lee el título del archivo para mostrarlo en el catálogo.</summary>
        string ReadTitle(string filePath);

        /// <summary>Indica si el adaptador reconoce el archivo indicado.</summary>
        bool IsFileSupported(string filePath);

        /// <summary>Devuelve la prioridad que se usa al ordenar los adaptadores.</summary>
        int LoadingOrder();

        /// <summary>Devuelve la extensión asociada al formato del adaptador.</summary>
        string GetFileExtension();

        /// <summary>Devuelve el nombre con el que se presenta el formato al usuario.</summary>
        string GetFileTypeDescription();

        /// <summary>Indica si el adaptador puede guardar canciones en este formato.</summary>
        bool IsWritingSupported();

        /// <summary>Indica si el adaptador está disponible para importar canciones a la biblioteca.</summary>
        bool IsImportSupported();

        /// <summary>Guarda una canción en el formato del adaptador cuando admite escritura.</summary>
        /// <param name="sng">Canción del dominio que se guardará.</param>
        /// <param name="filePath">Ruta del archivo de destino.</param>
        void Save(Song sng, string filePath);
    }
}

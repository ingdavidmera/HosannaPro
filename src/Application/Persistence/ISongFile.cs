namespace Presentador.Persistence
{
    /// <summary>Representa una canción en el formato de un archivo de intercambio.</summary>
    public interface ISongFile
    {
        /// <summary>Devuelve el título contenido en la representación del archivo.</summary>
        string GetTitle();
    }
}

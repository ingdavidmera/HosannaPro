using System.Collections.Generic;

namespace Presentador.Persistence;

/// <summary>
/// Persiste las preferencias del usuario como pares de clave y valor y permite respaldarlas.
/// </summary>
public interface IUserSettingsStore
{
    /// <summary>Recupera todas las preferencias almacenadas con sus valores serializados.</summary>
    IReadOnlyDictionary<string, string> ReadAll();
    /// <summary>Inserta o actualiza las preferencias provistas por clave y conserva las demás.</summary>
    void Write(IReadOnlyDictionary<string, string> settings);
    /// <summary>Crea una copia del almacenamiento de preferencias en la ruta indicada.</summary>
    void Backup(string destination);
}

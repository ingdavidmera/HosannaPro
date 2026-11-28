using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Presentador.Persistence;

public sealed class SqliteUserSettingsStore : IUserSettingsStore
{
    private readonly string _databasePath;

    public SqliteUserSettingsStore(string databasePath)
    {
        _databasePath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath));

        using var connection = Open(_databasePath);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version";
        var version = (long)command.ExecuteScalar();
        if (version > 1)
            throw new InvalidDataException("La configuración de SQLite pertenece a una versión más reciente.");

        if (version == 0)
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS ajustes (nombre TEXT PRIMARY KEY NOT NULL, valor TEXT);
                PRAGMA user_version = 1;
                """;
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyDictionary<string, string> ReadAll()
    {
        var settings = new Dictionary<string, string>(StringComparer.Ordinal);
        using var connection = Open(_databasePath, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT nombre, valor FROM ajustes";
        using var reader = command.ExecuteReader();
        while (reader.Read())
            settings.Add(reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1));

        return settings;
    }

    public void Write(IReadOnlyDictionary<string, string> settings)
    {
        if (settings.Count == 0)
            return;

        using var connection = Open(_databasePath, SqliteOpenMode.ReadWrite);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT OR REPLACE INTO ajustes (nombre, valor) VALUES ($nombre, $valor)";
        var name = command.Parameters.Add("$nombre", SqliteType.Text);
        var value = command.Parameters.Add("$valor", SqliteType.Text);
        foreach (var setting in settings)
        {
            name.Value = setting.Key;
            value.Value = (object)setting.Value ?? DBNull.Value;
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public void Backup(string destination)
    {
        destination = Path.GetFullPath(destination);
        if (string.Equals(destination, _databasePath, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Elige un archivo diferente al de la configuración activa.");

        var temporary = Path.Combine(Path.GetDirectoryName(destination), Path.GetRandomFileName());
        try
        {
            using (var source = Open(_databasePath, SqliteOpenMode.ReadOnly))
            using (var copy = Open(temporary))
                source.BackupDatabase(copy);

            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static SqliteConnection Open(string path, SqliteOpenMode mode = SqliteOpenMode.ReadWriteCreate)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = mode,
            Pooling = false,
            DefaultTimeout = 4
        }.ToString());
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}

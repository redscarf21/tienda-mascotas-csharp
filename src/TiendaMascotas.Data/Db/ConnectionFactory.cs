using Microsoft.Data.Sqlite;

namespace TiendaMascotas.Data.Db;

public class ConnectionFactory
{
    private readonly string _connectionString;

    /// <param name="timeoutSeconds">Cuánto esperar si otra conexión tiene la base ocupada.</param>
    public ConnectionFactory(string databasePath, int timeoutSeconds = 30)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            DefaultTimeout = timeoutSeconds,
            // Sin pool, el archivo queda libre al cerrar la conexión.
            Pooling = false
        }.ToString();
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        try
        {
            connection.Open();
            // SQLite pide activar las claves foráneas en cada conexión.
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA foreign_keys = ON;";
            command.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}

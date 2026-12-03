using System.Globalization;

namespace TiendaMascotas.Data.Db;

public class DatabaseInitializer(ConnectionFactory connections)
{
    private const int ExpectedTables = 6;

    /// <summary>Crea las tablas y los datos de ejemplo solo si la base está vacía.</summary>
    public void Initialize(DateOnly today)
    {
        using var connection = connections.Open();
        using var transaction = connection.BeginTransaction();

        using var count = connection.CreateCommand();
        count.Transaction = transaction;
        count.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
        var tables = Convert.ToInt32(count.ExecuteScalar());

        if (tables == ExpectedTables)
            return;
        if (tables != 0)
            throw new InvalidOperationException($"Se esperaban {ExpectedTables} tablas y hay {tables}.");

        foreach (var script in new[] { "schema.sql", "seed.sql" })
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = ReadScript(script);
            if (script == "seed.sql")
                command.Parameters.AddWithValue("@hoy", today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    // Los scripts van dentro de la DLL, así no dependen de la carpeta de ejecución.
    private static string ReadScript(string name)
    {
        using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"No se encontró el script {name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Tests;

/// <summary>Base temporal con los datos de ejemplo y una fecha fija. Se borra al terminar la prueba.</summary>
public sealed class TestDatabase : IDisposable
{
    public static readonly DateOnly Today = new(2026, 12, 3);

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"tienda-{Guid.NewGuid():N}.db");

    public ConnectionFactory Connections { get; }

    public TestDatabase()
    {
        Connections = new ConnectionFactory(_path);
        new DatabaseInitializer(Connections).Initialize(Today);
    }

    public long Scalar(string sql)
    {
        using var connection = Connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    public string Text(string sql)
    {
        using var connection = Connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar()) ?? "";
    }

    public void Execute(string sql)
    {
        using var connection = Connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public void Dispose() => File.Delete(_path);
}

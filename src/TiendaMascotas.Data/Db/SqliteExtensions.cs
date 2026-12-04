using System.Globalization;
using Microsoft.Data.Sqlite;

namespace TiendaMascotas.Data.Db;

internal static class SqliteExtensions
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string DateTimeFormat = "yyyy-MM-dd'T'HH:mm:ss";

    // Códigos de error extendidos de SQLite.
    private const int UniqueViolation = 2067;
    private const int ForeignKeyViolation = 787;

    /// <summary>Crea un comando con sus parámetros. Nunca se concatenan valores en el SQL.</summary>
    public static SqliteCommand Command(
        this SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        // CreateCommand asocia la transacción abierta en la conexión, si la hay.
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    public static int Run(
        this SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.Command(sql, parameters);
        return command.ExecuteNonQuery();
    }

    public static long Scalar(
        this SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.Command(sql, parameters);
        return Convert.ToInt64(command.ExecuteScalar());
    }

    public static string ToSql(this DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static string ToSql(this DateTime date) => date.ToString(DateTimeFormat, CultureInfo.InvariantCulture);

    public static DateOnly ToDate(string text) =>
        DateOnly.ParseExact(text, DateFormat, CultureInfo.InvariantCulture);

    public static DateTime ToDateTime(string text) =>
        DateTime.ParseExact(text, DateTimeFormat, CultureInfo.InvariantCulture);

    /// <summary>Primer y último segundo del día, para filtrar por fecha_hora con su índice.</summary>
    public static (string, object?)[] DayRange(this DateOnly date) =>
    [
        ("@desde", date.ToDateTime(TimeOnly.MinValue).ToSql()),
        ("@hasta", date.ToDateTime(TimeOnly.MaxValue).ToSql())
    ];

    public static bool IsDuplicate(this SqliteException error) =>
        error.SqliteExtendedErrorCode == UniqueViolation;

    public static bool IsForeignKey(this SqliteException error) =>
        error.SqliteExtendedErrorCode == ForeignKeyViolation;
}

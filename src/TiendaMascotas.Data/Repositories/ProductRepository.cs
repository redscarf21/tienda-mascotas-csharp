using Microsoft.Data.Sqlite;
using TiendaMascotas.Core;
using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Data.Repositories;

public class ProductRepository(ConnectionFactory connections) : IProductRepository, IAlertRepository
{
    private const string SelectProducts = """
        SELECT p.id, p.codigo, p.nombre, p.presentacion, p.categoria_id, c.nombre,
               p.precio_centimos, p.stock, p.stock_minimo, p.fecha_vencimiento, p.activo
        FROM productos p
        JOIN categorias c ON c.id = p.categoria_id

        """;

    public IReadOnlyList<Product> GetActive() =>
        Query(SelectProducts + "WHERE p.activo = 1 ORDER BY p.codigo;");

    // instr busca el texto tal cual; con LIKE, los símbolos % y _ serían comodines.
    public IReadOnlyList<Product> SearchActive(string text) =>
        Query(SelectProducts + """
            WHERE p.activo = 1
              AND (instr(lower(p.codigo), lower(@texto)) > 0 OR instr(lower(p.nombre), lower(@texto)) > 0)
            ORDER BY p.codigo;
            """, ("@texto", text));

    public ProductPage GetPage(string? text, bool includeInactive, int page, int size)
    {
        const string filter = """
            WHERE (@inactivos = 1 OR p.activo = 1)
              AND (@texto IS NULL OR instr(lower(p.codigo), lower(@texto)) > 0 OR instr(lower(p.nombre), lower(@texto)) > 0)

            """;
        (string, object?)[] parameters = [("@inactivos", includeInactive ? 1 : 0), ("@texto", text)];

        using var connection = connections.Open();
        // Una sola transacción, para que el total corresponda a la página.
        using var transaction = connection.BeginTransaction(deferred: true);
        var total = connection.Scalar("SELECT COUNT(*) FROM productos p " + filter, parameters);
        var items = Query(connection, SelectProducts + filter + "ORDER BY p.codigo LIMIT @tamano OFFSET @salto;",
            [.. parameters, ("@tamano", size), ("@salto", (page - 1L) * size)]);
        return new ProductPage(items, (int)total);
    }

    public Product? GetById(long id) =>
        Query(SelectProducts + "WHERE p.id = @id;", ("@id", id)).SingleOrDefault();

    public Product? GetByCode(string code) =>
        Query(SelectProducts + "WHERE p.codigo = @codigo;", ("@codigo", code)).SingleOrDefault();

    public long Add(Product product)
    {
        using var connection = connections.Open();
        try
        {
            return connection.Scalar("""
                INSERT INTO productos
                    (codigo, nombre, presentacion, categoria_id, precio_centimos, stock, stock_minimo, fecha_vencimiento)
                VALUES (@codigo, @nombre, @presentacion, @categoria, @precio, 0, @minimo, @vence)
                RETURNING id;
                """, Values(product));
        }
        catch (SqliteException error) when (error.IsDuplicate())
        {
            throw Duplicate(product.Code);
        }
    }

    // No toca el stock: ese solo cambia con movimientos.
    public bool Update(Product product)
    {
        using var connection = connections.Open();
        try
        {
            return connection.Run("""
                UPDATE productos
                SET codigo = @codigo, nombre = @nombre, presentacion = @presentacion, categoria_id = @categoria,
                    precio_centimos = @precio, stock_minimo = @minimo, fecha_vencimiento = @vence
                WHERE id = @id AND activo = 1;
                """, [.. Values(product), ("@id", product.Id)]) == 1;
        }
        catch (SqliteException error) when (error.IsDuplicate())
        {
            throw Duplicate(product.Code);
        }
    }

    public bool Deactivate(long id)
    {
        using var connection = connections.Open();
        return connection.Run("UPDATE productos SET activo = 0 WHERE id = @id AND activo = 1;", ("@id", id)) == 1;
    }

    public IReadOnlyList<Product> GetLowStock() =>
        Query(SelectProducts + "WHERE p.activo = 1 AND p.stock <= p.stock_minimo ORDER BY p.codigo;");

    // Las fechas yyyy-MM-dd se ordenan bien como texto. NULL no cumple la comparación.
    public IReadOnlyList<Product> GetExpiringUntil(DateOnly limit) =>
        Query(SelectProducts + """
            WHERE p.activo = 1 AND p.fecha_vencimiento <= @limite
            ORDER BY p.fecha_vencimiento, p.codigo;
            """, ("@limite", limit.ToSql()));

    private static (string, object?)[] Values(Product product) =>
    [
        ("@codigo", product.Code),
        ("@nombre", product.Name),
        ("@presentacion", product.Presentation),
        ("@categoria", product.CategoryId),
        ("@precio", product.PriceCents),
        ("@minimo", product.MinStock),
        ("@vence", product.ExpirationDate?.ToSql())
    ];

    private List<Product> Query(string sql, params (string, object?)[] parameters)
    {
        using var connection = connections.Open();
        return Query(connection, sql, parameters);
    }

    private static List<Product> Query(SqliteConnection connection, string sql, params (string, object?)[] parameters)
    {
        using var command = connection.Command(sql, parameters);
        using var reader = command.ExecuteReader();
        var result = new List<Product>();
        while (reader.Read())
        {
            result.Add(new Product
            {
                Id = reader.GetInt64(0),
                Code = reader.GetString(1),
                Name = reader.GetString(2),
                Presentation = reader.IsDBNull(3) ? null : reader.GetString(3),
                CategoryId = reader.GetInt64(4),
                CategoryName = reader.GetString(5),
                PriceCents = reader.GetInt64(6),
                Stock = reader.GetInt32(7),
                MinStock = reader.GetInt32(8),
                ExpirationDate = reader.IsDBNull(9) ? null : SqliteExtensions.ToDate(reader.GetString(9)),
                IsActive = reader.GetInt64(10) == 1
            });
        }
        return result;
    }

    private static ConflictException Duplicate(string code) =>
        new($"Ya existe un producto con el código {code}.");
}

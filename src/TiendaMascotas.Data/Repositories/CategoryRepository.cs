using Microsoft.Data.Sqlite;
using TiendaMascotas.Core;
using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Data.Repositories;

public class CategoryRepository(ConnectionFactory connections) : ICategoryRepository
{
    public IReadOnlyList<Category> GetAll()
    {
        using var connection = connections.Open();
        using var command = connection.Command("SELECT id, nombre FROM categorias ORDER BY id;");
        using var reader = command.ExecuteReader();
        var result = new List<Category>();
        while (reader.Read())
            result.Add(new Category(reader.GetInt64(0), reader.GetString(1)));
        return result;
    }

    public long Add(string name)
    {
        using var connection = connections.Open();
        try
        {
            return connection.Scalar(
                "INSERT INTO categorias (nombre) VALUES (@nombre) RETURNING id;", ("@nombre", name));
        }
        catch (SqliteException error) when (error.IsDuplicate())
        {
            throw Duplicate(name);
        }
    }

    public bool Rename(long id, string name)
    {
        using var connection = connections.Open();
        try
        {
            return connection.Run(
                "UPDATE categorias SET nombre = @nombre WHERE id = @id;", ("@nombre", name), ("@id", id)) == 1;
        }
        catch (SqliteException error) when (error.IsDuplicate())
        {
            throw Duplicate(name);
        }
    }

    public bool Delete(long id)
    {
        using var connection = connections.Open();
        try
        {
            return connection.Run("DELETE FROM categorias WHERE id = @id;", ("@id", id)) == 1;
        }
        catch (SqliteException error) when (error.IsForeignKey())
        {
            throw new BusinessException("No se puede eliminar: la categoría tiene productos.");
        }
    }

    private static BusinessException Duplicate(string name) =>
        new($"Ya existe una categoría llamada {name}.");
}

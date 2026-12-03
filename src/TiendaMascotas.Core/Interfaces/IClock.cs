namespace TiendaMascotas.Core.Interfaces;

/// <summary>Permite usar una fecha fija en las pruebas.</summary>
public interface IClock
{
    DateTime Now { get; }
}

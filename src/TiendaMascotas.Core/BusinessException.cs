namespace TiendaMascotas.Core;

/// <summary>Una regla de negocio no se cumple. El mensaje está escrito para el usuario.</summary>
public class BusinessException(string message) : Exception(message);

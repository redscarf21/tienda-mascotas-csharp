namespace TiendaMascotas.Core;

/// <summary>Una regla de negocio no se cumple. El mensaje está escrito para el usuario.</summary>
public class BusinessException(string message) : Exception(message);

/// <summary>Lo que se pide no existe.</summary>
public class NotFoundException(string message) : BusinessException(message);

/// <summary>La operación choca con el estado actual, por ejemplo un código repetido.</summary>
public class ConflictException(string message) : BusinessException(message);

using TiendaMascotas.Core.Interfaces;

namespace TiendaMascotas.Tests;

public class FixedClock : IClock
{
    public DateTime Now { get; set; } = TestDatabase.Today.ToDateTime(new TimeOnly(10, 30));
}

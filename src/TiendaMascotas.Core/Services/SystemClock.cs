using TiendaMascotas.Core.Interfaces;

namespace TiendaMascotas.Core.Services;

public class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}

public static class ClockExtensions
{
    public static DateOnly Today(this IClock clock) => DateOnly.FromDateTime(clock.Now);
}

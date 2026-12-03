using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Interfaces;

public interface IReportRepository
{
    DailyReport GetDaily(DateOnly date);
}

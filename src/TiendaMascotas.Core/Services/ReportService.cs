using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class ReportService(IReportRepository reports, IClock clock)
{
    public DailyReport GetToday() => reports.GetDaily(clock.Today());

    public DailyReport GetDaily(DateOnly date) => reports.GetDaily(date);
}

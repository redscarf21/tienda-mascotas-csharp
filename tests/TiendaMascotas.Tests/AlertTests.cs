using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Tests;

public sealed class AlertTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FixedClock _clock = new();
    private readonly AlertService _alerts;

    public AlertTests() => _alerts = new AlertService(new ProductRepository(_db.Connections), _clock);

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Stock_bajo_devuelve_exactamente_los_esperados() =>
        Assert.Equal(["ACC-002", "ACC-004", "ALI-002", "ALI-006"], _alerts.GetLowStock().Select(p => p.Code));

    [Fact]
    public void Vencimientos_devuelve_exactamente_los_esperados()
    {
        var products = _alerts.GetExpiredOrExpiring();

        // ALI-002 vence en 30 días y entra; ALI-003 vence en 31 y no.
        Assert.Equal(["ALI-006", "ALI-005", "ALI-004", "ALI-007", "ALI-002"], products.Select(p => p.Code));
        Assert.Equal(["ALI-006", "ALI-005"], products.Where(_alerts.IsExpired).Select(p => p.Code));
    }

    [Fact]
    public void Al_dia_siguiente_entra_el_que_vencia_en_31_dias()
    {
        _clock.Now = _clock.Now.AddDays(1);

        Assert.Contains(_alerts.GetExpiredOrExpiring(), p => p.Code == "ALI-003");
    }

    [Fact]
    public void Los_inactivos_y_los_productos_sin_fecha_no_aparecen()
    {
        _db.Execute("UPDATE productos SET activo = 0 WHERE codigo IN ('ALI-006', 'ACC-004')");
        _clock.Now = _clock.Now.AddYears(50);

        Assert.DoesNotContain(_alerts.GetLowStock(), p => p.Code == "ACC-004");
        Assert.DoesNotContain(_alerts.GetExpiredOrExpiring(), p => p.Code == "ALI-006" || p.ExpirationDate is null);
        Assert.Equal(7, _alerts.GetExpiredOrExpiring().Count);
    }
}

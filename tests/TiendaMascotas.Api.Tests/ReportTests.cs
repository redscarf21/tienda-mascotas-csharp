using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Db;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Api.Tests;

/// <summary>Alertas, reportes y cierres. Los resultados se comparan con los servicios que usa la consola.</summary>
public sealed class ReportTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;
    private readonly ConnectionFactory _connections;
    private readonly IClock _clock = new Clock();

    public ReportTests()
    {
        _client = _factory.CreateClient();
        _connections = new ConnectionFactory(_factory.DatabasePath);
    }

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> Post(string url, string body) =>
        _client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));

    private async Task Sell(string method, string? received, params (string Code, int Quantity)[] items)
    {
        var list = string.Join(',', items.Select(item => $$"""{"codigo":"{{item.Code}}","cantidad":{{item.Quantity}}}"""));
        var response = await Post("/api/ventas", $$"""{"metodoPago":"{{method}}","montoRecibido":{{received ?? "null"}},"items":[{{list}}]}""");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private Task<JsonElement> Get(string url) => _client.GetFromJsonAsync<JsonElement>(url);

    private async Task<JsonElement> Problem(HttpResponseMessage response, HttpStatusCode expected, string field)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        if (field.Length > 0)
            Assert.EndsWith(field, Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
        return problem;
    }

    private Task<HttpResponseMessage> Close(string initial, string counted) =>
        Post("/api/cierres-caja", $$"""{"efectivoInicial":{{initial}},"efectivoContado":{{counted}}}""");

    private static List<string> Codes(JsonElement list) =>
        [.. list.EnumerateArray().Select(product => product.GetProperty("codigo").GetString()!)];

    private void Run(string sql)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    [Fact]
    public async Task Stock_bajo_coincide_con_la_consola()
    {
        var api = await Get("/api/alertas/stock-bajo");

        var console = new AlertService(new ProductRepository(_connections), _clock).GetLowStock();
        Assert.Equal(["ACC-002", "ACC-004", "ALI-002", "ALI-006"], Codes(api));
        Assert.Equal(console.Select(product => product.Code), Codes(api));
        Assert.Equal(0, api[1].GetProperty("stock").GetInt32());
        Assert.Equal("9.50", api[1].GetProperty("precio").GetRawText());
    }

    [Fact]
    public async Task Stock_bajo_cambia_con_una_entrada_y_omite_los_inactivos()
    {
        await Post("/api/productos/11/entradas", """{"cantidad":5}""");
        await _client.DeleteAsync("/api/productos/6");

        Assert.Equal(["ACC-002", "ALI-002"], Codes(await Get("/api/alertas/stock-bajo")));
    }

    [Fact]
    public async Task Por_vencer_coincide_con_la_consola_y_marca_los_vencidos()
    {
        var api = await Get("/api/alertas/por-vencer");

        var console = new AlertService(new ProductRepository(_connections), _clock);
        var expected = console.GetExpiredOrExpiring();
        Assert.Equal(["ALI-006", "ALI-005", "ALI-004", "ALI-007", "ALI-002"], Codes(api));
        Assert.Equal(expected.Select(product => product.Code), Codes(api));
        Assert.Equal(expected.Select(console.IsExpired), api.EnumerateArray().Select(product => product.GetProperty("vencido").GetBoolean()));
        Assert.Equal([-40, -1, 0, 15, 30], api.EnumerateArray().Select(product => product.GetProperty("diasParaVencer").GetInt32()));
        Assert.Equal(
            """{"id":5,"codigo":"ALI-005","nombre":"Lata Pelunzo sabor pollo","presentacion":"Lata de 330 g","categoriaId":1,"precio":8.90,"stockMinimo":3,"fechaVencimiento":"2026-12-02","stock":10,"activo":true,"vencido":true,"diasParaVencer":-1}""",
            api[1].GetRawText());
    }

    [Theory]
    [InlineData("?dias=0", "ALI-006,ALI-005,ALI-004")]
    [InlineData("?dias=15", "ALI-006,ALI-005,ALI-004,ALI-007")]
    [InlineData("?dias=31", "ALI-006,ALI-005,ALI-004,ALI-007,ALI-002,ALI-003")]
    [InlineData("?dias=365", "ALI-006,ALI-005,ALI-004,ALI-007,ALI-002,ALI-003,ALI-001")]
    public async Task Los_dias_cambian_el_limite(string query, string codes) =>
        Assert.Equal(codes.Split(','), Codes(await Get("/api/alertas/por-vencer" + query)));

    [Theory]
    [InlineData("?dias=-1")]
    [InlineData("?dias=366")]
    [InlineData("?dias=x")]
    [InlineData("?dias=1.5")]
    [InlineData("?dias=99999999999")]
    public async Task Dias_fuera_de_rango_responde_400(string query) =>
        await Problem(await _client.GetAsync("/api/alertas/por-vencer" + query), HttpStatusCode.BadRequest, "dias");

    [Fact]
    public async Task El_reporte_coincide_con_la_consola()
    {
        await Sell("EFECTIVO", "100", ("ALI-001", 2), ("ACC-003", 1));
        await Sell("TARJETA", null, ("ACC-003", 3));
        await Sell("BILLETERA", null, ("HIG-001", 1), ("ALI-003", 1), ("ALI-007", 1), ("ACC-001", 1), ("HIG-002", 1));
        await Sell("TARJETA", null, ("ACC-002", 1));

        var api = await Get("/api/reportes/ventas-del-dia?fecha=2026-12-03");

        var console = new ReportService(new ReportRepository(_connections), _clock).GetToday();
        Assert.Equal("2026-12-03", api.GetProperty("fecha").GetString());
        Assert.Equal(4, api.GetProperty("cantidadVentas").GetInt32());
        Assert.Equal("170.30", api.GetProperty("total").GetRawText());
        Assert.Equal(console.SaleCount, api.GetProperty("cantidadVentas").GetInt32());
        Assert.Equal(console.TotalCents * 0.01m, api.GetProperty("total").GetDecimal());
        Assert.Equal(
            """[{"metodoPago":"BILLETERA","cantidadVentas":1,"total":85.30},{"metodoPago":"EFECTIVO","cantidadVentas":1,"total":45.00},{"metodoPago":"TARJETA","cantidadVentas":2,"total":40.00}]""",
            api.GetProperty("porMetodo").GetRawText());
        var top = api.GetProperty("masVendidos").EnumerateArray().ToList();
        Assert.Equal(console.TopProducts.Select(product => product.Code), top.Select(product => product.GetProperty("codigo").GetString()));
        Assert.Equal(["ACC-003", "ALI-001", "ACC-001", "ACC-002", "ALI-003"], top.Select(product => product.GetProperty("codigo").GetString()));
        Assert.Equal("""{"codigo":"ACC-003","nombre":"Pelota Rebotona","cantidad":4}""", top[0].GetRawText());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?fecha=")]
    [InlineData("?fecha=2026-12-03")]
    public async Task Sin_fecha_el_reporte_es_de_hoy(string query)
    {
        await Sell("TARJETA", null, ("ACC-003", 1));

        var api = await Get("/api/reportes/ventas-del-dia" + query);

        Assert.Equal("2026-12-03", api.GetProperty("fecha").GetString());
        Assert.Equal(1, api.GetProperty("cantidadVentas").GetInt32());
    }

    [Theory]
    [InlineData("2026-12-02")]
    [InlineData("0001-01-01")]
    [InlineData("9999-12-31")]
    public async Task Un_dia_sin_ventas_da_un_reporte_vacio(string date)
    {
        await Sell("TARJETA", null, ("ACC-003", 1));

        var api = await Get($"/api/reportes/ventas-del-dia?fecha={date}");

        Assert.Equal(date, api.GetProperty("fecha").GetString());
        Assert.Equal(0, api.GetProperty("cantidadVentas").GetInt32());
        Assert.Equal("0.00", api.GetProperty("total").GetRawText());
        Assert.Equal(0, api.GetProperty("porMetodo").GetArrayLength());
        Assert.Equal(0, api.GetProperty("masVendidos").GetArrayLength());
    }

    [Fact]
    public async Task El_reporte_incluye_los_extremos_del_dia()
    {
        for (var index = 0; index < 4; index++)
            await Sell("TARJETA", null, ("ACC-003", 1));
        Run("""
            UPDATE ventas SET fecha_hora = CASE id
                WHEN 1 THEN '2026-12-02T23:59:59' WHEN 2 THEN '2026-12-03T00:00:00'
                WHEN 3 THEN '2026-12-03T23:59:59' ELSE '2026-12-04T00:00:00' END;
            """);

        var api = await Get("/api/reportes/ventas-del-dia?fecha=2026-12-03");

        Assert.Equal(2, api.GetProperty("cantidadVentas").GetInt32());
    }

    [Theory]
    [InlineData("2026-02-30")]
    [InlineData("03/12/2026")]
    [InlineData("hoy")]
    public async Task Una_fecha_invalida_en_el_reporte_responde_400(string date) =>
        await Problem(await _client.GetAsync($"/api/reportes/ventas-del-dia?fecha={date}"), HttpStatusCode.BadRequest, "fecha");

    [Fact]
    public async Task El_cierre_cuenta_solo_el_efectivo_y_responde_201()
    {
        await Sell("EFECTIVO", "50", ("ALI-001", 1));
        await Sell("EFECTIVO", "10", ("ACC-003", 1));
        await Sell("TARJETA", null, ("ACC-001", 1));

        var response = await Close("100", "120.50");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(response.Headers.Location);
        var closing = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            """{"id":1,"fechaHora":"2026-12-03T10:30:00","efectivoInicial":100.00,"efectivoEsperado":126.50,"efectivoContado":120.50,"diferencia":-6.00}""",
            closing.GetRawText());
    }

    [Fact]
    public async Task La_fecha_del_cierre_es_la_guardada_sin_fracciones_ni_zona()
    {
        var now = new DateTime(2026, 12, 3, 18, 58, 52, 519, DateTimeKind.Local);
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IClock>(new Clock(now))));

        var response = await factory.CreateClient().PostAsync("/api/cierres-caja",
            new StringContent("""{"efectivoInicial":0,"efectivoContado":0}""", Encoding.UTF8, "application/json"));

        var closing = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("2026-12-03T18:58:52", closing.GetProperty("fechaHora").GetString());
    }

    [Fact]
    public async Task Un_segundo_cierre_no_vuelve_a_contar_las_ventas()
    {
        await Sell("EFECTIVO", "20", ("ACC-003", 1));
        await Close("0", "8");
        await Sell("EFECTIVO", "20", ("ALI-003", 1));

        var second = await (await Close("0", "15")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(2, second.GetProperty("id").GetInt64());
        Assert.Equal("12.50", second.GetProperty("efectivoEsperado").GetRawText());
        Assert.Equal("2.50", second.GetProperty("diferencia").GetRawText());
        var third = await (await Close("0", "0")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("0.00", third.GetProperty("efectivoEsperado").GetRawText());
    }

    [Fact]
    public async Task El_cierre_coincide_con_la_consola()
    {
        await Sell("EFECTIVO", "20", ("ACC-003", 1));
        var api = await (await Close("30", "40")).Content.ReadFromJsonAsync<JsonElement>();
        await Sell("EFECTIVO", "20", ("ACC-003", 1));

        var console = new CashClosingService(new CashClosingRepository(_connections), _clock).Close(3000, 4000);

        Assert.Equal(console.ExpectedCents * 0.01m, api.GetProperty("efectivoEsperado").GetDecimal());
        Assert.Equal(console.DifferenceCents * 0.01m, api.GetProperty("diferencia").GetDecimal());
        Assert.Equal(console.Id - 1, api.GetProperty("id").GetInt64());
    }

    [Theory]
    [InlineData("efectivoInicial", "null", "0")]
    [InlineData("efectivoInicial", "-1", "0")]
    [InlineData("efectivoInicial", "1.005", "0")]
    [InlineData("efectivoInicial", "\"5\"", "0")]
    [InlineData("efectivoInicial", "1000000", "0")]
    [InlineData("efectivoContado", "0", "null")]
    [InlineData("efectivoContado", "0", "-0.01")]
    [InlineData("efectivoContado", "0", "true")]
    public async Task Un_cierre_invalido_responde_400_sin_guardar_nada(string field, string initial, string counted)
    {
        await Sell("EFECTIVO", "20", ("ACC-003", 1));

        await Problem(await Close(initial, counted), HttpStatusCode.BadRequest, field);

        var closing = await (await Close("0", "0")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, closing.GetProperty("id").GetInt64());
        Assert.Equal("8.00", closing.GetProperty("efectivoEsperado").GetRawText());
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("{}")]
    public async Task Un_cuerpo_vacio_o_incompleto_responde_400(string body)
    {
        var problem = await Problem(await Post("/api/cierres-caja", body), HttpStatusCode.BadRequest, "");
        Assert.DoesNotContain("The ", problem.GetRawText());
    }

    [Fact]
    public async Task Acepta_ceros_y_el_maximo()
    {
        var closing = await (await Close("0", "999999.99")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("999999.99", closing.GetProperty("diferencia").GetRawText());
    }

    private sealed class Clock(DateTime? now = null) : IClock
    {
        public DateTime Now => now ?? ApiFactory.Now;
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TiendaMascotas.Api.Mapeos;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Api.Tests;

public sealed class ProductQueryTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ProductQueryTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    private async Task<JsonElement> GetJson(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string[] Codes(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("codigo").GetString()!)];

    [Fact]
    public async Task Lista_con_la_pagina_por_defecto()
    {
        var page = await GetJson("/api/productos");

        Assert.Equal(15, Codes(page).Length);
        Assert.Equal(1, page.GetProperty("pagina").GetInt32());
        Assert.Equal(20, page.GetProperty("tamano").GetInt32());
        Assert.Equal(15, page.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Las_paginas_no_repiten_ni_pierden_productos()
    {
        var all = Codes(await GetJson("/api/productos?tamano=100"));
        var pages = new List<string>();
        foreach (var number in new[] { 1, 2, 3 })
        {
            var page = await GetJson($"/api/productos?pagina={number}&tamano=7");
            Assert.Equal(15, page.GetProperty("total").GetInt32());
            pages.AddRange(Codes(page));
        }
        Assert.Equal(all, pages);
    }

    [Fact]
    public async Task Una_pagina_despues_del_final_esta_vacia()
    {
        var page = await GetJson("/api/productos?pagina=2147483647&tamano=100");

        Assert.Empty(Codes(page));
        Assert.Equal(15, page.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("pelunzo", new[] { "ALI-001", "ALI-002", "ALI-005" })]
    [InlineData("acc-00", new[] { "ACC-001", "ACC-002", "ACC-003", "ACC-004", "ACC-005" })]
    [InlineData("%25", new string[0])]
    public async Task Busca_por_codigo_o_nombre(string text, string[] expected)
    {
        var page = await GetJson($"/api/productos?buscar={text}");

        Assert.Equal(expected, Codes(page));
        Assert.Equal(expected.Length, page.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Una_busqueda_vacia_no_filtra()
    {
        Assert.Equal(15, Codes(await GetJson("/api/productos?buscar=%20")).Length);
    }

    [Fact]
    public async Task Los_inactivos_solo_aparecen_si_se_piden()
    {
        using (var connection = new ConnectionFactory(_factory.DatabasePath).Open())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "UPDATE productos SET activo = 0 WHERE codigo = 'ACC-001';";
            command.ExecuteNonQuery();
        }

        var active = await GetJson("/api/productos");
        var all = await GetJson("/api/productos?incluirInactivos=true");

        Assert.DoesNotContain("ACC-001", Codes(active));
        Assert.Equal(14, active.GetProperty("total").GetInt32());
        Assert.Contains("ACC-001", Codes(all));
        Assert.Equal(15, all.GetProperty("total").GetInt32());
        var found = all.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("codigo").GetString() == "ACC-001");
        var detail = await GetJson($"/api/productos/{found.GetProperty("id").GetInt64()}");
        Assert.False(detail.GetProperty("activo").GetBoolean());
    }

    [Fact]
    public async Task El_detalle_tiene_el_contrato_completo()
    {
        var id = (await GetJson("/api/productos?buscar=HIG-001")).GetProperty("items")[0].GetProperty("id").GetInt64();

        var json = await _client.GetStringAsync($"/api/productos/{id}");

        Assert.Equal($$"""{"id":{{id}},"codigo":"HIG-001","nombre":"Champú Patalimpia","presentacion":"Frasco de 250 ml","categoriaId":3,"precio":19.90,"stockMinimo":3,"fechaVencimiento":"2028-01-07","stock":9,"activo":true}""",
            System.Text.RegularExpressions.Regex.Unescape(json));
    }

    [Fact]
    public async Task Los_datos_opcionales_van_como_null()
    {
        var product = (await GetJson("/api/productos?buscar=ACC-003")).GetProperty("items")[0];

        Assert.Equal(JsonValueKind.Null, product.GetProperty("presentacion").ValueKind);
        Assert.Equal(JsonValueKind.Null, product.GetProperty("fechaVencimiento").ValueKind);
    }

    [Theory]
    [InlineData("/api/productos/999999", HttpStatusCode.NotFound)]
    [InlineData("/api/productos/-1", HttpStatusCode.NotFound)]
    [InlineData("/api/productos/abc", HttpStatusCode.BadRequest)]
    [InlineData("/api/productos/1.5", HttpStatusCode.BadRequest)]
    [InlineData("/api/productos/99999999999999999999", HttpStatusCode.BadRequest)]
    [InlineData("/api/productos?pagina=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/productos?pagina=x", HttpStatusCode.BadRequest)]
    [InlineData("/api/productos?tamano=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/productos?tamano=101", HttpStatusCode.BadRequest)]
    [InlineData("/api/productos?incluirInactivos=quizas", HttpStatusCode.BadRequest)]
    public async Task Los_errores_usan_ProblemDetails(string url, HttpStatusCode expected)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api/productos?tamano=100", HttpStatusCode.OK)]
    [InlineData("/api/productos?tamano=1", HttpStatusCode.OK)]
    public async Task Acepta_los_limites(string url, HttpStatusCode expected)
    {
        Assert.Equal(expected, (await _client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Rechaza_una_busqueda_muy_larga_y_el_mensaje_esta_en_espanol()
    {
        var response = await _client.GetAsync("/api/productos?buscar=" + new string('a', 101));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("hasta 100 caracteres", await response.Content.ReadAsStringAsync());

        var number = await (await _client.GetAsync("/api/productos?pagina=x")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("no es válido", number.GetProperty("errors").ToString());
    }

    [Theory]
    [InlineData(0, "0.00")]
    [InlineData(1, "0.01")]
    [InlineData(1600, "16.00")]
    [InlineData(99999999, "999999.99")]
    [InlineData(-350, "-3.50")]
    public void Convierte_centimos_a_soles_con_dos_decimales(long cents, string expected)
    {
        Assert.Equal(expected, Soles.FromCents(cents).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Api.Tests;

public sealed class StockAndSaleTests : IDisposable
{
    private const string LastMovement = """
        SELECT tipo || '|' || cantidad || '|' || fecha_hora || '|' || coalesce(motivo, '-')
        FROM movimientos_stock ORDER BY id DESC LIMIT 1
        """;

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public StockAndSaleTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> Post(string url, string body) =>
        _client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));

    private Task<HttpResponseMessage> Sell(string items, string method = "\"TARJETA\"", string received = "null") =>
        Post("/api/ventas", $$"""{"metodoPago":{{method}},"montoRecibido":{{received}},"items":{{items}}}""");

    private static string Item(string code, int quantity) => $$"""{"codigo":"{{code}}","cantidad":{{quantity}}}""";

    private static async Task<JsonElement> Read(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> Problem(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await Read(response, expected);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(problem.GetProperty("detail").GetString()!);
        return problem;
    }

    private async Task<JsonElement> Find(string code) =>
        (await _client.GetFromJsonAsync<JsonElement>($"/api/productos?buscar={code}&incluirInactivos=true")).GetProperty("items")[0];

    private async Task<int> Stock(string code) => (await Find(code)).GetProperty("stock").GetInt32();

    private async Task<string> Url(string code) => $"/api/productos/{(await Find(code)).GetProperty("id").GetInt64()}";

    private string Sql(string sql)
    {
        using var connection = new ConnectionFactory(_factory.DatabasePath).Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar())!;
    }

    private void AssertNoSales()
    {
        Assert.Equal("0", Sql("SELECT COUNT(*) FROM ventas"));
        Assert.Equal("0", Sql("SELECT COUNT(*) FROM detalle_venta"));
        Assert.Equal("0", Sql("SELECT COUNT(*) FROM movimientos_stock WHERE tipo = 'VENTA'"));
    }

    [Fact]
    public async Task Una_entrada_suma_stock_y_registra_el_movimiento()
    {
        var url = await Url("ACC-004");

        var product = await Read(await Post($"{url}/entradas", """{"cantidad":10}"""), HttpStatusCode.OK);

        Assert.Equal("ACC-004", product.GetProperty("codigo").GetString());
        Assert.Equal(10, product.GetProperty("stock").GetInt32());
        Assert.Equal(10, await Stock("ACC-004"));
        Assert.Equal("ENTRADA|10|2026-12-03T10:30:00|-", Sql(LastMovement));
    }

    [Theory]
    [InlineData(-3, 17)]
    [InlineData(5, 25)]
    [InlineData(-20, 0)]
    public async Task Un_ajuste_cambia_el_stock_y_guarda_el_motivo(int quantity, int expected)
    {
        var url = await Url("ALI-001");

        var product = await Read(await Post($"{url}/ajustes", $$"""{"cantidad":{{quantity}},"motivo":" Conteo ñ "}"""), HttpStatusCode.OK);

        Assert.Equal(expected, product.GetProperty("stock").GetInt32());
        Assert.Equal($"AJUSTE|{quantity}|2026-12-03T10:30:00|Conteo ñ", Sql(LastMovement));
    }

    [Fact]
    public async Task Un_ajuste_que_deja_stock_negativo_responde_409_sin_cambios()
    {
        var movements = Sql("SELECT COUNT(*) FROM movimientos_stock");

        await Problem(await Post($"{await Url("ALI-001")}/ajustes", """{"cantidad":-21,"motivo":"x"}"""), HttpStatusCode.Conflict);

        Assert.Equal(20, await Stock("ALI-001"));
        Assert.Equal(movements, Sql("SELECT COUNT(*) FROM movimientos_stock"));
    }

    [Theory]
    [InlineData("entradas", "cantidad", "{}")]
    [InlineData("entradas", "cantidad", """{"cantidad":0}""")]
    [InlineData("entradas", "cantidad", """{"cantidad":-1}""")]
    [InlineData("entradas", "cantidad", """{"cantidad":100001}""")]
    [InlineData("entradas", "cantidad", """{"cantidad":1.5}""")]
    [InlineData("entradas", "cantidad", """{"cantidad":"1"}""")]
    [InlineData("ajustes", "cantidad", """{"motivo":"x"}""")]
    [InlineData("ajustes", "cantidad", """{"cantidad":0,"motivo":"x"}""")]
    [InlineData("ajustes", "cantidad", """{"cantidad":100001,"motivo":"x"}""")]
    [InlineData("ajustes", "cantidad", """{"cantidad":-100001,"motivo":"x"}""")]
    [InlineData("ajustes", "motivo", """{"cantidad":1}""")]
    [InlineData("ajustes", "motivo", """{"cantidad":1,"motivo":"  "}""")]
    [InlineData("ajustes", "motivo", """{"cantidad":1,"motivo":"LARGO"}""")]
    public async Task Un_movimiento_invalido_responde_400_y_senala_el_campo(string route, string field, string body)
    {
        body = body.Replace("LARGO", new string('a', 101));

        var problem = await Problem(await Post($"{await Url("ALI-001")}/{route}", body), HttpStatusCode.BadRequest);

        var error = Assert.Single(problem.GetProperty("errors").EnumerateObject());
        Assert.EndsWith(field, error.Name);
        Assert.Equal(1, error.Value.GetArrayLength());
        Assert.Equal(20, await Stock("ALI-001"));
    }

    [Fact]
    public async Task Un_movimiento_acepta_los_limites()
    {
        var url = await Url("ACC-004");
        await Read(await Post($"{url}/entradas", """{"cantidad":100000}"""), HttpStatusCode.OK);
        await Read(await Post($"{url}/ajustes", $$"""{"cantidad":-100000,"motivo":"{{new string('a', 100)}}"}"""), HttpStatusCode.OK);
        var product = await Read(await Post($"{url}/ajustes", """{"cantidad":100000,"motivo":"x"}"""), HttpStatusCode.OK);
        Assert.Equal(100000, product.GetProperty("stock").GetInt32());
    }

    [Fact]
    public async Task Mover_stock_de_un_producto_inactivo_o_inexistente_responde_404()
    {
        var inactive = await Url("ALI-001");
        await _client.DeleteAsync(inactive);

        foreach (var url in new[] { inactive, "/api/productos/999" })
        {
            await Problem(await Post($"{url}/entradas", """{"cantidad":1}"""), HttpStatusCode.NotFound);
            await Problem(await Post($"{url}/ajustes", """{"cantidad":1,"motivo":"x"}"""), HttpStatusCode.NotFound);
        }
        await Problem(await Post("/api/productos/x/entradas", """{"cantidad":1}"""), HttpStatusCode.BadRequest);
        await Problem(await Post("/api/productos/x/ajustes", """{"cantidad":1,"motivo":"x"}"""), HttpStatusCode.BadRequest);
        Assert.Equal(20, await Stock("ALI-001"));
    }

    [Fact]
    public async Task Vender_12_50_con_20_responde_201_y_vuelto_de_7_50()
    {
        // Una venta previa, para que el id no coincida por casualidad.
        await Read(await Sell($"[{Item("ACC-003", 1)}]"), HttpStatusCode.Created);

        var response = await Sell($"[{Item("ali-003", 1)}]", "\"EFECTIVO\"", "20");

        var sale = await Read(response, HttpStatusCode.Created);
        Assert.Equal($"/api/ventas/{sale.GetProperty("id").GetInt64()}", response.Headers.Location!.AbsolutePath, ignoreCase: true);
        Assert.Equal("2026-12-03T10:30:00", sale.GetProperty("fechaHora").GetString());
        Assert.Equal("EFECTIVO", sale.GetProperty("metodoPago").GetString());
        Assert.Equal("12.50", sale.GetProperty("total").GetRawText());
        Assert.Equal("20.00", sale.GetProperty("montoRecibido").GetRawText());
        Assert.Equal("7.50", sale.GetProperty("vuelto").GetRawText());
        Assert.Equal(14, await Stock("ALI-003"));
        Assert.Equal(sale.GetRawText(), await _client.GetStringAsync(response.Headers.Location));
    }

    [Theory]
    [InlineData("TARJETA")]
    [InlineData("BILLETERA")]
    public async Task Una_venta_sin_efectivo_no_tiene_vuelto(string method)
    {
        var sale = await Read(await Sell($"[{Item("ALI-001", 2)},{Item("ACC-001", 1)}]", $"\"{method}\""), HttpStatusCode.Created);

        Assert.Equal(method, sale.GetProperty("metodoPago").GetString());
        Assert.Equal(JsonValueKind.Null, sale.GetProperty("montoRecibido").ValueKind);
        Assert.Equal(JsonValueKind.Null, sale.GetProperty("vuelto").ValueKind);
        Assert.Equal("62.00", sale.GetProperty("total").GetRawText());
        Assert.Equal(
            """{"codigo":"ALI-001","nombre":"Croquetas Pelunzo para perro adulto","cantidad":2,"precioUnitario":18.50,"subtotal":37.00}""",
            sale.GetProperty("items")[0].GetRawText());
        Assert.Equal("ACC-001", sale.GetProperty("items")[1].GetProperty("codigo").GetString());
        Assert.Equal(18, await Stock("ALI-001"));
        Assert.Equal(7, await Stock("ACC-001"));
        Assert.Equal("-3", Sql("SELECT SUM(cantidad) FROM movimientos_stock WHERE tipo = 'VENTA'"));
        Assert.Equal(method, Sql("SELECT metodo_pago FROM ventas"));
    }

    [Fact]
    public async Task El_mismo_codigo_repetido_se_junta_y_respeta_el_stock()
    {
        var sale = await Read(await Sell($"[{Item("ALI-001", 2)},{Item("ali-001", 3)}]"), HttpStatusCode.Created);
        Assert.Equal(5, Assert.Single(sale.GetProperty("items").EnumerateArray()).GetProperty("cantidad").GetInt32());

        await Problem(await Sell($"[{Item("ALI-001", 10)},{Item("ALI-001", 6)}]"), HttpStatusCode.Conflict);
        Assert.Equal(15, await Stock("ALI-001"));
    }

    [Theory]
    [InlineData("ALI-002", 5, "Stock insuficiente")]
    [InlineData("ACC-004", 1, "Stock insuficiente")]
    [InlineData("ALI-001", int.MaxValue, "Stock insuficiente")]
    [InlineData("ALI-005", 1, "venció")]
    public async Task Sin_stock_o_vencido_responde_409_y_no_cambia_nada(string code, int quantity, string message)
    {
        var problem = await Problem(await Sell($"[{Item("ACC-003", 1)},{Item(code, quantity)}]"), HttpStatusCode.Conflict);

        Assert.Contains(message, problem.GetProperty("detail").GetString());
        AssertNoSales();
        Assert.Equal(25, await Stock("ACC-003"));
    }

    [Fact]
    public async Task Lo_que_vence_hoy_se_vende() =>
        await Read(await Sell($"[{Item("ALI-004", 1)}]"), HttpStatusCode.Created);

    [Fact]
    public async Task Un_producto_inactivo_responde_409_y_uno_inexistente_404()
    {
        await _client.DeleteAsync(await Url("ACC-001"));

        var problem = await Problem(await Sell($"[{Item("ACC-001", 1)}]"), HttpStatusCode.Conflict);
        Assert.Contains("inactivo", problem.GetProperty("detail").GetString());
        await Problem(await Sell($"[{Item("ACC-003", 1)},{Item("NO-999", 1)}]"), HttpStatusCode.NotFound);
        AssertNoSales();
        Assert.Equal(25, await Stock("ACC-003"));
    }

    [Theory]
    [InlineData("\"EFECTIVO\"", "null")]
    [InlineData("\"EFECTIVO\"", "7.99")]
    [InlineData("\"TARJETA\"", "8")]
    [InlineData("\"BILLETERA\"", "8")]
    public async Task Un_pago_que_no_corresponde_responde_400_sin_cambios(string method, string received)
    {
        var problem = await Problem(await Sell($"[{Item("ACC-003", 1)}]", method, received), HttpStatusCode.BadRequest);

        Assert.Contains("monto recibido", problem.GetProperty("detail").GetString());
        AssertNoSales();
        Assert.Equal(25, await Stock("ACC-003"));
    }

    [Fact]
    public async Task Pagar_justo_da_vuelto_cero()
    {
        var sale = await Read(await Sell($"[{Item("ACC-003", 1)}]", "\"EFECTIVO\"", "8"), HttpStatusCode.Created);
        Assert.Equal("0.00", sale.GetProperty("vuelto").GetRawText());
    }

    [Theory]
    [InlineData("metodoPago", "null", "null", "[ITEM]")]
    [InlineData("metodoPago", "\"\"", "null", "[ITEM]")]
    [InlineData("metodoPago", "\"efectivo\"", "8", "[ITEM]")]
    [InlineData("metodoPago", "\"TARJETA \"", "null", "[ITEM]")]
    [InlineData("metodoPago", "1", "null", "[ITEM]")]
    [InlineData("montoRecibido", "\"EFECTIVO\"", "20.555", "[ITEM]")]
    [InlineData("montoRecibido", "\"EFECTIVO\"", "0", "[ITEM]")]
    [InlineData("montoRecibido", "\"EFECTIVO\"", "-1", "[ITEM]")]
    [InlineData("montoRecibido", "\"EFECTIVO\"", "\"20\"", "[ITEM]")]
    [InlineData("items", "\"TARJETA\"", "null", "null")]
    [InlineData("items", "\"TARJETA\"", "null", "[]")]
    [InlineData("items", "\"TARJETA\"", "null", "{}")]
    [InlineData("items", "\"TARJETA\"", "null", "[null]")]
    [InlineData("items", "\"TARJETA\"", "null", "[ITEM,null]")]
    [InlineData("items[0].codigo", "\"TARJETA\"", "null", """[{"cantidad":1}]""")]
    [InlineData("items[0].codigo", "\"TARJETA\"", "null", """[{"codigo":" ","cantidad":1}]""")]
    [InlineData("items[0].codigo", "\"TARJETA\"", "null", """[{"codigo":"LARGO","cantidad":1}]""")]
    [InlineData("items[1].cantidad", "\"TARJETA\"", "null", """[ITEM,{"codigo":"ACC-003"}]""")]
    [InlineData("items[0].cantidad", "\"TARJETA\"", "null", """[{"codigo":"ACC-003","cantidad":0}]""")]
    [InlineData("items[0].cantidad", "\"TARJETA\"", "null", """[{"codigo":"ACC-003","cantidad":-1}]""")]
    [InlineData("items[0].cantidad", "\"TARJETA\"", "null", """[{"codigo":"ACC-003","cantidad":1.5}]""")]
    public async Task Una_venta_invalida_responde_400_y_senala_el_campo(string field, string method, string received, string items)
    {
        items = items.Replace("ITEM", Item("ACC-003", 1)).Replace("LARGO", new string('a', 101));

        var problem = await Problem(await Sell(items, method, received), HttpStatusCode.BadRequest);

        var error = Assert.Single(problem.GetProperty("errors").EnumerateObject());
        Assert.EndsWith(field, error.Name);
        var message = Assert.Single(error.Value.EnumerateArray()).GetString()!;
        foreach (var english in new[] { "The ", "required", "invalid", "System." })
            Assert.DoesNotContain(english, message);
        AssertNoSales();
    }

    [Theory]
    [InlineData(100, HttpStatusCode.Created)]
    [InlineData(101, HttpStatusCode.BadRequest)]
    public async Task Una_venta_lleva_hasta_100_items(int count, HttpStatusCode expected)
    {
        Sql("UPDATE productos SET stock = 500 WHERE codigo = 'ACC-003'");
        var response = await Sell($"[{string.Join(',', Enumerable.Repeat(Item("ACC-003", 1), count))}]");
        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{")]
    public async Task Un_cuerpo_vacio_o_mal_formado_responde_400(string body)
    {
        foreach (var url in new[] { "/api/ventas", "/api/productos/1/entradas", "/api/productos/1/ajustes" })
        {
            var problem = await Problem(await Post(url, body), HttpStatusCode.BadRequest);
            Assert.Single(problem.GetProperty("errors").EnumerateObject());
        }
        AssertNoSales();
    }

    [Fact]
    public async Task Si_falla_un_item_al_guardar_se_deshace_toda_la_venta()
    {
        // El segundo ítem falla dentro de la transacción, con el primero ya descontado.
        Sql("""
            CREATE TRIGGER falla BEFORE INSERT ON detalle_venta
            WHEN (SELECT codigo FROM productos WHERE id = NEW.producto_id) = 'ACC-003'
            BEGIN SELECT RAISE(ABORT, 'detalle-interno'); END;
            """);

        var problem = await Problem(await Sell($"[{Item("ALI-001", 1)},{Item("ACC-003", 1)}]"), HttpStatusCode.InternalServerError);

        Assert.DoesNotContain("detalle-interno", problem.GetRawText());
        AssertNoSales();
        Assert.Equal(20, await Stock("ALI-001"));
        Assert.Equal(25, await Stock("ACC-003"));
    }

    [Fact]
    public async Task Dos_ventas_a_la_vez_por_la_ultima_unidad_dan_un_201_y_un_409()
    {
        for (var round = 1; round <= 10; round++)
        {
            Sql("UPDATE productos SET stock = 1 WHERE codigo = 'ACC-005'");

            var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(() => Sell($"[{Item("ACC-005", 1)}]"))));

            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], responses.Select(response => response.StatusCode).Order());
            Assert.Equal(0, await Stock("ACC-005"));
            Assert.Equal(round.ToString(), Sql("SELECT COUNT(*) FROM ventas"));
        }
    }

    [Fact]
    public async Task La_venta_conserva_su_precio_aunque_el_producto_cambie_o_se_retire()
    {
        var response = await Sell($"[{Item("ACC-003", 2)}]");
        var url = await Url("ACC-003");
        var edit = await _client.PutAsJsonAsync(url,
            new { codigo = "ACC-003", nombre = "Pelota Rebotona", categoriaId = 2, precio = 99, stockMinimo = 1 });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        await _client.DeleteAsync(url);

        var sale = await _client.GetFromJsonAsync<JsonElement>(response.Headers.Location);

        Assert.Equal("8.00", sale.GetProperty("items")[0].GetProperty("precioUnitario").GetRawText());
        Assert.Equal("16.00", sale.GetProperty("total").GetRawText());
    }

    [Fact]
    public async Task Una_venta_que_no_existe_responde_404_y_un_id_invalido_400()
    {
        await Problem(await _client.GetAsync("/api/ventas/1"), HttpStatusCode.NotFound);
        await Problem(await _client.GetAsync("/api/ventas/x"), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Las_ventas_de_un_dia_incluyen_sus_extremos_y_nada_mas()
    {
        for (var index = 0; index < 5; index++)
            await Read(await Sell($"[{Item("ACC-003", 1)},{Item("HIG-003", 1)}]"), HttpStatusCode.Created);
        Sql("UPDATE ventas SET fecha_hora = '2026-12-02T23:59:59' WHERE id = 1");
        Sql("UPDATE ventas SET fecha_hora = '2026-12-03T23:59:59' WHERE id = 2");
        Sql("UPDATE ventas SET fecha_hora = '2026-12-03T00:00:00' WHERE id = 3");
        Sql("UPDATE ventas SET fecha_hora = '2026-12-04T00:00:00' WHERE id = 5");

        var sales = (await _client.GetFromJsonAsync<JsonElement>("/api/ventas?fecha=2026-12-03")).EnumerateArray().ToList();

        Assert.Equal([3, 4, 2], sales.Select(sale => sale.GetProperty("id").GetInt32()));
        Assert.All(sales, sale => Assert.Equal(2, sale.GetProperty("items").GetArrayLength()));
        Assert.Equal(await _client.GetStringAsync("/api/ventas/3"), sales[0].GetRawText());
    }

    [Theory]
    [InlineData("2026-12-01")]
    [InlineData("0001-01-01")]
    [InlineData("9999-12-31")]
    public async Task Un_dia_sin_ventas_responde_una_lista_vacia(string date) =>
        Assert.Equal("[]", await _client.GetStringAsync($"/api/ventas?fecha={date}"));

    [Theory]
    [InlineData("")]
    [InlineData("?fecha=")]
    [InlineData("?fecha=2026-02-30")]
    [InlineData("?fecha=03/12/2026")]
    [InlineData("?fecha=2026-12-3")]
    [InlineData("?fecha=2026-12-03T10:00:00")]
    [InlineData("?fecha=hoy")]
    public async Task Una_fecha_invalida_responde_400(string query)
    {
        var problem = await Problem(await _client.GetAsync("/api/ventas" + query), HttpStatusCode.BadRequest);
        Assert.Equal("fecha", Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
        Assert.DoesNotContain("The ", problem.GetRawText());
    }
}

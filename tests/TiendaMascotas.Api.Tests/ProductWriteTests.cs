using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace TiendaMascotas.Api.Tests;

public sealed class ProductWriteTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ProductWriteTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    private static string Body(
        string code = "\"new-001\"", string name = "\"Hueso Ñandú\"", string presentation = "null", string category = "1",
        string price = "12.50", string minStock = "3", string expiration = "\"2027-05-01\"") =>
        $$"""{"codigo":{{code}},"nombre":{{name}},"presentacion":{{presentation}},"categoriaId":{{category}},"precio":{{price}},"stockMinimo":{{minStock}},"fechaVencimiento":{{expiration}}}""";

    private Task<HttpResponseMessage> Send(HttpMethod method, string url, string body, string type = "application/json") =>
        _client.SendAsync(new HttpRequestMessage(method, url) { Content = new StringContent(body, Encoding.UTF8, type) });

    private Task<HttpResponseMessage> Post(string body) => Send(HttpMethod.Post, "/api/productos", body);

    private async Task<JsonElement> Problem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.NotEmpty(problem.GetProperty("title").GetString()!);
        Assert.NotEmpty(problem.GetProperty("detail").GetString()!);
        return problem;
    }

    private async Task<JsonElement> Find(string code) =>
        (await _client.GetFromJsonAsync<JsonElement>($"/api/productos?buscar={code}&incluirInactivos=true")).GetProperty("items")[0];

    private async Task<int> Total() =>
        (await _client.GetFromJsonAsync<JsonElement>("/api/productos?incluirInactivos=true")).GetProperty("total").GetInt32();

    [Fact]
    public async Task Crear_responde_201_con_Location_y_el_producto()
    {
        var response = await Post(Body());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"/api/productos/{created.GetProperty("id").GetInt64()}", response.Headers.Location!.AbsolutePath, ignoreCase: true);
        Assert.Equal("NEW-001", created.GetProperty("codigo").GetString());
        Assert.Equal("Hueso Ñandú", created.GetProperty("nombre").GetString());
        Assert.Equal("12.50", created.GetProperty("precio").GetRawText());
        Assert.Equal("2027-05-01", created.GetProperty("fechaVencimiento").GetString());
        Assert.Equal(0, created.GetProperty("stock").GetInt32());
        Assert.True(created.GetProperty("activo").GetBoolean());
        Assert.Equal(created.GetRawText(), await _client.GetStringAsync(response.Headers.Location));
    }

    [Fact]
    public async Task Crear_ignora_el_stock_y_el_estado_enviados()
    {
        var response = await Post(Body().TrimEnd('}') + ",\"stock\":50,\"activo\":false,\"id\":1}");

        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, created.GetProperty("stock").GetInt32());
        Assert.True(created.GetProperty("activo").GetBoolean());
        Assert.NotEqual(1, created.GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Un_codigo_repetido_responde_409_al_crear_y_al_editar()
    {
        var problem = await Problem(await Post(Body(code: "\"ali-001\"")), HttpStatusCode.Conflict);
        Assert.Contains("ALI-001", problem.GetProperty("detail").GetString());
        Assert.Equal(15, await Total());

        var id = (await Find("ALI-002")).GetProperty("id").GetInt64();
        await Problem(await Send(HttpMethod.Put, $"/api/productos/{id}", Body(code: "\"ALI-001\"")), HttpStatusCode.Conflict);
        Assert.Equal("ALI-002", (await Find("ALI-002")).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Editar_cambia_los_datos_y_conserva_el_stock()
    {
        var before = await Find("ALI-001");
        var url = $"/api/productos/{before.GetProperty("id").GetInt64()}";

        var response = await Send(HttpMethod.Put, url, Body(code: "\"ALI-001\"", price: "99", expiration: "null", minStock: "0"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("99.00", after.GetProperty("precio").GetRawText());
        Assert.Equal(JsonValueKind.Null, after.GetProperty("fechaVencimiento").ValueKind);
        Assert.Equal(before.GetProperty("stock").GetInt32(), after.GetProperty("stock").GetInt32());
        Assert.Equal(after.GetRawText(), await _client.GetStringAsync(url));
    }

    [Fact]
    public async Task Dar_de_baja_responde_204_y_conserva_el_producto()
    {
        var id = (await Find("ACC-001")).GetProperty("id").GetInt64();

        var response = await _client.DeleteAsync($"/api/productos/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        Assert.False((await Find("ACC-001")).GetProperty("activo").GetBoolean());
        Assert.Equal(15, await Total());

        await Problem(await _client.DeleteAsync($"/api/productos/{id}"), HttpStatusCode.NotFound);
        await Problem(await Send(HttpMethod.Put, $"/api/productos/{id}", Body()), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Un_producto_que_no_existe_responde_404()
    {
        await Problem(await _client.GetAsync("/api/productos/999"), HttpStatusCode.NotFound);
        await Problem(await _client.DeleteAsync("/api/productos/999"), HttpStatusCode.NotFound);
        await Problem(await Send(HttpMethod.Put, "/api/productos/999", Body()), HttpStatusCode.NotFound);
    }

    public static TheoryData<string, string> InvalidBodies => new()
    {
        { "codigo", Body(code: "null") },
        { "codigo", Body(code: "\"  \"") },
        { "codigo", Body(code: $"\"{new string('a', 101)}\"") },
        { "nombre", Body(name: "\"\"") },
        { "nombre", Body(name: $"\"{new string('a', 101)}\"") },
        { "presentacion", Body(presentation: $"\"{new string('a', 61)}\"") },
        { "categoriaId", Body(category: "null") },
        { "precio", Body(price: "null") },
        { "precio", Body(price: "0") },
        { "precio", Body(price: "-1") },
        { "precio", Body(price: "12.505") },
        { "precio", Body(price: "12.500") },
        { "precio", Body(price: "1e2") },
        { "precio", Body(price: "1000000") },
        { "precio", Body(price: "\"12.50\"") },
        { "precio", Body(price: "{\"a\":[1]}") },
        { "stockMinimo", Body(minStock: "null") },
        { "stockMinimo", Body(minStock: "-1") },
        { "stockMinimo", Body(minStock: "1.5") },
        { "stockMinimo", Body(minStock: "\"3\"") },
        { "stockMinimo", Body(minStock: "3000000000") },
        { "fechaVencimiento", Body(expiration: "\"2027-02-30\"") },
        { "fechaVencimiento", Body(expiration: "\"01/05/2027\"") }
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Un_dato_invalido_responde_400_y_senala_el_campo(string field, string body)
    {
        var problem = await Problem(await Post(body), HttpStatusCode.BadRequest);

        Assert.Contains(problem.GetProperty("errors").EnumerateObject(), error => error.Name.EndsWith(field));
        Assert.Equal(15, await Total());
    }

    [Theory]
    [InlineData("0.01", "0.01")]
    [InlineData("12.5", "12.50")]
    [InlineData("12", "12.00")]
    [InlineData("0.29", "0.29")]
    [InlineData("1.15", "1.15")]
    [InlineData("999999.99", "999999.99")]
    public async Task El_precio_se_guarda_sin_perder_centimos(string sent, string expected)
    {
        var created = await (await Post(Body(price: sent))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expected, created.GetProperty("precio").GetRawText());
    }

    [Fact]
    public async Task Acepta_los_limites_de_texto()
    {
        var response = await Post(Body(code: $"\"{new string('a', 100)}\"", name: $"\"{new string('b', 100)}\"",
            presentation: $"\"{new string('c', 60)}\"", minStock: "2147483647"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Una_categoria_que_no_existe_responde_400()
    {
        var problem = await Problem(await Post(Body(category: "99")), HttpStatusCode.BadRequest);
        Assert.Equal("La categoría no existe.", problem.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("\"texto\"")]
    [InlineData("{\"codigo\":\"A\",\"codigo\":\"B\"}")]
    public async Task Un_cuerpo_vacio_o_mal_formado_responde_400_en_espanol(string body)
    {
        var problem = await Problem(await Post(body), HttpStatusCode.BadRequest);

        var text = problem.GetRawText();
        foreach (var english in new[] { "The ", "required", "invalid", "Path", "System." })
            Assert.DoesNotContain(english, text);
    }

    [Fact]
    public async Task Un_campo_repetido_responde_400()
    {
        await Problem(await Post(Body().TrimEnd('}') + ",\"precio\":1}"), HttpStatusCode.BadRequest);
        Assert.Equal(15, await Total());
    }

    [Fact]
    public async Task Un_precio_que_es_un_objeto_no_oculta_los_demas_errores()
    {
        var problem = await Problem(await Post(Body(name: "\"\"", price: "{\"a\":[1]}")), HttpStatusCode.BadRequest);
        Assert.Equal(["nombre", "precio"], problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).Order());
    }

    [Fact]
    public async Task Si_falta_el_precio_hay_un_solo_mensaje()
    {
        var problem = await Problem(await Post(Body(price: "null")), HttpStatusCode.BadRequest);
        var message = Assert.Single(problem.GetProperty("errors").GetProperty("precio").EnumerateArray());
        Assert.Equal("El precio es obligatorio.", message.GetString());
    }

    [Fact]
    public async Task Otro_formato_responde_415_y_otro_metodo_405()
    {
        await Problem(await Send(HttpMethod.Post, "/api/productos", "a=1", "text/plain"), HttpStatusCode.UnsupportedMediaType);
        await Problem(await Send(HttpMethod.Patch, "/api/productos", "{}"), HttpStatusCode.MethodNotAllowed);
    }
}

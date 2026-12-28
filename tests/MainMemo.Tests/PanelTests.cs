using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MainMemo.Tests;

public class PanelTests(App app) : IClassFixture<App>
{
    private string Jwt(string email = App.Email, string audience = App.Audience, int minutes = 30, SecurityKey? key = null) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = $"https://{App.AccessDomain}", Audience = audience,
        IssuedAt = app.Time.GetUtcNow().UtcDateTime.AddHours(-1), NotBefore = app.Time.GetUtcNow().UtcDateTime.AddHours(-1),
        Expires = app.Time.GetUtcNow().UtcDateTime.AddMinutes(minutes),
        Claims = new Dictionary<string, object> { ["email"] = email },
        SigningCredentials = new SigningCredentials(key ?? app.AccessKeys.Key, SecurityAlgorithms.RsaSha256),
    });

    private HttpClient Panel(string? jwt = null)
    {
        var http = app.CreateClient();
        http.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", jwt ?? Jwt());
        http.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        return http;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement;
    }

    private async Task<long> Workspace(HttpClient http) => (await Json(await http.GetAsync("/api/me"))).GetProperty("personalWorkspaceId").GetInt64();

    private async Task<(long Area, long Topic, long Subtopic)> Tree(HttpClient http, string name)
    {
        var area = (await Json(await http.PostAsJsonAsync("/api/areas", new { workspaceId = await Workspace(http), name }))).GetProperty("id").GetInt64();
        var topic = (await Json(await http.PostAsJsonAsync("/api/topics", new { areaId = area, name = "Tópico" }))).GetProperty("id").GetInt64();
        var sub = (await Json(await http.PostAsJsonAsync("/api/subtopics", new { topicId = topic, name = "Geral" }))).GetProperty("id").GetInt64();
        return (area, topic, sub);
    }

    private static async Task<long> Memory(HttpClient http, long subtopicId, string content) =>
        (await Json(await http.PostAsJsonAsync("/api/memories", new { subtopicId, content }))).GetProperty("id").GetInt64();

    [Fact(DisplayName = "PN-02 e PN-03: /api sem JWT válido responde 403")]
    public async Task RequiresValidAccessToken()
    {
        using var anonymous = app.CreateClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await anonymous.GetAsync("/api/me")).StatusCode);
        anonymous.DefaultRequestHeaders.Add("Cf-Access-Authenticated-User-Email", App.Email);
        Assert.Equal(HttpStatusCode.Forbidden, (await anonymous.GetAsync("/api/me")).StatusCode);

        var otherKey = new FakeAccessKeys().Key;
        foreach (var bad in new[] { "lixo", Jwt(audience: "outro"), Jwt(minutes: -30), Jwt(key: otherKey), Jwt(email: "desconhecido@example.com") })
        {
            using var http = Panel(bad);
            Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync("/api/me")).StatusCode);
        }
        using var valid = Panel();
        Assert.Equal(HttpStatusCode.OK, (await valid.GetAsync("/api/me")).StatusCode);
    }

    [Fact(DisplayName = "PN-05: escrita sem cabeçalho, de outra origem ou sem JSON é recusada")]
    public async Task Csrf()
    {
        using var http = Panel();
        var workspaceId = await Workspace(http);

        var foreign = new HttpRequestMessage(HttpMethod.Post, "/api/areas") { Content = JsonContent.Create(new { workspaceId, name = "x" }) };
        foreign.Headers.Add("Origin", "https://malicioso.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await http.SendAsync(foreign)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await http.PostAsync("/api/areas", new StringContent("name=x"))).StatusCode);
        http.DefaultRequestHeaders.Remove("X-Requested-With");
        Assert.Equal(HttpStatusCode.Forbidden, (await http.PostAsJsonAsync("/api/areas", new { workspaceId, name = "x" })).StatusCode);
    }

    [Fact(DisplayName = "RN-04 a RN-06: renomear, mover e excluir estrutura só quando vazia")]
    public async Task Structure()
    {
        using var http = Panel();
        var (area, topic, sub) = await Tree(http, "Estrutura");
        var (otherArea, _, _) = await Tree(http, "Destino");

        await Json(await http.PatchAsJsonAsync($"/api/topics/{topic}", new { name = "Renomeado", areaId = otherArea }));
        Assert.Equal(HttpStatusCode.Conflict, (await http.PatchAsJsonAsync($"/api/areas/{area}", new { name = "destino" })).StatusCode);

        var memory = await Memory(http, sub, "ocupa o subtópico");
        await Json(await http.DeleteAsync($"/api/memories/{memory}?expectedVersion=1"));
        var refused = await http.DeleteAsync($"/api/subtopics/{sub}");
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("lixeira", await refused.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/trash/{memory}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/subtopics/{sub}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/areas/{area}")).StatusCode);
    }

    [Fact(DisplayName = "RN-25, RN-32 e fase 3: editar, reverter, excluir, restaurar com ligações")]
    public async Task HistoryAndTrash()
    {
        using var http = Panel();
        var (_, _, sub) = await Tree(http, "Histórico");
        var whole = await Memory(http, sub, "descrição");
        var id = await Memory(http, sub, "original");
        await Json(await http.PutAsJsonAsync($"/api/memories/{whole}/links/{id}", new { kind = "part", position = 3 }));
        await Json(await http.PutAsJsonAsync($"/api/memories/{id}", new { expectedVersion = 1, content = "editado", external = true }));

        var reverted = await Json(await http.PostAsJsonAsync($"/api/memories/{id}/revert", new { expectedVersion = 2, toVersion = 1 }));
        var history = await Json(await http.GetAsync($"/api/memories/{id}/history"));
        Assert.Equal(3, reverted.GetProperty("version").GetInt32());
        Assert.Equal(["original", "editado", "original"], history.GetProperty("versions").EnumerateArray().Select(v => v.GetProperty("content").GetString()!));

        await Json(await http.DeleteAsync($"/api/memories/{id}?expectedVersion=3"));
        var trash = await Json(await http.GetAsync($"/api/workspaces/{await Workspace(http)}/trash"));
        Assert.Contains(trash.EnumerateArray(), t => t.GetProperty("id").GetInt64() == id);

        var twin = await Memory(http, sub, "original");
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsync($"/api/trash/{id}/restore", null)).StatusCode);
        await Json(await http.DeleteAsync($"/api/memories/{twin}?expectedVersion=1"));
        await Json(await http.PostAsync($"/api/trash/{id}/restore", null));
        Assert.Equal(id, (await Json(await http.GetAsync($"/api/memories/{whole}"))).GetProperty("related")[0].GetProperty("id").GetInt64());
    }

    [Fact(DisplayName = "Painel: conflito de versão devolve 409 com o estado atual; mover e buscar")]
    public async Task ConflictMoveAndSearch()
    {
        using var http = Panel();
        var (_, topic, sub) = await Tree(http, "Conflito");
        var id = await Memory(http, sub, "ornitorrinco azul");
        var target = (await Json(await http.PostAsJsonAsync("/api/subtopics", new { topicId = topic, name = "Outro" }))).GetProperty("id").GetInt64();

        var conflict = await http.PutAsJsonAsync($"/api/memories/{id}", new { expectedVersion = 7, content = "novo" });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Contains("ornitorrinco", await conflict.Content.ReadAsStringAsync());

        await Json(await http.PostAsJsonAsync($"/api/memories/{id}/move", new { subtopicId = target }));
        var found = await Json(await http.GetAsync($"/api/workspaces/{await Workspace(http)}/search?q=ornitorrinco"));
        Assert.Equal(target, found.GetProperty("results")[0].GetProperty("subtopicId").GetInt64());
    }

    [Fact(DisplayName = "PN-07: clientes criados pelo painel valem na hora, e o token não reaparece")]
    public async Task Clients()
    {
        using var http = Panel();
        var created = await Json(await http.PostAsJsonAsync("/api/clients", new { name = "Gemini", transport = "url" }));
        var token = created.GetProperty("token").GetString()!;
        var id = created.GetProperty("client").GetProperty("id").GetInt64();

        await using (var web = await app.Connect(token, "url", "gemini")) await web.Call("workspace_list");
        Assert.DoesNotContain(token, await (await http.GetAsync("/api/clients")).Content.ReadAsStringAsync());

        var rotated = (await Json(await http.PostAsync($"/api/clients/{id}/rotate", null))).GetProperty("token").GetString()!;
        await Assert.ThrowsAnyAsync<Exception>(() => app.Connect(token, "url", "gemini"));
        await using (var web = await app.Connect(rotated, "url", "gemini")) await web.Call("workspace_list");
        await Json(await http.PostAsync($"/api/clients/{id}/revoke", null));
        await Assert.ThrowsAnyAsync<Exception>(() => app.Connect(rotated, "url", "gemini"));
    }
}

public class DevelopmentTests
{
    [Fact(DisplayName = "PN-08: usuário fixo só em Development; em produção falha")]
    public async Task DevUserOnlyInDevelopment()
    {
        await using var development = new App { Environment_ = "Development" };
        await development.InitializeAsync();
        await using var production = new App();
        await production.InitializeAsync();

        Assert.Equal(HttpStatusCode.OK, (await development.CreateClient().GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await production.CreateClient().GetAsync("/api/me")).StatusCode);
    }
}

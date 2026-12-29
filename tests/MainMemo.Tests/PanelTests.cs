using System.Net;
using System.Net.Http.Json;

namespace MainMemo.Tests;

public class PanelTests(App app) : IClassFixture<App>
{
    [Fact(DisplayName = "PN-02: /api sem sessão responde 401")]
    public async Task RequiresSession()
    {
        using var visitor = app.Visitor();

        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/me")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await visitor.GetAsync("/api/clients")).StatusCode
        );
    }

    [Fact(DisplayName = "PN-05: escrita sem cabeçalho, de outra origem ou sem JSON é recusada")]
    public async Task Csrf()
    {
        using var http = await app.SignedIn();
        var workspaceId = await http.PersonalWorkspace();

        var foreign = new HttpRequestMessage(HttpMethod.Post, "/api/areas")
        {
            Content = JsonContent.Create(new { workspaceId, name = "x" }),
        };
        foreign.Headers.Add("Origin", "https://malicioso.example");

        Assert.Equal(HttpStatusCode.Forbidden, (await http.SendAsync(foreign)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await http.PostAsync("/api/areas", new StringContent("name=x"))).StatusCode
        );

        http.DefaultRequestHeaders.Remove("X-Requested-With");
        var withoutHeader = await http.PostAsJsonAsync(
            "/api/areas",
            new { workspaceId, name = "x" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, withoutHeader.StatusCode);
    }

    [Fact(DisplayName = "RN-04 a RN-06: renomear, mover e excluir estrutura só quando vazia")]
    public async Task Structure()
    {
        using var http = await app.SignedIn();
        var (area, topic, subtopic) = await http.Tree("Estrutura");
        var (otherArea, _, _) = await http.Tree("Destino");

        await (
            await http.PatchAsJsonAsync(
                $"/api/topics/{topic}",
                new { name = "Renomeado", areaId = otherArea }
            )
        ).Json();
        var sameName = await http.PatchAsJsonAsync($"/api/areas/{area}", new { name = "destino" });
        Assert.Equal(HttpStatusCode.Conflict, sameName.StatusCode);

        var memory = await http.Memory(subtopic, "ocupa o subtópico");
        await (await http.DeleteAsync($"/api/memories/{memory}?expectedVersion=1")).Json();

        var refused = await http.DeleteAsync($"/api/subtopics/{subtopic}");
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("lixeira", await refused.Content.ReadAsStringAsync());

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await http.DeleteAsync($"/api/trash/{memory}")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await http.DeleteAsync($"/api/subtopics/{subtopic}")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await http.DeleteAsync($"/api/areas/{area}")).StatusCode
        );
    }

    [Fact(DisplayName = "RN-25, RN-32 e fase 3: editar, reverter, excluir, restaurar com ligações")]
    public async Task HistoryAndTrash()
    {
        using var http = await app.SignedIn();
        var (_, _, subtopic) = await http.Tree("Histórico");
        var whole = await http.Memory(subtopic, "descrição");
        var id = await http.Memory(subtopic, "original");

        await (
            await http.PutAsJsonAsync(
                $"/api/memories/{whole}/links/{id}",
                new { kind = "part", position = 3 }
            )
        ).Json();
        await (
            await http.PutAsJsonAsync(
                $"/api/memories/{id}",
                new
                {
                    expectedVersion = 1,
                    content = "editado",
                    external = true,
                }
            )
        ).Json();

        var reverted = await (
            await http.PostAsJsonAsync(
                $"/api/memories/{id}/revert",
                new { expectedVersion = 2, toVersion = 1 }
            )
        ).Json();
        var history = await (await http.GetAsync($"/api/memories/{id}/history")).Json();

        Assert.Equal(3, reverted.GetProperty("version").GetInt32());
        Assert.Equal(
            ["original", "editado", "original"],
            history
                .GetProperty("versions")
                .EnumerateArray()
                .Select(v => v.GetProperty("content").GetString()!)
        );

        await (await http.DeleteAsync($"/api/memories/{id}?expectedVersion=3")).Json();
        var workspaceId = await http.PersonalWorkspace();
        var trash = await (await http.GetAsync($"/api/workspaces/{workspaceId}/trash")).Json();
        Assert.Contains(trash.EnumerateArray(), item => item.GetProperty("id").GetInt64() == id);

        var twin = await http.Memory(subtopic, "original");
        var blocked = await http.PostAsync($"/api/trash/{id}/restore", null);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);

        await (await http.DeleteAsync($"/api/memories/{twin}?expectedVersion=1")).Json();
        await (await http.PostAsync($"/api/trash/{id}/restore", null)).Json();

        var read = await (await http.GetAsync($"/api/memories/{whole}")).Json();
        Assert.Equal(id, read.GetProperty("related")[0].GetProperty("id").GetInt64());
    }

    [Fact(
        DisplayName = "Painel: conflito de versão devolve 409 com o estado atual; mover e buscar"
    )]
    public async Task ConflictMoveAndSearch()
    {
        using var http = await app.SignedIn();
        var (_, topic, subtopic) = await http.Tree("Conflito");
        var id = await http.Memory(subtopic, "ornitorrinco azul");
        var target = await (
            await http.PostAsJsonAsync("/api/subtopics", new { topicId = topic, name = "Outro" })
        ).Id();

        var conflict = await http.PutAsJsonAsync(
            $"/api/memories/{id}",
            new { expectedVersion = 7, content = "novo" }
        );
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Contains("ornitorrinco", await conflict.Content.ReadAsStringAsync());

        await (
            await http.PostAsJsonAsync($"/api/memories/{id}/move", new { subtopicId = target })
        ).Json();
        var workspaceId = await http.PersonalWorkspace();
        var found = await (
            await http.GetAsync($"/api/workspaces/{workspaceId}/search?q=ornitorrinco")
        ).Json();

        Assert.Equal(target, found.GetProperty("results")[0].GetProperty("subtopicId").GetInt64());
    }

    [Fact(
        DisplayName = "PN-07: clientes criados pelo painel valem na hora, e o token não reaparece"
    )]
    public async Task Clients()
    {
        using var http = await app.SignedIn();
        var created = await (
            await http.PostAsJsonAsync("/api/clients", new { name = "Gemini", transport = "url" })
        ).Json();
        var token = created.GetProperty("token").GetString()!;
        var id = created.GetProperty("client").GetProperty("id").GetInt64();

        await using (var web = await app.Connect(token, "url", "gemini"))
        {
            await web.Call("workspace_list");
        }

        Assert.DoesNotContain(
            token,
            await (await http.GetAsync("/api/clients")).Content.ReadAsStringAsync()
        );

        var rotation = await (await http.PostAsync($"/api/clients/{id}/rotate", null)).Json();
        var rotated = rotation.GetProperty("token").GetString()!;
        await Assert.ThrowsAnyAsync<Exception>(() => app.Connect(token, "url", "gemini"));

        await using (var web = await app.Connect(rotated, "url", "gemini"))
        {
            await web.Call("workspace_list");
        }

        await (await http.PostAsync($"/api/clients/{id}/revoke", null)).Json();
        await Assert.ThrowsAnyAsync<Exception>(() => app.Connect(rotated, "url", "gemini"));
    }
}

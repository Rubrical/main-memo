using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MainMemo.Tests;

/// <summary>O que o painel faz, por HTTP: cookie de sessão e cabeçalho contra CSRF.</summary>
public static class PanelClient
{
    public static HttpClient Visitor(this App app)
    {
        var http = app.CreateClient();
        http.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        return http;
    }

    public static Task<HttpResponseMessage> Login(
        this HttpClient http,
        string email,
        string password = App.Password
    ) => http.PostAsJsonAsync("/api/auth/login", new { email, password });

    public static async Task<HttpClient> SignedIn(this App app, string email = App.Email)
    {
        var http = app.Visitor();
        var response = await http.Login(email);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        return http;
    }

    public static async Task<JsonElement> Json(this HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {text}");

        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    public static async Task<long> Id(this HttpResponseMessage response) =>
        (await response.Json()).GetProperty("id").GetInt64();

    public static async Task<long> PersonalWorkspace(this HttpClient http) =>
        (await (await http.GetAsync("/api/me")).Json())
            .GetProperty("personalWorkspaceId")
            .GetInt64();

    /// <summary>Área, tópico e subtópico novos no workspace.</summary>
    public static async Task<(long Area, long Topic, long Subtopic)> Tree(
        this HttpClient http,
        string name,
        long? workspaceId = null
    )
    {
        workspaceId ??= await http.PersonalWorkspace();

        var area = await (await http.PostAsJsonAsync("/api/areas", new { workspaceId, name })).Id();
        var topic = await (
            await http.PostAsJsonAsync("/api/topics", new { areaId = area, name = "Tópico" })
        ).Id();
        var subtopic = await (
            await http.PostAsJsonAsync("/api/subtopics", new { topicId = topic, name = "Geral" })
        ).Id();

        return (area, topic, subtopic);
    }

    public static async Task<long> Memory(this HttpClient http, long subtopicId, string content) =>
        await (await http.PostAsJsonAsync("/api/memories", new { subtopicId, content })).Id();
}

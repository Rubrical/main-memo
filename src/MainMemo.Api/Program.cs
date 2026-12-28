using MainMemo.Api.Auth;
using MainMemo.Api.Cli;
using MainMemo.Api.Endpoints;
using MainMemo.Api.Mcp;
using MainMemo.Core;
using MainMemo.Core.Auth;
using MainMemo.Core.Data;
using MainMemo.Core.Jobs;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMainMemo();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IAccessKeys, CloudflareAccessKeys>().AddHttpClient();
builder.Services.AddOpenApi();
builder.Services.AddMemoMcp();
if (builder.Configuration.GetValue("SCHEDULER_ENABLED", true)) builder.Services.AddHostedService<Scheduler>();
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    foreach (var network in new[] { "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16" }) o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
});

var app = builder.Build();
var bootstrap = app.Configuration["BOOTSTRAP_EMAIL"];
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MemoDb>();
    await db.Database.MigrateAsync();
    if (!string.IsNullOrWhiteSpace(bootstrap)) await db.EnsureUser(bootstrap, scope.ServiceProvider.GetRequiredService<TimeProvider>());
    if (args is ["client", ..]) return await ClientCommand.Run(scope.ServiceProvider, args);
    await app.Services.GetRequiredService<ClientRegistry>().Load(db);
}

app.UseForwardedHeaders();
app.UseMiddleware<UrlTokenMiddleware>(); // TK-16: antes do roteamento
app.UseRouting();                        // TK-17
app.UseMiddleware<ErrorMiddleware>();
app.UseWhen(c => c.Request.Path.StartsWithSegments("/mcp"), mcp => mcp.UseMiddleware<McpAuthMiddleware>());
app.UseWhen(c => c.Request.Path.StartsWithSegments("/api"), api => api.UseMiddleware<PanelAuthMiddleware>());

app.MapGet("/health", () => Results.Ok(new { status = "ok" })); // OP-01: sem banco
app.MapGet("/health/db", async (MemoDb db) => await db.Database.CanConnectAsync() ? Results.Ok() : Results.StatusCode(503));
app.MapMcp("/mcp");
app.MapPanelApi();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

await app.RunAsync();
return 0;

public partial class Program;

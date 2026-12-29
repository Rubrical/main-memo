using MainMemo.Api.Cli;
using MainMemo.Api.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiServices();

var app = builder.Build();
await app.PrepareDatabase();

if (AdminCommands.Matches(args))
{
    return await AdminCommands.Run(app.Services, args);
}

await app.EnsureFirstAdmin();
await app.LoadClientCache();
app.UseApiPipeline();

await app.RunAsync();
return 0;

public partial class Program;

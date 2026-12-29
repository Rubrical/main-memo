using MainMemo.Api.Cli;
using MainMemo.Api.Hosting;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog(
    (context, logger) => logger.ReadFrom.Configuration(context.Configuration),
    preserveStaticLogger: true); // cada host com o seu logger: os testes sobem vários ao mesmo tempo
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

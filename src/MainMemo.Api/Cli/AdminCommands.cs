using MainMemo.Core;
using static MainMemo.Api.Cli.CommandLine;

namespace MainMemo.Api.Cli;

public static class AdminCommands
{
    public static bool Matches(string[] args) => args is ["client" or "user", ..];

    public static async Task<int> Run(IServiceProvider services, string[] args)
    {
        await using var scope = services.CreateAsyncScope();

        try
        {
            return args[0] == "user"
                ? await UserCommand.Run(scope.ServiceProvider, args)
                : await ClientCommand.Run(scope.ServiceProvider, args);
        }
        catch (DomainException error)
        {
            return Fail(error.Message);
        }
    }
}

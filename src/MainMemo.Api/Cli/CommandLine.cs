namespace MainMemo.Api.Cli;

public static class CommandLine
{
    /// <summary>O valor que vem depois de "--nome".</summary>
    public static string? Option(this string[] args, string name)
    {
        var index = Array.IndexOf(args, $"--{name}");

        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    public static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}

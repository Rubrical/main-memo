using Microsoft.Extensions.Logging;

namespace MainMemo.Tests;

public class LogCapture : ILoggerProvider, ILogger
{
    private readonly List<string> lines = [];

    public string Text
    {
        get
        {
            lock (lines)
                return string.Join('\n', lines);
        }
    }

    public ILogger CreateLogger(string category) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel level) => true;

    public void Log<TState>(
        LogLevel level,
        EventId id,
        TState state,
        Exception? error,
        Func<TState, Exception?, string> format
    )
    {
        lock (lines)
            lines.Add($"{format(state, error)} {error}");
    }

    public void Dispose() { }
}

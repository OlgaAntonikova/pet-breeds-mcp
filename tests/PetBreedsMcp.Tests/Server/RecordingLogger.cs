using Microsoft.Extensions.Logging;

namespace PetBreedsMcp.Tests.Server;

/// <summary>Keeps what is logged, for the tests of the failure paths (OPS-LOG-2).</summary>
internal sealed class RecordingLogger : ILogger
{
    private string? scope;

    public List<(LogLevel Level, string Message, Exception? Exception, string? Scope)> Records { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        scope = state.ToString();
        return new ScopeEnd(this);
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Records.Add((logLevel, formatter(state, exception), exception, scope));

    private sealed class ScopeEnd(RecordingLogger logger) : IDisposable
    {
        public void Dispose() => logger.scope = null;
    }
}

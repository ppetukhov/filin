using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

namespace Filin.ProjectionStore.AdoNet.Tests.Internal;

sealed record TestLogEntry(LogLevel Level, EventId EventId, string Message, Exception? Exception);

sealed class TestLoggerFactory : ILoggerFactory
{
    public ConcurrentQueue<TestLogEntry> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName) => new TestLogger(this);

    public void AddProvider(ILoggerProvider provider)
    {
    }

    public void Dispose()
    {
    }

    sealed class TestLogger(TestLoggerFactory owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            owner.Entries.Enqueue(new TestLogEntry(logLevel, eventId, formatter(state, exception), exception));
    }
}

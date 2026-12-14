using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace MonexUp.UnitTests.Helpers
{
    /// <summary>Logger de teste que guarda mensagem formatada, estado estruturado e exceção completa de cada entrada.</summary>
    public class CapturingLogger<T> : ILogger<T>
    {
        private readonly ConcurrentQueue<string> _entries = new();

        public IReadOnlyList<string> Entries => _entries.ToArray();

        /// <summary>Todo o texto logado (mensagem, valores estruturados e exceção) numa só string.</summary>
        public string AllText => string.Join("\n", _entries);

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var text = formatter(state, exception);
            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
                text += " | " + string.Join(";", pairs.Select(p => $"{p.Key}={p.Value}"));
            if (exception != null)
                text += " | " + exception;
            _entries.Enqueue($"{logLevel}: {text}");
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }
}

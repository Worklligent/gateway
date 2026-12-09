using StackExchange.Redis;
using Worklligent.Gateway.Application.Runtime.Ports;

namespace Worklligent.Gateway.Adapter.Redis;

public sealed class RedisWorkerRegistry(string? connectionString) : IWorkerRegistry, IDisposable
{
    private ConnectionMultiplexer? connection;

    public async Task<bool> TryInitializeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        var options = ConfigurationOptions.Parse(connectionString);
        options.AbortOnConnectFail = true;
        options.ConnectRetry = 0;

        var candidate = await ConnectionMultiplexer.ConnectAsync(options);
        if (cancellationToken.IsCancellationRequested || !candidate.IsConnected)
        {
            candidate.Dispose();
            cancellationToken.ThrowIfCancellationRequested();
            return false;
        }

        connection = candidate;
        return true;
    }

    public void Dispose() => connection?.Dispose();
}

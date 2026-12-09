using Worklligent.Gateway.Application.Runtime.Ports;

namespace Worklligent.Gateway.Adapter.SmeClient;

public sealed class SmeClientManager : ISmeClientManager
{
    public bool Initialized { get; private set; }

    public Task InitializeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Initialized = true;
        return Task.CompletedTask;
    }
}

namespace Worklligent.Gateway.Application.Runtime.Ports;

public interface ICoordinationSource
{
    Task ConnectAsync(CancellationToken cancellationToken);

    Task<int> LoadShardCountAsync(CancellationToken cancellationToken);

    Task InitializeSmeCacheAsync(CancellationToken cancellationToken);

    Task InitializeTaskQueueCacheAsync(CancellationToken cancellationToken);

    Task StartWatchersAsync(CancellationToken cancellationToken);
}
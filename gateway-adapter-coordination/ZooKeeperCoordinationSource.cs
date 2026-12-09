using Worklligent.Gateway.Application.Runtime.Ports;

namespace Worklligent.Gateway.Adapter.Coordination;

public sealed class ZooKeeperCoordinationSource : ICoordinationSource
{
    public Task ConnectAsync(CancellationToken cancellationToken) => Unavailable(cancellationToken);

    public async Task<int> LoadShardCountAsync(CancellationToken cancellationToken)
    {
        await Unavailable(cancellationToken);
        throw new InvalidOperationException("No shard count was loaded.");
    }

    public Task InitializeSmeCacheAsync(CancellationToken cancellationToken) => Unavailable(cancellationToken);
    public Task InitializeTaskQueueCacheAsync(CancellationToken cancellationToken) => Unavailable(cancellationToken);
    public Task StartWatchersAsync(CancellationToken cancellationToken) => Unavailable(cancellationToken);

    private static Task Unavailable(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        throw new NotSupportedException(
            $"ZooKeeper initialization requires the producer contracts for {CoordinationPaths.Config}, " +
            $"{CoordinationPaths.SmeShards}, and {CoordinationPaths.TaskQueueInstances}.");
    }
}

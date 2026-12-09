namespace Worklligent.Gateway.Application.Runtime.Models;

public sealed record GatewayRuntimeSnapshot
{
    public bool CoreConfigurationValid { get; init; }

    public bool ZooKeeperConnected { get; init; }

    public bool SharedConfigurationLoaded { get; init; }

    public int? ShardCount { get; init; }

    public bool SmeCacheInitialized { get; init; }

    public bool TaskQueueCacheInitialized { get; init; }

    public WorkerRegistryHealth WorkerRegistryHealth { get; init; }
        = WorkerRegistryHealth.Degraded;

    public string? WorkerRegistryDiagnostic { get; init; }

    public bool CoreRoutingReady =>
        CoreConfigurationValid &&
        ZooKeeperConnected &&
        SharedConfigurationLoaded &&
        ShardCount is > 0 &&
        SmeCacheInitialized &&
        TaskQueueCacheInitialized;
}
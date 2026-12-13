namespace Worklligent.Gateway.Application.Runtime.Models;

public sealed record GatewayRuntimeSnapshot
{
    public bool CoreConfigurationValid { get; init; }

    public bool ZooKeeperConnected { get; init; }

    public bool CoordinationRefreshPending { get; init; }

    public IReadOnlyDictionary<int, SmeOwner> SmeShards { get; init; }
        = System.Collections.Immutable.ImmutableDictionary<int, SmeOwner>.Empty;

    public IReadOnlyDictionary<Guid, TaskQueueInstance> TaskQueueInstances { get; init; }
        = System.Collections.Immutable.ImmutableDictionary<Guid, TaskQueueInstance>.Empty;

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
        !CoordinationRefreshPending &&
        SharedConfigurationLoaded &&
        ShardCount is > 0 and <= short.MaxValue &&
        SmeCacheInitialized &&
        TaskQueueCacheInitialized;
}

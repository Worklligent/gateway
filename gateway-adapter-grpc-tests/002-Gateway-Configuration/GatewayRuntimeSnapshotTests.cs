using Worklligent.Gateway.Application.Runtime.Models;

namespace Worklligent.Gateway.Adapter.Grpc.Tests.WL_GW_002;

public class GatewayRuntimeSnapshotTests
{
    [Fact]
    public void CoreRoutingReady_IsFalse_WhenRequiredInitializationIsIncomplete()
    {
        var state = new GatewayRuntimeSnapshot
        {
            CoreConfigurationValid = true,
            ZooKeeperConnected = true,
            SharedConfigurationLoaded = true,
            ShardCount = 4,
            SmeCacheInitialized = true,
            TaskQueueCacheInitialized = false,
            WorkerRegistryHealth = WorkerRegistryHealth.Healthy
        };

        Assert.False(state.CoreRoutingReady);
    }

    [Fact]
    public void CoreRoutingReady_IsTrue_WhenRequiredInitializationIsComplete()
    {
        var state = new GatewayRuntimeSnapshot
        {
            CoreConfigurationValid = true,
            ZooKeeperConnected = true,
            SharedConfigurationLoaded = true,
            ShardCount = 4,
            SmeCacheInitialized = true,
            TaskQueueCacheInitialized = true,
            WorkerRegistryHealth = WorkerRegistryHealth.Healthy
        };

        Assert.True(state.CoreRoutingReady);
    }

    [Fact]
    public void CoreRoutingReady_DoesNotDependOnWorkerRegistryHealth()
    {
        var state = new GatewayRuntimeSnapshot
        {
            CoreConfigurationValid = true,
            ZooKeeperConnected = true,
            SharedConfigurationLoaded = true,
            ShardCount = 4,
            SmeCacheInitialized = true,
            TaskQueueCacheInitialized = true,
            WorkerRegistryHealth = WorkerRegistryHealth.Degraded
        };

        Assert.True(state.CoreRoutingReady);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(32768)]
    public void CoreRoutingReady_IsFalse_WhenShardCountIsInvalid(int? shardCount)
    {
        var state = new GatewayRuntimeSnapshot
        {
            CoreConfigurationValid = true,
            ZooKeeperConnected = true,
            SharedConfigurationLoaded = true,
            ShardCount = shardCount,
            SmeCacheInitialized = true,
            TaskQueueCacheInitialized = true
        };

        Assert.False(state.CoreRoutingReady);
    }
}

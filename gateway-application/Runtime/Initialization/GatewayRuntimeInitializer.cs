using Worklligent.Gateway.Application.Runtime.Models;
using Worklligent.Gateway.Application.Runtime.Ports;

namespace Worklligent.Gateway.Application.Runtime.Initialization;

public sealed class GatewayRuntimeInitializer(
    GatewayRuntimeState state,
    ICoordinationSource coordination,
    ISmeClientManager smeClientManager,
    ITaskQueueClientManager taskQueueClientManager,
    IWorkerRegistry workerRegistry)
{
    public Task InitializeAsync(bool coreConfigurationValid, CancellationToken cancellationToken)
    {
        state.Update(snapshot => snapshot with { CoreConfigurationValid = coreConfigurationValid });
        var registryInitialization = InitializeWorkerRegistryAsync(cancellationToken);
        var coreInitialization = InitializeCoreAsync(coreConfigurationValid, cancellationToken);
        return Task.WhenAll(coreInitialization, registryInitialization);
    }

    private async Task InitializeCoreAsync(bool coreConfigurationValid, CancellationToken cancellationToken)
    {
        if (!coreConfigurationValid)
        {
            return;
        }

        try
        {
            await coordination.ConnectAsync(cancellationToken);
            state.Update(snapshot => snapshot with { ZooKeeperConnected = true });

            var shardCount = await coordination.LoadShardCountAsync(cancellationToken);
            state.Update(snapshot => snapshot with
            {
                SharedConfigurationLoaded = true,
                ShardCount = shardCount is > 0 and <= short.MaxValue ? shardCount : null
            });

            if (shardCount is <= 0 or > short.MaxValue)
            {
                return;
            }

            await coordination.InitializeSmeCacheAsync(cancellationToken);
            await coordination.InitializeTaskQueueCacheAsync(cancellationToken);
            await smeClientManager.InitializeAsync(cancellationToken);
            await taskQueueClientManager.InitializeAsync(cancellationToken);
            await coordination.StartWatchersAsync(cancellationToken);

            state.Update(snapshot => snapshot with
            {
                SmeCacheInitialized = true,
                TaskQueueCacheInitialized = true
            });
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            state.Update(snapshot => snapshot with
            {
                SmeCacheInitialized = false,
                TaskQueueCacheInitialized = false
            });
        }
    }

    private async Task InitializeWorkerRegistryAsync(CancellationToken cancellationToken)
    {
        bool healthy;
        try
        {
            healthy = await workerRegistry.TryInitializeAsync(cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            healthy = false;
        }

        state.Update(snapshot => snapshot with
        {
            WorkerRegistryHealth = healthy ? WorkerRegistryHealth.Healthy : WorkerRegistryHealth.Degraded,
            WorkerRegistryDiagnostic = healthy ? null : "Redis Worker Registry initialization failed."
        });
    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Worklligent.Gateway.Application.Runtime.Initialization;
using Worklligent.Gateway.Application.Runtime.Models;
using Worklligent.Gateway.Application.Runtime.Ports;
using Worklligent.Gateway.Bootstrap.Configuration;

namespace Worklligent.Gateway.Adapter.Grpc.Tests.WL_GW_002;

public class GatewayRuntimeInitializerTests
{
    [Fact]
    public async Task LoadsShardCountFromCoordinationAndInitializesEmptyCachesAndManagers()
    {
        var state = new GatewayRuntimeState();
        var startup = new StartupPorts();
        Assert.Null(state.Current.ShardCount);

        await CreateInitializer(state, startup).InitializeAsync(true, CancellationToken.None);

        Assert.Equal(7, state.Current.ShardCount);
        Assert.True(state.Current.CoreRoutingReady);
        Assert.True(state.Current.SmeCacheInitialized);
        Assert.True(state.Current.TaskQueueCacheInitialized);
        Assert.Equal(WorkerRegistryHealth.Healthy, state.Current.WorkerRegistryHealth);
        Assert.Equal(
            new[]
            {
                "connect",
                "config",
                "sme-cache",
                "tq-cache",
                "sme-manager",
                "tq-manager",
                "watch"
            },
            startup.CoreSteps);
    }

    [Theory]
    [InlineData("configuration")]
    [InlineData("connect")]
    [InlineData("config")]
    [InlineData("sme-cache")]
    [InlineData("tq-cache")]
    [InlineData("sme-manager")]
    [InlineData("tq-manager")]
    [InlineData("watch")]
    public async Task IncompleteCoreStartupRemainsNotReady(string failedStep)
    {
        var state = new GatewayRuntimeState();
        var startup = new StartupPorts { FailedStep = failedStep };

        await CreateInitializer(state, startup)
            .InitializeAsync(failedStep != "configuration", CancellationToken.None);

        Assert.False(state.Current.CoreRoutingReady);

        if (failedStep is "configuration" or "connect" or "config")
        {
            Assert.Null(state.Current.ShardCount);
        }
    }

    [Fact]
    public async Task InvalidCoordinationShardCountHasNoFallback()
    {
        var state = new GatewayRuntimeState();

        await CreateInitializer(state, new StartupPorts { ShardCount = 0 })
            .InitializeAsync(true, CancellationToken.None);

        Assert.True(state.Current.SharedConfigurationLoaded);
        Assert.Null(state.Current.ShardCount);
        Assert.False(state.Current.CoreRoutingReady);
    }

    [Fact]
    public async Task PendingAndFailedRedisInitializationDoesNotBlockReadiness()
    {
        var state = new GatewayRuntimeState();
        var pendingRedis =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var startup = new StartupPorts
        {
            RegistryResult = pendingRedis.Task
        };

        var initialization = CreateInitializer(state, startup)
            .InitializeAsync(true, CancellationToken.None);

        Assert.True(state.Current.CoreRoutingReady);
        Assert.False(initialization.IsCompleted);

        pendingRedis.SetException(
            new InvalidOperationException("Simulated Redis failure."));

        await initialization;

        Assert.Equal(
            WorkerRegistryHealth.Degraded,
            state.Current.WorkerRegistryHealth);

        Assert.NotNull(state.Current.WorkerRegistryDiagnostic);
        Assert.True(state.Current.CoreRoutingReady);
    }

    [Fact]
    public async Task HostStartsWithExternalSettingsEvenWhenCoordinationIsUnavailable()
    {
        await using var app = Program.BuildApplication(
        [
            "--urls", "http://127.0.0.1:0",
            "--Gateway:ZooKeeper:ConnectionString", "zk.example:2181",
            "--Gateway:ZooKeeper:SessionTimeoutMs", "10000",
            "--Gateway:ZooKeeper:ConnectTimeoutMs", "10000"
        ]);

        await app.StartAsync();

        Assert.True(
            app.Services
                .GetRequiredService<IHostApplicationLifetime>()
                .ApplicationStarted
                .IsCancellationRequested);

        var options = app.Services
            .GetRequiredService<IOptions<GatewayDeploymentOptions>>()
            .Value;

        Assert.Equal(
            "zk.example:2181",
            options.ZooKeeper.ConnectionString);

        Assert.Equal(
            10_000,
            options.ZooKeeper.SessionTimeoutMs);

        Assert.Equal(
            10_000,
            options.ZooKeeper.ConnectTimeoutMs);

        var snapshot = app.Services
            .GetRequiredService<GatewayRuntimeState>()
            .Current;

        Assert.False(snapshot.CoreRoutingReady);
        Assert.Null(snapshot.ShardCount);

        await app.StopAsync();
    }

    [Fact]
    public async Task NestedDeploymentSettingsAreBoundCorrectly()
    {
        await using var app = Program.BuildApplication(
        [
            "--Gateway:ZooKeeper:ConnectionString", "zk:2181",
            "--Gateway:ZooKeeper:SessionTimeoutMs", "15000",
            "--Gateway:ZooKeeper:ConnectTimeoutMs", "3200",
            "--Gateway:Redis:ConnectionString", "redis:6379"
        ]);

        var options = app.Services
            .GetRequiredService<IOptions<GatewayDeploymentOptions>>()
            .Value;

        Assert.True(options.CoreConfigurationValid);

        Assert.Equal(
            "zk:2181",
            options.ZooKeeper.ConnectionString);

        Assert.Equal(
            15_000,
            options.ZooKeeper.SessionTimeoutMs);

        Assert.Equal(
            3_200,
            options.ZooKeeper.ConnectTimeoutMs);

        Assert.Equal(
            "redis:6379",
            options.Redis.ConnectionString);
    }

    [Theory]
    [InlineData(" ", 1000, 1000)]
    [InlineData("zk:2181", 0, 1000)]
    [InlineData("zk:2181", 1000, -1)]
    public void InvalidZooKeeperSettingsPreventCoreStartup(
        string connection,
        int session,
        int connect)
    {
        var options = new GatewayDeploymentOptions
        {
            ZooKeeper = new()
            {
                ConnectionString = connection,
                SessionTimeoutMs = session,
                ConnectTimeoutMs = connect
            }
        };

        Assert.False(options.CoreConfigurationValid);
    }

    private static GatewayRuntimeInitializer CreateInitializer(
        GatewayRuntimeState state,
        StartupPorts ports) =>
        new(state, ports, ports, ports, ports);

    private sealed class StartupPorts :
        ICoordinationSource,
        ISmeClientManager,
        ITaskQueueClientManager,
        IWorkerRegistry
    {
        public List<string> CoreSteps { get; } = [];

        public string? FailedStep { get; init; }

        public int ShardCount { get; init; } = 7;

        public Task<bool> RegistryResult { get; init; } =
            Task.FromResult(true);

        public Task ConnectAsync(CancellationToken token) =>
            Record("connect");

        public async Task<int> LoadShardCountAsync(
            CancellationToken token)
        {
            await Record("config");
            return ShardCount;
        }

        public Task InitializeSmeCacheAsync(
            CancellationToken token) =>
            Record("sme-cache");

        public Task InitializeTaskQueueCacheAsync(
            CancellationToken token) =>
            Record("tq-cache");

        public Task StartWatchersAsync(
            CancellationToken token) =>
            Record("watch");

        Task ISmeClientManager.InitializeAsync(
            CancellationToken token) =>
            Record("sme-manager");

        Task ITaskQueueClientManager.InitializeAsync(
            CancellationToken token) =>
            Record("tq-manager");

        public Task<bool> TryInitializeAsync(
            CancellationToken token) =>
            RegistryResult;

        private Task Record(string step)
        {
            CoreSteps.Add(step);

            return step == FailedStep
                ? Task.FromException(
                    new InvalidOperationException(
                        $"Simulated failure at {step}."))
                : Task.CompletedTask;
        }
    }
}

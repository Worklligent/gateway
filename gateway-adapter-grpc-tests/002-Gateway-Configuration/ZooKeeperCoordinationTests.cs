using System.Text;
using org.apache.zookeeper;
using Worklligent.Gateway.Adapter.Coordination;
using Worklligent.Gateway.Application.Runtime.Initialization;

namespace Worklligent.Gateway.Adapter.Grpc.Tests.WL_GW_002;

public class ZooKeeperCoordinationTests
{
    private const string Id = "2d10a491-8424-43fc-8656-b8b277de4016";
    private const string Shard = "/worklligent/sme/shards/2";
    private const string Queue = "/worklligent/tq/instances/" + Id;
    private static byte[] Config(int count) => Encoding.UTF8.GetBytes(
        $$"""{"shardCount":{{count}},"schemaVersion":1}""");
    private static byte[] Owner(string state) => Encoding.UTF8.GetBytes(
        $$"""{"instanceId":"{{Id}}","host":"sme","port":5001,"state":"{{state}}"}""");
    private static byte[] Instance(string state, string started = "2026-10-15T12:00:00Z") =>
        Encoding.UTF8.GetBytes($$"""{"host":"queue","port":5002,"startedAt":"{{started}}","state":"{{state}}"}""");

    [Theory]
    [InlineData(1)]
    [InlineData(32767)]
    public void LoadsContractBounds(int count) => Assert.Equal(count, CoordinationPayload.Config(Config(count)));

    [Fact]
    public void RejectsInvalidConfig()
    {
        Assert.Throws<InvalidDataException>(() => CoordinationPayload.Config(Config(0)));
        Assert.Throws<InvalidDataException>(() => CoordinationPayload.Config(Config(32768)));
        Assert.Throws<InvalidDataException>(() => CoordinationPayload.Config("""{"shardCount":3,"schemaVersion":2}"""u8.ToArray()));
        Assert.Throws<InvalidOperationException>(() => CoordinationPayload.Config("""{"shardCount":"3","schemaVersion":1}"""u8.ToArray()));
    }

    [Fact]
    public void RejectsInvalidChildrenAndPayloads()
    {
        foreach (var key in new[] { "02", "-1", "3", "+1" })
            Assert.Throws<InvalidDataException>(() => CoordinationPayload.Sme(key, Owner("SERVING"), 3));
        Assert.Throws<InvalidDataException>(() => CoordinationPayload.Sme("0", Owner("serving"), 3));
        Assert.Throws<InvalidDataException>(() => CoordinationPayload.Queue("bad", Instance("UP")));
        Assert.Throws<InvalidDataException>(() => CoordinationPayload.Queue(Id, Instance("SERVING")));
        Assert.Throws<InvalidDataException>(() => CoordinationPayload.Queue(Id, Instance("UP", "2026-10-15T12:00:00+02:00")));
    }

    [Fact]
    public async Task RefreshesBothCachesAndInvalidatesReadiness()
    {
        var reader = new MemoryReader();
        var state = new GatewayRuntimeState();
        await using var source = new ZooKeeperCoordinationSource(reader, state);
        await Start(source, state);
        Assert.Equal("ACQUIRING", state.Current.SmeShards[2].State);
        Assert.Equal("UP", state.Current.TaskQueueInstances[Guid.Parse(Id)].State);

        reader.Nodes[Shard] = Owner("DRAINING");
        reader.Nodes[Queue] = Instance("DRAINING");
        reader.Notify(null);
        await Until(() => state.Current.CoreRoutingReady && state.Current.SmeShards[2].State == "DRAINING");
        Assert.Equal("DRAINING", state.Current.TaskQueueInstances[Guid.Parse(Id)].State);
        reader.Notify(false);
        Assert.False(state.Current.CoreRoutingReady);
        reader.Nodes.Remove(Shard);
        reader.Nodes.Remove(Queue);
        reader.Notify(true);
        await Until(() => state.Current.CoreRoutingReady && state.Current.SmeShards.Count == 0);
        Assert.Empty(state.Current.TaskQueueInstances);
        reader.Nodes[Shard] = Owner("SERVING");
        reader.Nodes[Queue] = Instance("UP");
        reader.Notify(null);
        await Until(() => state.Current.CoreRoutingReady && state.Current.SmeShards.Count == 1);
        Assert.Single(state.Current.TaskQueueInstances);
        reader.Nodes["/worklligent/config"] = Config(5);
        await Assert.ThrowsAsync<InvalidDataException>(() => source.LoadShardCountAsync(default));
        Assert.Equal(3, state.Current.ShardCount);
    }

    private static async Task Start(ZooKeeperCoordinationSource source, GatewayRuntimeState state)
    {
        await source.ConnectAsync(default);
        var count = await source.LoadShardCountAsync(default);
        await source.InitializeSmeCacheAsync(default);
        await source.InitializeTaskQueueCacheAsync(default);
        await source.StartWatchersAsync(default);
        state.Update(s => s with { CoreConfigurationValid = true, ZooKeeperConnected = true,
            SharedConfigurationLoaded = true, ShardCount = count, SmeCacheInitialized = true,
            TaskQueueCacheInitialized = true });
    }

    private static async Task Until(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition()) await Task.Delay(20, timeout.Token);
    }

    private sealed class MemoryReader : IZooKeeperReader
    {
        internal Action<bool?> Notify = null!;
        internal Dictionary<string, byte[]> Nodes = new()
        {
            ["/worklligent/config"] = Config(3), [Shard] = Owner("ACQUIRING"), [Queue] = Instance("UP")
        };
        public Task ConnectAsync(Action<bool?> changed, CancellationToken token)
        {
            Notify = changed;
            return Task.CompletedTask;
        }
        public Task<IEnumerable<string>> ChildrenAsync(string path, CancellationToken token) =>
            Task.FromResult(Nodes.Keys.Where(k => k.StartsWith(path + "/")).Select(k => k.Split('/').Last()));
        public Task<byte[]?> ReadAsync(string path, CancellationToken token) =>
            Task.FromResult(Nodes.GetValueOrDefault(path));
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class SessionWatcher : Watcher
    {
        public override Task process(WatchedEvent e) => Task.CompletedTask;
    }

    [Fact]
    public async Task LiveOneShotWatchesWhenTestServerConfigured()
    {
        var server = Environment.GetEnvironmentVariable("GATEWAY_TEST_ZOOKEEPER");
        if (string.IsNullOrEmpty(server)) return;
        var root = "/gateway-test-" + Guid.NewGuid().ToString("N");
        var client = new ZooKeeper(server, 10000, new SessionWatcher());
        var created = new Stack<string>();
        async Task Create(string path, byte[] data, CreateMode mode)
        {
            await client.createAsync(root + path, data, ZooDefs.Ids.OPEN_ACL_UNSAFE, mode);
            created.Push(root + path);
        }
        try
        {
            foreach (var path in new[] { "", "/worklligent", "/worklligent/sme", "/worklligent/sme/shards",
                "/worklligent/tq", "/worklligent/tq/instances" })
                await Create(path, [], CreateMode.PERSISTENT);
            await Create("/worklligent/config", Config(3), CreateMode.PERSISTENT);
            var state = new GatewayRuntimeState();
            await using var source = new ZooKeeperCoordinationSource(server + root, 12_000,
                TimeSpan.FromSeconds(8), state);
            await Start(source, state);
            await Create(Shard, Owner("ACQUIRING"), CreateMode.EPHEMERAL);
            await Create(Queue, Instance("UP"), CreateMode.EPHEMERAL);
            await Until(() => state.Current.SmeShards.Count == 1 && state.Current.TaskQueueInstances.Count == 1);
            await client.setDataAsync(root + Shard, Owner("SERVING"));
            await Until(() => state.Current.SmeShards[2].State == "SERVING");
            await client.setDataAsync(root + Queue, Instance("DRAINING"));
            await Until(() => state.Current.TaskQueueInstances[Guid.Parse(Id)].State == "DRAINING");
            await client.deleteAsync(created.Pop());
            await client.deleteAsync(created.Pop());
            await Until(() => state.Current.CoreRoutingReady && state.Current.SmeShards.Count == 0
                && state.Current.TaskQueueInstances.Count == 0);
        }
        finally
        {
            try { foreach (var path in created) await client.deleteAsync(path); }
            finally { await client.closeAsync(); }
        }
    }
}

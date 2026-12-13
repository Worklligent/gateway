using System.Collections.Immutable;
using System.Threading.Channels;
using org.apache.zookeeper;
using Worklligent.Gateway.Application.Runtime.Initialization;
using Worklligent.Gateway.Application.Runtime.Models;
using Worklligent.Gateway.Application.Runtime.Ports;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Worklligent.Gateway.Adapter.Grpc.Tests")]

namespace Worklligent.Gateway.Adapter.Coordination;

internal interface IZooKeeperReader : IAsyncDisposable
{
    Task ConnectAsync(Action<bool?> changed, CancellationToken token);
    Task<IEnumerable<string>> ChildrenAsync(string path, CancellationToken token);
    Task<byte[]?> ReadAsync(string path, CancellationToken token);
}

internal sealed class ZooKeeperReader(string? connectionString, int sessionTimeoutMs, TimeSpan connectTimeout)
    : Watcher, IZooKeeperReader
{
    private readonly TaskCompletionSource connected = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private ZooKeeper? client;
    private Action<bool?>? notify;

    public async Task ConnectAsync(Action<bool?> changed, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        notify = changed;
        client = new ZooKeeper(connectionString, sessionTimeoutMs, this);
        await connected.Task.WaitAsync(connectTimeout, token);
    }

    public override Task process(WatchedEvent e)
    {
        if (e.get_Type() != Event.EventType.None)
            notify!(null);
        else if (e.getState() == Event.KeeperState.SyncConnected)
        {
            if (!connected.TrySetResult()) notify!(true);
        }
        else
        {
            notify!(false);
            if (e.getState() is Event.KeeperState.AuthFailed or Event.KeeperState.Expired)
                connected.TrySetException(new IOException("ZooKeeper session unavailable."));
        }
        return Task.CompletedTask;
    }

    public async Task<IEnumerable<string>> ChildrenAsync(string path, CancellationToken token) =>
        (await client!.getChildrenAsync(path, true).WaitAsync(token)).Children;

    public async Task<byte[]?> ReadAsync(string path, CancellationToken token)
    {
        try
        {
            var result = await client!.getDataAsync(path, true).WaitAsync(token);
            if ((result.Stat.getEphemeralOwner() == 0) != (path == CoordinationPaths.Config))
                throw new InvalidDataException($"Unexpected znode lifetime at {path}.");
            return result.Data ?? throw new InvalidDataException($"Empty znode at {path}.");
        }
        catch (KeeperException.NoNodeException)
        {
            // A child may disappear between the watched listing and its data read.
            return null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (client != null) await client.closeAsync();
    }
}

public sealed class ZooKeeperCoordinationSource : ICoordinationSource, IAsyncDisposable
{
    private readonly IZooKeeperReader reader;
    private readonly GatewayRuntimeState state;
    private readonly Channel<bool> changes = Channel.CreateBounded<bool>(1);
    private readonly CancellationTokenSource stopping = new();
    private Task? pump;
    private int count;
    private long generation;

    public ZooKeeperCoordinationSource(string? connectionString, int sessionTimeoutMs,
        TimeSpan connectTimeout, GatewayRuntimeState state)
        : this(new ZooKeeperReader(connectionString, sessionTimeoutMs, connectTimeout), state) { }

    internal ZooKeeperCoordinationSource(IZooKeeperReader reader, GatewayRuntimeState state)
    {
        this.reader = reader;
        this.state = state;
    }

    public Task ConnectAsync(CancellationToken token) => reader.ConnectAsync(Changed, token);

    private void Changed(bool? connection)
    {
        state.Update(s =>
        {
            generation++;
            return s with { ZooKeeperConnected = connection ?? s.ZooKeeperConnected, CoordinationRefreshPending = true };
        });
        changes.Writer.TryWrite(true);
    }

    public async Task<int> LoadShardCountAsync(CancellationToken token)
    {
        var data = await reader.ReadAsync(CoordinationPaths.Config, token)
            ?? throw new InvalidDataException("Missing ZooKeeper config.");
        var value = CoordinationPayload.Config(data);
        if (count != 0 && value != count) throw new InvalidDataException("Shard count changed.");
        return count = value;
    }

    private async Task<ImmutableDictionary<TKey, TValue>> ReadCacheAsync<TKey, TValue>(
        string root, Func<string, byte[], (TKey, TValue)> parse, CancellationToken token) where TKey : notnull
    {
        var cache = ImmutableDictionary.CreateBuilder<TKey, TValue>();
        foreach (var child in await reader.ChildrenAsync(root, token))
        {
            var data = await reader.ReadAsync($"{root}/{child}", token);
            if (data == null) continue;
            var (key, value) = parse(child, data);
            cache.Add(key, value);
        }
        return cache.ToImmutable();
    }

    public async Task InitializeSmeCacheAsync(CancellationToken token)
    {
        var owners = await ReadCacheAsync(CoordinationPaths.SmeShards,
            (child, bytes) => CoordinationPayload.Sme(child, bytes, count), token);
        state.Update(s => s with { SmeShards = owners });
    }

    public async Task InitializeTaskQueueCacheAsync(CancellationToken token)
    {
        var queues = await ReadCacheAsync(CoordinationPaths.TaskQueueInstances, CoordinationPayload.Queue, token);
        state.Update(s => s with { TaskQueueInstances = queues });
    }

    public Task StartWatchersAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        pump = RefreshAsync(stopping.Token);
        return Task.CompletedTask;
    }

    private async Task RefreshAsync(CancellationToken token)
    {
        // Reads install one-shot watches. Coalesce bursts and never clear a newer invalidation.
        await foreach (var signal in changes.Reader.ReadAllAsync(token))
        {
            var version = Volatile.Read(ref generation);
            if (!state.Current.ZooKeeperConnected) continue;
            try
            {
                await LoadShardCountAsync(token);
                await InitializeSmeCacheAsync(token);
                await InitializeTaskQueueCacheAsync(token);
                state.Update(s => generation == version ? s with { CoordinationRefreshPending = false } : s);
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                // Stay unready until a subsequent watch event produces a valid snapshot.
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        stopping.Cancel();
        try { if (pump != null) await pump; }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
        await reader.DisposeAsync();
        stopping.Dispose();
    }
}

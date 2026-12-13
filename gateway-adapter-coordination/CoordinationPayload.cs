using System.Globalization;
using System.Text.Json;
using Worklligent.Gateway.Application.Runtime.Models;

namespace Worklligent.Gateway.Adapter.Coordination;

internal static class CoordinationPayload
{
    internal static int Config(byte[] data)
    {
        using var doc = JsonDocument.Parse(data);
        var count = doc.RootElement.GetProperty("shardCount").GetInt32();
        Require(count is > 0 and <= short.MaxValue && doc.RootElement.GetProperty("schemaVersion").GetInt32() == 1);
        return count;
    }

    internal static (int, SmeOwner) Sme(string child, byte[] data, int count)
    {
        Require(int.TryParse(child, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            && id.ToString(CultureInfo.InvariantCulture) == child && id < count);
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        var state = root.GetProperty("state").GetString();
        Require(state is "ACQUIRING" or "SERVING" or "DRAINING");
        return (id, new SmeOwner(Instance(root.GetProperty("instanceId").GetString()), Host(root), Port(root), state!));
    }

    internal static (Guid, TaskQueueInstance) Queue(string child, byte[] data)
    {
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        var state = root.GetProperty("state").GetString();
        Require(state is "UP" or "DRAINING");
        var timestamp = root.GetProperty("startedAt");
        var raw = timestamp.GetString()!;
        var started = timestamp.GetDateTimeOffset();
        Require(started.Offset == TimeSpan.Zero && (raw.EndsWith('Z') || raw.EndsWith("+00:00", StringComparison.Ordinal)));
        return (Instance(child), new TaskQueueInstance(Host(root), Port(root), started, state!));
    }

    private static Guid Instance(string? value)
    {
        Require(Guid.TryParseExact(value, "D", out var id) && id != Guid.Empty && value!.Length == 36);
        return id;
    }

    private static string Host(JsonElement root)
    {
        var host = root.GetProperty("host").GetString();
        Require(!string.IsNullOrWhiteSpace(host));
        return host!;
    }

    private static int Port(JsonElement root)
    {
        var port = root.GetProperty("port").GetInt32();
        Require(port is >= 1 and <= 65535);
        return port;
    }

    private static void Require(bool valid)
    {
        if (!valid) throw new InvalidDataException("Invalid ZooKeeper coordination record.");
    }
}

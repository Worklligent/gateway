namespace Worklligent.Gateway.Bootstrap.Configuration;

public sealed class GatewayDeploymentOptions
{
    public ZooKeeperOptions ZooKeeper { get; set; } = new();
    public RedisOptions Redis { get; set; } = new();

    public bool CoreConfigurationValid =>
        !string.IsNullOrWhiteSpace(ZooKeeper.ConnectionString) &&
        ZooKeeper.SessionTimeoutMs > 0 &&
        ZooKeeper.ConnectTimeoutMs > 0;
}

public sealed class ZooKeeperOptions
{
    public string? ConnectionString { get; set; }
    public int SessionTimeoutMs { get; set; }
    public int ConnectTimeoutMs { get; set; }
}

public sealed class RedisOptions
{
    public string? ConnectionString { get; set; }
}
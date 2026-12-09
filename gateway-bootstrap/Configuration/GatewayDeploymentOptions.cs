namespace Worklligent.Gateway.Bootstrap.Configuration;

public sealed class GatewayDeploymentOptions
{
    public string? ZooKeeperConnectionString { get; set; }
    public string? RedisConnectionString { get; set; }

    public bool CoreConfigurationValid => !string.IsNullOrWhiteSpace(ZooKeeperConnectionString);
}

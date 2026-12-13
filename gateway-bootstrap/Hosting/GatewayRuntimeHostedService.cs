using Microsoft.Extensions.Options;
using Worklligent.Gateway.Application.Runtime.Initialization;
using Worklligent.Gateway.Bootstrap.Configuration;

namespace Worklligent.Gateway.Bootstrap.Hosting;

public sealed class GatewayRuntimeHostedService(
    GatewayRuntimeInitializer initializer,
    IOptions<GatewayDeploymentOptions> options) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        await initializer.InitializeAsync(options.Value.CoreConfigurationValid, stoppingToken);
    }
}

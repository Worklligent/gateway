using Microsoft.Extensions.Options;
using Worklligent.Gateway.Adapter.Coordination;
using Worklligent.Gateway.Adapter.Redis;
using Worklligent.Gateway.Adapter.SmeClient;
using Worklligent.Gateway.Adapter.TaskQueue;
using Worklligent.Gateway.Application.Runtime.Initialization;
using Worklligent.Gateway.Application.Runtime.Ports;
using Worklligent.Gateway.Bootstrap.Configuration;
using Worklligent.Gateway.Bootstrap.Hosting;
using Worklligent.Gateway.Adapter.Grpc.Services;

var app = Program.BuildApplication(args);
app.Run();

public partial class Program
{
    public static WebApplication BuildApplication(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddGrpc();
        builder.Services.AddOptions<GatewayDeploymentOptions>()
            .Bind(builder.Configuration.GetSection("Gateway"));
            builder.Services.AddOptions<GatewayDeploymentOptions>()
    .Bind(builder.Configuration.GetSection("Gateway"));
        builder.Services.AddSingleton<GatewayRuntimeState>();
        builder.Services.AddSingleton<GatewayRuntimeInitializer>();
        builder.Services.AddSingleton<ICoordinationSource>(services =>
        {
            var zk = services.GetRequiredService<IOptions<GatewayDeploymentOptions>>().Value.ZooKeeper;
            return new ZooKeeperCoordinationSource(zk.ConnectionString, zk.SessionTimeoutMs,
                TimeSpan.FromMilliseconds(zk.ConnectTimeoutMs), services.GetRequiredService<GatewayRuntimeState>());
        });
        builder.Services.AddSingleton<ISmeClientManager, SmeClientManager>();
        builder.Services.AddSingleton<ITaskQueueClientManager, TaskQueueClientManager>();
        builder.Services.AddSingleton<IWorkerRegistry>(services => new RedisWorkerRegistry(
            services.GetRequiredService<IOptions<GatewayDeploymentOptions>>().Value.Redis.ConnectionString));
        builder.Services.AddHostedService<GatewayRuntimeHostedService>();

        var app = builder.Build();

        app.MapGrpcService<WorkflowServiceImpl>();
        app.MapGrpcService<WorkerServiceImpl>();

        return app;
    }
}

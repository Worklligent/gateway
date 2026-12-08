using Worklligent.Gateway.Adapter.Grpc.Services;

var app = Program.BuildApplication(args);
app.Run();

public partial class Program
{
    public static WebApplication BuildApplication(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddGrpc();

        var app = builder.Build();

        app.MapGrpcService<WorkflowServiceImpl>();
        app.MapGrpcService<WorkerServiceImpl>();

        return app;
    }
}

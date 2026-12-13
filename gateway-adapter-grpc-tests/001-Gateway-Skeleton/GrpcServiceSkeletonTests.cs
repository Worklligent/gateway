//001


using System.Net;
using Grpc.AspNetCore.Server;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Routing;
using Worklligent.Contracts.Api.V1;
using Worklligent.Gateway.Adapter.Grpc.Services;

namespace Worklligent.Gateway.Adapter.Grpc.Tests.WL_GW_001;

public class GrpcServiceSkeletonTests
{
    [Fact] //001 test to ensure that the gRPC services inherit from the generated base classes
    public void WorkflowServiceInheritsGeneratedBase()
    {
        Assert.Equal(typeof(WorkflowService.WorkflowServiceBase), typeof(WorkflowServiceImpl).BaseType);
    }

    [Fact] //001 test to ensure that the gRPC services inherit from the generated base classes
    public void WorkerServiceInheritsGeneratedBase()
    {
        Assert.Equal(typeof(WorkerService.WorkerServiceBase), typeof(WorkerServiceImpl).BaseType);
    }

    [Fact] //001 test to ensure that the gRPC services are mapped correctly in the application
    public async Task GatewayStartsWithBothGrpcServicesMapped()
    {
        await using var app = Program.BuildApplication(["--urls", "http://127.0.0.1:0"]);
        await app.StartAsync();

        try
        {
            var mappedServiceTypes = ((IEndpointRouteBuilder)app).DataSources
                .SelectMany(source => source.Endpoints)
                .Select(endpoint => endpoint.Metadata.GetMetadata<GrpcMethodMetadata>()?.ServiceType)
                .ToHashSet();

            Assert.Contains(typeof(WorkflowServiceImpl), mappedServiceTypes);
            Assert.Contains(typeof(WorkerServiceImpl), mappedServiceTypes);
        }
        finally
        {
            await app.StopAsync();
        }
    }

    [Fact] //001 test to ensure that the gRPC services return unimplemented errors for all methods
    public async Task GeneratedClientsReachWorkflowAndWorkerHandlers()
    {
        await using var app = Program.BuildApplication(
            ["--urls", "http://127.0.0.1:0", "--Kestrel:EndpointDefaults:Protocols", "Http2"]);
        await app.StartAsync();

        try
        {
            using var channel = GrpcChannel.ForAddress(Assert.Single(app.Urls));
            var workflow = new WorkflowService.WorkflowServiceClient(channel);
            var worker = new WorkerService.WorkerServiceClient(channel);

            var workflowError = await Assert.ThrowsAsync<RpcException>(() =>
                workflow.StartWorkflowExecutionAsync(new StartWorkflowExecutionRequest()).ResponseAsync);
            Assert.Equal(StatusCode.Unimplemented, workflowError.StatusCode);
            Assert.Equal("StartWorkflowExecution is not implemented by the Gateway yet.", workflowError.Status.Detail);

            var workerError = await Assert.ThrowsAsync<RpcException>(() =>
                worker.RegisterWorkerAsync(new RegisterWorkerRequest()).ResponseAsync);
            Assert.Equal(StatusCode.Unimplemented, workerError.StatusCode);
            Assert.Equal("RegisterWorker is not implemented by the Gateway yet.", workerError.Status.Detail);
        }
        finally
        {
            await app.StopAsync();
        }
    }

    [Fact] //001 test to ensure that the gRPC services expose only gRPC application endpoints
    public async Task GatewayExposesOnlyGrpcApplicationEndpoints()
    {
        await using var app = Program.BuildApplication(["--urls", "http://127.0.0.1:0"]);
        await app.StartAsync();

        try
        {
            var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints);
            Assert.All(endpoints, endpoint =>
            {
                var isGrpcMethod = endpoint.Metadata.GetMetadata<GrpcMethodMetadata>() is not null;
                // The gRPC framework also maps fallback routes for unknown services and methods.
                var isGrpcFallback = endpoint is RouteEndpoint route &&
                    route.RoutePattern.Parameters.Any(parameter =>
                        parameter.ParameterPolicies.Any(policy => policy.Content == "grpcunimplemented"));

                Assert.True(isGrpcMethod || isGrpcFallback, $"Non-gRPC endpoint mapped: {endpoint.DisplayName}");
            });

            using var client = new HttpClient { BaseAddress = new Uri(Assert.Single(app.Urls)) };
            using var response = await client.GetAsync("/");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await app.StopAsync();
        }
    }
}

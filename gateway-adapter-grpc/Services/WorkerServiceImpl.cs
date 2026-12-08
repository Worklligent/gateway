using Grpc.Core;
using Worklligent.Contracts.Api.V1;

namespace Worklligent.Gateway.Adapter.Grpc.Services;

public sealed class WorkerServiceImpl : WorkerService.WorkerServiceBase
{
    public override Task<RegisterWorkerResponse> RegisterWorker(
        RegisterWorkerRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "RegisterWorker is not implemented by the Gateway yet."));
    }

    public override Task<HeartbeatResponse> Heartbeat(
        HeartbeatRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "Heartbeat is not implemented by the Gateway yet."));
    }

    public override Task<DeregisterWorkerResponse> DeregisterWorker(
        DeregisterWorkerRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "DeregisterWorker is not implemented by the Gateway yet."));
    }

    public override Task<PollWorkflowTaskQueueResponse> PollWorkflowTaskQueue(
        PollWorkflowTaskQueueRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "PollWorkflowTaskQueue is not implemented by the Gateway yet."));
    }

    public override Task<PollActivityTaskQueueResponse> PollActivityTaskQueue(
        PollActivityTaskQueueRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "PollActivityTaskQueue is not implemented by the Gateway yet."));
    }

    public override Task<RespondWorkflowTaskCompletedResponse> RespondWorkflowTaskCompleted(
        RespondWorkflowTaskCompletedRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "RespondWorkflowTaskCompleted is not implemented by the Gateway yet."));
    }

    public override Task<RespondWorkflowTaskFailedResponse> RespondWorkflowTaskFailed(
        RespondWorkflowTaskFailedRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "RespondWorkflowTaskFailed is not implemented by the Gateway yet."));
    }

    public override Task<RespondActivityTaskCompletedResponse> RespondActivityTaskCompleted(
        RespondActivityTaskCompletedRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "RespondActivityTaskCompleted is not implemented by the Gateway yet."));
    }

    public override Task<RespondActivityTaskFailedResponse> RespondActivityTaskFailed(
        RespondActivityTaskFailedRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "RespondActivityTaskFailed is not implemented by the Gateway yet."));
    }
}

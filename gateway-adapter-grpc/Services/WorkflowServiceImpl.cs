using Grpc.Core;
using Worklligent.Contracts.Api.V1;

namespace Worklligent.Gateway.Adapter.Grpc.Services;

public sealed class WorkflowServiceImpl : WorkflowService.WorkflowServiceBase
{
    public override Task<StartWorkflowExecutionResponse> StartWorkflowExecution(
        StartWorkflowExecutionRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "StartWorkflowExecution is not implemented by the Gateway yet."));
    }

    public override Task<GetWorkflowExecutionResultResponse> GetWorkflowExecutionResult(
        GetWorkflowExecutionResultRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "GetWorkflowExecutionResult is not implemented by the Gateway yet."));
    }

    public override Task<GetWorkflowExecutionStatusResponse> GetWorkflowExecutionStatus(
        GetWorkflowExecutionStatusRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "GetWorkflowExecutionStatus is not implemented by the Gateway yet."));
    }

    public override Task<CancelWorkflowExecutionResponse> CancelWorkflowExecution(
        CancelWorkflowExecutionRequest request, ServerCallContext context)
    {
        throw new RpcException(new Status(StatusCode.Unimplemented, "CancelWorkflowExecution is not implemented by the Gateway yet."));
    }
}

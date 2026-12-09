using Worklligent.Gateway.Application.Runtime.Ports;

namespace Worklligent.Gateway.Adapter.TaskQueue;

public sealed class TaskQueueClientManager : ITaskQueueClientManager
{
    public bool Initialized { get; private set; }

    public Task InitializeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Initialized = true;
        return Task.CompletedTask;
    }
}

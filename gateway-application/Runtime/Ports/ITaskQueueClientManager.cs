namespace Worklligent.Gateway.Application.Runtime.Ports;

public interface ITaskQueueClientManager
{
    Task InitializeAsync(CancellationToken cancellationToken);
}

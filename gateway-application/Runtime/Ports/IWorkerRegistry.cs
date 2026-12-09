namespace Worklligent.Gateway.Application.Runtime.Ports;

public interface IWorkerRegistry
{
    Task<bool> TryInitializeAsync(CancellationToken cancellationToken);
}

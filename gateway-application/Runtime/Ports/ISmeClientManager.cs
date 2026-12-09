namespace Worklligent.Gateway.Application.Runtime.Ports;

public interface ISmeClientManager
{
    Task InitializeAsync(CancellationToken cancellationToken);
}
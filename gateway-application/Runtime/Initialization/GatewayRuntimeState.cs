using Worklligent.Gateway.Application.Runtime.Models;

namespace Worklligent.Gateway.Application.Runtime.Initialization;

public sealed class GatewayRuntimeState
{
    private readonly object gate = new();
    private GatewayRuntimeSnapshot current = new();

    public GatewayRuntimeSnapshot Current => Volatile.Read(ref current);

    public void Update(Func<GatewayRuntimeSnapshot, GatewayRuntimeSnapshot> update)
    {
        lock (gate)
        {
            Volatile.Write(ref current, update(current));
        }
    }
}

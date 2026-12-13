namespace Worklligent.Gateway.Application.Runtime.Models;

public sealed record SmeOwner(Guid InstanceId, string Host, int Port, string State);

public sealed record TaskQueueInstance(string Host, int Port, DateTimeOffset StartedAt, string State);

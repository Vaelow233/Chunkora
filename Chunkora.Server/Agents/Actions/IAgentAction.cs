using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Managers;
using Chunkora.Server.Agents.Models;
using Instance = Chunkora.Server.Models.Instance;

namespace Chunkora.Server.Agents.Actions;

public interface IAgentAction<TResponse>
{
    Instance Instance { get; }
    
    InstanceIoConnectionManager Manager { get; }

    ServerInstanceIoMessage ConstructMessage(string requestId);
    
    async Task<TResponse> ActionAsync(CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<TResponse>();
        Manager.AddPendingRequest(requestId, pending);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = ConstructMessage(requestId);
            var service = Manager.TryGetService(Instance.NodeId);
            if (service != null)
            {
                await service.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }

            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            Manager.TryRemovePendingRequest(requestId);
            pending.TrySetCanceled();
        }
    }
}
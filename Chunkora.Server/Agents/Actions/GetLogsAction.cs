using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Managers;
using Instance = Chunkora.Server.Models.Instance;

namespace Chunkora.Server.Agents.Actions;

public class GetLogsAction(int limit, int offset) : IAgentAction<InstanceIoLogResponse>
{
    public required InstanceIoConnectionManager Manager { get; init; }
    public required Instance Instance { get; init; }

    public ServerInstanceIoMessage ConstructMessage(string requestId)
    {
        return new ServerInstanceIoMessage
        {
            LogRequest = new InstanceIoLogRequest
            {
                RequestId = requestId,
                InstanceId = Instance.Id.ToString("N"),
                Limit = limit,
                Offset = offset
            }
        };
    }
}
using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Managers;
using Instance = Chunkora.Server.Models.Instance;

namespace Chunkora.Server.Agents.Actions;

public class MoveObjectAction(string basePath, string name, string destination) : IAgentAction<InstanceIoMoveResponse>
{
    public required InstanceIoConnectionManager Manager { get; init; }
    public required Instance Instance { get; init; }

    public ServerInstanceIoMessage ConstructMessage(string requestId)
    {
        return new ServerInstanceIoMessage
        {
            MoveRequest = new InstanceIoMoveRequest
            {
                RequestId = requestId,
                InstanceId = Instance.Id.ToString("N"),
                BasePath = basePath,
                Name = name,
                Destination = destination
            }
        };
    }
}
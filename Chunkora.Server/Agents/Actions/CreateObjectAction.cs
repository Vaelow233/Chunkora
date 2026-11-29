using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Managers;
using Instance = Chunkora.Server.Models.Instance;

namespace Chunkora.Server.Agents.Actions;

public class CreateObjectAction(string basePath, string name, InstanceIoObjectType type) : IAgentAction<InstanceIoNewObjectResponse>
{
    public required InstanceIoConnectionManager Manager { get; init; }
    public required Instance Instance { get; init; }

    public ServerInstanceIoMessage ConstructMessage(string requestId)
    {
        return new ServerInstanceIoMessage
        {
            NewObjectRequest = new InstanceIoNewObjectRequest
            {
                RequestId = requestId,
                InstanceId = Instance.Id.ToString("N"),
                Type = type,
                BasePath = basePath,
                Name = name
            }
        };
    }
}
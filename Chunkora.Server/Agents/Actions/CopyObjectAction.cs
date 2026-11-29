using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Managers;
using Instance = Chunkora.Server.Models.Instance;

namespace Chunkora.Server.Agents.Actions;

public class CopyObjectAction(string basePath, string name, string destination) : IAgentAction<InstanceIoCopyResponse>
{
    public required InstanceIoConnectionManager Manager { get; init; }
    public required Instance Instance { get; init; }

    public ServerInstanceIoMessage ConstructMessage(string requestId)
    {
        return new ServerInstanceIoMessage
        {
            CopyRequest = new InstanceIoCopyRequest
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
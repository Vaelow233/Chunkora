using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Managers;
using Instance = Chunkora.Server.Models.Instance;

namespace Chunkora.Server.Agents.Actions;

public class ChangeObjectPermissionAction(string basePath, string name, uint permission) : IAgentAction<InstanceIoChangePermissionResponse>
{
    public required InstanceIoConnectionManager Manager { get; init; }
    public required Instance Instance { get; init; }

    public ServerInstanceIoMessage ConstructMessage(string requestId)
    {
        return new ServerInstanceIoMessage
        {
            ChangePermissionRequest = new InstanceIoChangePermissionRequest
            {
                RequestId = requestId,
                InstanceId = Instance.Id.ToString("N"),
                BasePath = basePath,
                Name = name,
                Permission = permission
            }
        };
    }
}
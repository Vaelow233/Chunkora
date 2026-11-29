using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Managers;
using Instance = Chunkora.Server.Models.Instance;

namespace Chunkora.Server.Agents.Actions;

public class ListObjectsAction(string path, int limit, int offset) : IAgentAction<InstanceIoDirectoryResponse>
{
    public required InstanceIoConnectionManager Manager { get; init; }
    public required Instance Instance { get; init; }

    public ServerInstanceIoMessage ConstructMessage(string requestId)
    {
        return new ServerInstanceIoMessage
        {
            DirectoryRequest = new InstanceIoDirectoryRequest
            {
                RequestId = requestId,
                InstanceId = Instance.Id.ToString("N"),
                Limit = limit,
                Offset = offset,
                Path = path
            }
        };
    }
}
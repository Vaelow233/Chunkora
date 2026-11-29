using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Managers;
using Instance = Chunkora.Server.Models.Instance;

namespace Chunkora.Server.Agents.Actions;

public class ReadFileAction(string path) : IAgentAction<InstanceIoFileResponse>
{
    public required InstanceIoConnectionManager Manager { get; init; }
    public required Instance Instance { get; init; }

    public ServerInstanceIoMessage ConstructMessage(string requestId)
    {
        return new ServerInstanceIoMessage
        {
            FileRequest = new InstanceIoFileRequest
            {
                RequestId = requestId,
                InstanceId = Instance.Id.ToString("N"),
                Path = path
            }
        };
    }
}
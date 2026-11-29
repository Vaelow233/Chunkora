using Chunkora.Agent.Models;
using Chunkora.Agent.Utils;
using Chunkora.Contracts.Agent.V1;
using Grpc.Core;
using InstanceService = Chunkora.Agent.Services.InstanceService;

namespace Chunkora.Agent.Handler;

public class ChangePermissionRequestHandler : IRequestHandler<InstanceIoChangePermissionResponse>
{
    public ILogger Logger { get; } = Log.For<ChangePermissionRequestHandler>();
    public required InstanceService InstanceService { get; init; }
    public required SemaphoreSlim WriteLock { get; init; }
    public string InstanceId => Request.InstanceId;
    public string RequestId => Request.RequestId;
    public required InstanceIoChangePermissionRequest Request { get; init; }
    public required IClientStreamWriter<AgentInstanceIoMessage> Writer { get; init; }
    
    public async Task WriteFailure(InstanceIoResult result, string error, CancellationToken cancellationToken = default)
    {
        var response = new InstanceIoChangePermissionResponse
        {
            Code = result,
            Error = error
        };
        await WriteResponse(response, cancellationToken);
    }

    public async Task WriteResponse(InstanceIoChangePermissionResponse response, CancellationToken cancellationToken = default)
    {
        response.RequestId = RequestId;
        response.InstanceId = InstanceId;
        var message = new AgentInstanceIoMessage
        {
            ChangePermissionResponse = response
        };
        await ((IRequestHandler<InstanceIoChangePermissionResponse>) this).WriteAsync(message, cancellationToken);
    }

    public async Task Handle(IActionableInstance instance)
    {
        try
        {
            var instanceInfo = instance.GetInstance();
            var target = IoUtils.Resolve(IoUtils.Resolve(instanceInfo.Path, Request.BasePath), Request.Name);
            IoUtils.OccupiedObjects.TryGetValue(target, out var occupiedRequestId);
            if (occupiedRequestId != null)
            {
                var message = new InstanceIoChangePermissionResponse
                {
                    Code = InstanceIoResult.ObjectIsOccupied,
                    Error = "The object is occupied currently."
                };
                await WriteResponse(message);
                return;
            }
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(target, (UnixFileMode) Convert.ToInt32(Request.Permission));
            }
            else
            {
                throw new ArgumentException("Changing object permission is not supported on Windows.");
            }
            var finishedMessage = new InstanceIoChangePermissionResponse
            {
                Code = InstanceIoResult.Success
            };
            await WriteResponse(finishedMessage);
        }
        catch (Exception exception)
        {
            var errorMessage = new InstanceIoChangePermissionResponse
            {
                Code = InstanceIoResult.UnknownError,
                Error = exception.Message
            };
            await WriteResponse(errorMessage);
        }
    }
}
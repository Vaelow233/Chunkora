using System.Buffers;
using System.Collections.Concurrent;
using System.Threading.Channels;
using Chunkora.Contracts.Agent.V1;
using Chunkora.Server.Agents.Models;
using Google.Protobuf;
using Instance = Chunkora.Server.Models.Instance;
using InstanceIoService = Chunkora.Server.Agents.Services.InstanceIoService;

namespace Chunkora.Server.Agents.Managers;

public class InstanceIoConnectionManager
{
    private readonly ConcurrentDictionary<Guid, InstanceIoService> _connections = new(); // nodeId => instanceOperationService
    private readonly ConcurrentDictionary<string, IPendingRequest> _pendingRequests = new(); // requestId => pendingRequest
    private readonly ConcurrentDictionary<string, KeyValuePair<InstanceIoService, Channel<byte[]>>> _pendingChannels = new(); // requestId => pendingSplittingRequests
    
    // Agent service side methods
    public void AddConnection(Guid nodeId, InstanceIoService instanceService)
    {
        _connections[nodeId] = instanceService;
    }
    
    public void RemoveConnection(Guid nodeId, InstanceIoService service)
    {
        foreach (var keyValuePair in _pendingChannels)
        {
            if (keyValuePair.Value.Key == service)
            {
                keyValuePair.Value.Value.Writer.TryComplete(
                    new IOException("The connection with agent has been closed"));
                _pendingChannels.Remove(keyValuePair.Key, out _);
            }
        }
        _connections.TryRemove(new KeyValuePair<Guid, InstanceIoService>(nodeId, service));
    }
    
    public async Task HandleResponseAsync(AgentInstanceIoMessage message, CancellationToken cancellationToken = default)
    {
        if (message.DirectoryResponse != null)
        {
            _pendingRequests.TryGetValue(message.DirectoryResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.DirectoryResponse);
        }

        if (message.FileResponse != null)
        {
            _pendingRequests.TryGetValue(message.FileResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                // Check whether it's splitting file request
                _pendingChannels.TryGetValue(message.FileResponse.RequestId, out var channel);
                if (channel.Value == null)
                {
                    return;
                }
                Exception? error = null;
                if (message.FileResponse.Code != InstanceIoResult.Success)
                {
                    error = new IOException(message.FileResponse.Error);
                }
                else
                {
                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    timeoutCts.CancelAfter(TimeSpan.FromMinutes(5));
                    try
                    {
                        await channel.Value.Writer.WriteAsync(message.FileResponse.Data.ToByteArray(), timeoutCts.Token);
                    }
                    catch (ChannelClosedException)
                    {
                        return;
                    }
                    catch (OperationCanceledException exception)
                    {
                        error = cancellationToken.IsCancellationRequested ? new IOException("Agent disconnected during download.", exception) 
                            : new TimeoutException("Timed out waiting for download buffer space.", exception);
                    }
                }
                if (error is not null || message.FileResponse.Chunk + 1 >= message.FileResponse.TotalChunks)
                {
                    _pendingChannels.TryRemove(message.FileResponse.RequestId, out _);
                    channel.Value.Writer.TryComplete(error);
                }
                return;
            }
            pendingRequest.TrySetResult(message.FileResponse);
        }

        if (message.LogResponse != null)
        {
            _pendingRequests.TryGetValue(message.LogResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.LogResponse);
        }

        if (message.NewObjectResponse != null)
        {
            _pendingRequests.TryGetValue(message.NewObjectResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.NewObjectResponse);
        }

        if (message.UploadResponse != null)
        {
            _pendingRequests.TryGetValue(message.UploadResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.UploadResponse);
        }
        
        if (message.DeleteResponse != null)
        {
            _pendingRequests.TryGetValue(message.DeleteResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.DeleteResponse);
        }

        if (message.CopyResponse != null)
        {
            _pendingRequests.TryGetValue(message.CopyResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.CopyResponse);
        }
        
        if (message.MoveResponse != null)
        {
            _pendingRequests.TryGetValue(message.MoveResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.MoveResponse);
        }
        
        if (message.RenameResponse != null)
        {
            _pendingRequests.TryGetValue(message.RenameResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.RenameResponse);
        }

        if (message.ChangePermissionResponse != null)
        {
            _pendingRequests.TryGetValue(message.ChangePermissionResponse.RequestId, out var pendingRequest);
            if (pendingRequest == null)
            {
                return;
            }
            pendingRequest.TrySetResult(message.ChangePermissionResponse);
        }
    }
    
    // Server service side methods
    public async Task<InstanceIoDirectoryResponse> ListDirectoryAsync(Instance instance, string path, 
        int limit, int offset, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoDirectoryResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                DirectoryRequest = new InstanceIoDirectoryRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Limit = limit,
                    Offset = offset,
                    Path = path
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }

    public async Task<InstanceIoFileResponse> ReadFileAsync(Instance instance, string path, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoFileResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                FileRequest = new InstanceIoFileRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Splitting = false,
                    Path = path
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }

    public async IAsyncEnumerable<byte[]> ReadSplittingFileAsync(Instance instance, string path,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var channel = Channel.CreateBounded<byte[]>(32);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var message = new ServerInstanceIoMessage
            {
                FileRequest = new InstanceIoFileRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Splitting = true,
                    Path = path
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                _pendingChannels[requestId] = new KeyValuePair<InstanceIoService, Channel<byte[]>>(instanceService, channel);
                await instanceService.WriteAsync(message);
                while (await channel.Reader.WaitToReadAsync(cancellationToken).AsTask().WaitAsync(TimeSpan.FromMinutes(5), cancellationToken))
                {
                    while (channel.Reader.TryRead(out var chunk))
                    {
                        yield return chunk;
                    }
                }
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
        }
        finally
        {
            _pendingChannels.TryRemove(requestId, out _);
            channel.Writer.TryComplete();
        }
    }
    
    public async Task<InstanceIoLogResponse> GetLogsAsync(Instance instance, int limit, int offset, 
        CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoLogResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                LogRequest = new InstanceIoLogRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Limit = limit,
                    Offset = offset
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }
    
    public async Task<InstanceIoNewObjectResponse> CreateNewObjectAsync(Instance instance, string basePath, string name, 
        InstanceIoObjectType type, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoNewObjectResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                NewObjectRequest = new InstanceIoNewObjectRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Type = type,
                    BasePath = basePath,
                    Name = name
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }

    public async Task<InstanceIoUploadResponse> UploadFileAsync(Instance instance, string path, Stream stream,
        long contentLength, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        const int chunkSize = 1024 * 1024;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(chunkSize);
        var totalChunk = (int) Math.Max(1, contentLength / chunkSize + (contentLength % chunkSize == 0 ? 0 : 1));
        var remaining = contentLength;
        var ackTimeout = TimeSpan.FromMinutes(5);
        try
        {
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                for (var index = 0; index < totalChunk; index++)
                {
                    var size = (int) Math.Min(remaining, chunkSize);
                    if (size > 0)
                    {
                        await stream.ReadExactlyAsync(buffer.AsMemory(0, size), cancellationToken);
                    }
                    var pending = new PendingRequest<InstanceIoUploadResponse>();
                    _pendingRequests[requestId] = pending;
                    var message = new ServerInstanceIoMessage
                    {
                        UploadRequest = new InstanceIoUploadRequest
                        {
                            RequestId = requestId,
                            InstanceId = instance.Id.ToString("N"),
                            TotalChunks = totalChunk,
                            Path = path,
                            Chunk = index,
                            Data = ByteString.CopyFrom(buffer, 0, size)
                        }
                    };
                    await instanceService.WriteAsync(message);
                    var response = await pending.Task.WaitAsync(ackTimeout, cancellationToken);
                    if (response.Code != InstanceIoResult.Success)
                    {
                        return response;
                    }
                    if (response.Chunk != index || response.TotalChunks != totalChunk)
                    {
                        throw new IOException("Unexpected upload acknowledgement.");
                    }
                    if (index == totalChunk - 1)
                    {
                        return response;
                    }
                    remaining -= size;
                }
                throw new IOException();
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
        }
    }
    
    public async Task<InstanceIoDeleteResponse> DeleteObjectAsync(Instance instance, string basePath, string name, 
        InstanceIoObjectType type, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoDeleteResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                DeleteRequest = new InstanceIoDeleteRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Type = type,
                    BasePath = basePath,
                    Name = name
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }
    
    public async Task<InstanceIoCopyResponse> CopyObjectAsync(Instance instance, string basePath, string name, string destination, 
        InstanceIoObjectType type, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoCopyResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                CopyRequest = new InstanceIoCopyRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Type = type,
                    BasePath = basePath,
                    Name = name,
                    Destination = destination
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }
    
    public async Task<InstanceIoMoveResponse> MoveObjectAsync(Instance instance, string basePath, string name, string destination, 
        InstanceIoObjectType type, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoMoveResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                MoveRequest = new InstanceIoMoveRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Type = type,
                    BasePath = basePath,
                    Name = name,
                    Destination = destination
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }
    
    public async Task<InstanceIoRenameResponse> RenameObjectAsync(Instance instance, string basePath, string name, string newName, 
        InstanceIoObjectType type, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoRenameResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                RenameRequest = new InstanceIoRenameRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    Type = type,
                    BasePath = basePath,
                    Name = name,
                    NewName = newName
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }
    
    public async Task<InstanceIoChangePermissionResponse> ChangeObjectPermissionAsync(Instance instance, string basePath, 
        string name, uint permission, CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var pending = new PendingRequest<InstanceIoChangePermissionResponse>();
        _pendingRequests[requestId] = pending;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var message = new ServerInstanceIoMessage
            {
                ChangePermissionRequest = new InstanceIoChangePermissionRequest
                {
                    RequestId = requestId,
                    InstanceId = instance.Id.ToString("N"),
                    BasePath = basePath,
                    Name = name,
                    Permission = permission
                }
            };
            _connections.TryGetValue(instance.NodeId, out var instanceService);
            if (instanceService != null)
            {
                await instanceService.WriteAsync(message);
            }
            else
            {
                throw new InvalidOperationException("Instance agent service not found");
            }
            return await pending.Task.WaitAsync(timeoutCts.Token);
        }
        finally
        {
            _pendingRequests.TryRemove(requestId, out _);
            pending.TrySetCanceled();
        }
    }
}
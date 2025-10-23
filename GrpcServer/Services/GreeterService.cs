using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace GrpcServer.Services;

[Authorize]
public class GreeterService : Greeter.GreeterBase
{
    private readonly ILogger<GreeterService> _logger;

    public GreeterService(ILogger<GreeterService> logger)
    {
        _logger = logger;
    }

    public override Task<HelloReply> SayHello(HelloRequest request, ServerCallContext context)
    {
        var user = context.GetHttpContext().User;
        var username = user.Identity?.Name ?? "Unknown";
        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "Unknown";

        _logger.LogInformation($"SayHello called by user: {username} (ID: {userId})");

        return Task.FromResult(new HelloReply
        {
            Message = $"Hello {request.Name} from authenticated user {username}!"
        });
    }

    [Authorize(Roles = "Admin")]
    public override Task<DataReply> GetSecureData(DataRequest request, ServerCallContext context)
    {
        var user = context.GetHttpContext().User;
        var roles = string.Join(", ", user.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value));

        _logger.LogInformation($"GetSecureData called for ID: {request.Id}");

        return Task.FromResult(new DataReply
        {
            Data = $"Secure data for ID {request.Id}. Your roles: {roles}"
        });
    }
}

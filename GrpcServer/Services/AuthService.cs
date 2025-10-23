using Grpc.Core;
using GrpcServer.Services;

namespace GrpcServer.Services;

public class AuthService : Auth.AuthBase
{
    private readonly JwtTokenService _jwtTokenService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(JwtTokenService jwtTokenService, ILogger<AuthService> logger)
    {
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    public override Task<LoginReply> Login(LoginRequest request, ServerCallContext context)
    {
        _logger.LogInformation($"Login attempt for user: {request.Username}");

        // Simple validation (replace with database check)
        if (request.Username == "admin" && request.Password == "password123")
        {
            var roles = new List<string> { "User", "Admin" };
            var token = _jwtTokenService.GenerateToken("user123", request.Username, roles);

            _logger.LogInformation($"User {request.Username} logged in successfully");

            return Task.FromResult(new LoginReply
            {
                Token = token,
                Success = true,
                Message = "Login successful"
            });
        }

        _logger.LogWarning($"Failed login attempt for user: {request.Username}");
        throw new RpcException(new Status(StatusCode.Unauthenticated, "Invalid credentials"));
    }
}

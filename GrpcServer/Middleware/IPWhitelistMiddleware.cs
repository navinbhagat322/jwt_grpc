using System.Net;
using GrpcServer.Configuration;
using Microsoft.Extensions.Options;

namespace GrpcServer.Middleware;

public class IPWhitelistMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IPWhitelistMiddleware> _logger;
    private readonly byte[][] _safelist;

    public IPWhitelistMiddleware(
        RequestDelegate next,
        ILogger<IPWhitelistMiddleware> logger,
        IOptions<IPWhitelistOptions> whitelistOptions)
    {
        _next = next;
        _logger = logger;

        // Parse the semicolon-separated IP list
        var ips = whitelistOptions.Value.AllowedIPs.Split(';');
        _safelist = new byte[ips.Length][];
        
        for (var i = 0; i < ips.Length; i++)
        {
            var ipString = ips[i].Trim();
            if (!string.IsNullOrEmpty(ipString))
            {
                _safelist[i] = IPAddress.Parse(ipString).GetAddressBytes();
            }
        }

        _logger.LogInformation("IP Whitelist initialized with {Count} addresses", ips.Length);
        foreach (var ip in ips)
        {
            _logger.LogInformation("  - Allowed IP: {IP}", ip.Trim());
        }
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var remoteIp = context.Connection.RemoteIpAddress;
        
        _logger.LogDebug("Request from Remote IP address: {RemoteIp}", remoteIp);

        // Check if IP is in whitelist
        var bytes = remoteIp?.GetAddressBytes();
        var isAllowed = false;

        if (bytes != null)
        {
            foreach (var address in _safelist)
            {
                if (address != null && address.SequenceEqual(bytes))
                {
                    isAllowed = true;
                    break;
                }
            }
        }

        if (!isAllowed)
        {
            _logger.LogWarning(
                "FORBIDDEN: Request blocked from Remote IP address: {RemoteIp}", remoteIp);
            
            context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            await context.Response.WriteAsync("Access denied from your IP address.");
            return;
        }

        _logger.LogInformation("ALLOWED: Request from Remote IP address: {RemoteIp}", remoteIp);
        await _next(context);
    }
}

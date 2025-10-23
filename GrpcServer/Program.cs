using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.IdentityModel.Tokens;
using GrpcServer.Services;
using GrpcServer.Middleware;
using GrpcServer.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel for HTTP/2
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5247, o => o.Protocols = HttpProtocols.Http2);
});

// Configure IP Whitelist Options from appsettings.json
builder.Services.Configure<IPWhitelistOptions>(
    builder.Configuration.GetSection("IPWhitelist"));

// Add gRPC services
builder.Services.AddGrpc();

// Register JWT Token Service
builder.Services.AddSingleton<JwtTokenService>();

// Configure JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// IMPORTANT: IP Whitelist Middleware MUST come FIRST
// This blocks unauthorized IPs before any other processing
app.UseMiddleware<IPWhitelistMiddleware>();

// Configure the HTTP request pipeline
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapGrpcService<AuthService>();
app.MapGrpcService<GreeterService>();

app.MapGet("/", () => "gRPC server running on HTTP/2. Use gRPC client to communicate.");

Console.WriteLine("gRPC Server with IP Whitelist starting...");
app.Run();

using Microsoft.EntityFrameworkCore;
using game_vs_backend.Features.Auth;
using game_vs_backend.Features.Battle;
using game_vs_backend.Common.Exceptions;
using game_vs_backend.Features.Character;
using game_vs_backend.Features.Gacha;
using game_vs_backend.Features.Room;
using game_vs_backend.Features.Wallet;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using game_vs_backend.Common.Authentication;
using game_vs_backend.Common.WebSockets;
using game_vs_backend.Data.Interceptors;
using game_vs_backend.Features.Friend.Endpoints;
using game_vs_backend.Features.Friend.Services;
using game_vs_backend.Features.Battle.Endpoints;

namespace game_vs_backend;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        var configuredServerVersion = builder.Configuration["Database:ServerVersion"];

        var timer = System.Diagnostics.Stopwatch.StartNew();
        var serverVersion = string.IsNullOrWhiteSpace(configuredServerVersion)
            ? ServerVersion.AutoDetect(connectionString)
            : ServerVersion.Parse(configuredServerVersion);
        Console.WriteLine($"MySQL 版本配置耗时 {timer.ElapsedMilliseconds}ms");

        builder.Services.AddScoped<AuditSaveChangesInterceptor>();
        builder.Services.AddDbContext<GameDbContext>((serviceProvider, options) =>
            options.UseMySql(connectionString, serverVersion)
                .AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>()));
        
        var jwt = builder.Configuration.GetSection("Jwt");
        var signingKey = jwt["SigningKey"]
                         ?? throw new InvalidOperationException("缺少 Jwt:SigningKey 配置");
        builder.Services.Configure<GachaOptions>(builder.Configuration.GetSection("Gacha"));
        builder.Services.Configure<CharacterOptions>(builder.Configuration.GetSection("Characters"));

        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.EventsType = typeof(JwtAuthEvents);
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Convert.FromBase64String(signingKey)),
                    ValidateIssuer = true,
                    ValidIssuer = jwt["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwt["Audience"],
                    ValidateLifetime = true
                };
            });
        
        builder.Services.AddAuthorization();
        
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();
        
        builder.Services.AddScoped<JwtTokenService>();
        builder.Services.AddScoped<AuthService>();
        builder.Services.AddScoped<CharacterService>();
        builder.Services.AddScoped<FriendService>();
        builder.Services.AddScoped<GachaService>();
        builder.Services.AddScoped<RoomService>();
        builder.Services.AddScoped<BattleService>();
        builder.Services.AddScoped<WalletService>();
        builder.Services.AddScoped<CurrentUser>();
        builder.Services.AddScoped<JwtAuthEvents>();
        
        builder.Services.AddSingleton<WebSocketConnectionManager>();
        builder.Services.AddHostedService<BattleKCPService>();
        var app = builder.Build();
        app.UseExceptionHandler();
        
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        
        if (app.Configuration.GetValue("UseHttpsRedirection", true))
        {
            app.UseHttpsRedirection();
        }
        
        app.UseWebSockets(new WebSocketOptions
        {
            KeepAliveInterval = TimeSpan.FromSeconds(20)
        });

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapAuthEndpoints();
        app.MapRoomEndpoints();
        app.MapBattleEndpoints();
        app.MapWalletEndpoints();
        app.MapGachaEndpoints();
        app.MapCharacterEndpoints();
        app.MapFriendpoints();

        app.MapWebSocketEndpoints();
        app.Run();
    }
}

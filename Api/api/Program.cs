using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json;
using GunsApi.GunsModules;
using GunsApi.GuntypeModules;
using GunsApi.ManufacturerModules;
using GunsApi.CaliberModules;
using GunsApi.ProductionYearModules;
using GunsApi.OwnerModules;
using GunsApi.Main;
using GunsApi.UserManModule;
using GunsApi.ActivityLogModules;
using GunsApi.AssignedGunModule;
using GunsApi.NotificationModule;
using GunsApi.SignalRHubs;
using GunsApi.Security;
using GunsApi.Services;

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddControllers();
    builder.Services.AddSwaggerGen();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSignalR();

    // ----------------------------------------------------------------
    // Repositories
    // ----------------------------------------------------------------
    builder.Services.AddScoped<MyCon>(_ => new MyCon());

    builder.Services.AddScoped<IGunsRepository, GunsRepository>(sp =>
        new GunsRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<IGuntypeRepository, GunTypeRepository>(sp =>
        new GunTypeRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<IManufacturersRepository, ManufacturerRepository>(sp =>
        new ManufacturerRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<ICaliberRepository, CaliberRepository>(sp =>
        new CaliberRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<IProductionYearRepository, ProductionYearRepository>(sp =>
        new ProductionYearRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<IOwnerRepository, OwnerRepository>(sp =>
        new OwnerRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<IUserManRepository, UserManRepository>(sp =>
        new UserManRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<IActivityLogRepository, ActivityLogRepository>(sp =>
        new ActivityLogRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<IAssignedGunRepository, AssignedGunRepository>(sp =>
        new AssignedGunRepository(sp.GetRequiredService<MyCon>()));

    builder.Services.AddScoped<INotificationRepository, NotificationRepository>(sp =>
        new NotificationRepository(sp.GetRequiredService<MyCon>()));

    // ----------------------------------------------------------------
    // Security services (Singleton — in-memory state shared across requests)
    // ----------------------------------------------------------------
    builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
    builder.Services.AddSingleton<ISessionService, InMemorySessionService>();
    builder.Services.AddSingleton<IRefreshTokenStore, InMemoryRefreshTokenStore>();

    // Background service: auto-purges expired sessions every 5 minutes
    builder.Services.AddHostedService<SessionCleanupService>();

    // ----------------------------------------------------------------
    // JWT Configuration
    // ----------------------------------------------------------------
    var jwtKey      = builder.Configuration["Jwt:Key"]      ?? "p7XJ9qA4tZf2LwR8mC0uVbN6yHkT3sPdQ5rE";
    var jwtIssuer   = builder.Configuration["Jwt:Issuer"]   ?? "ContactDB-API";
    var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ContactDB-Client";

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer           = true,
                ValidateAudience         = true,
                ValidateLifetime         = true,          // ← enforces expiry
                ValidateIssuerSigningKey = true,
                ValidIssuer              = jwtIssuer,
                ValidAudience            = jwtAudience,
                IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                // Reduce clock skew so tokens expire closer to the declared time
                ClockSkew                = TimeSpan.FromSeconds(30)
            };

            options.Events = new JwtBearerEvents
            {
                // Read token from cookie OR SignalR query string (WebSocket upgrade)
                OnMessageReceived = ctx =>
                {
                    // SignalR passes token as ?access_token= in the query string
                    var accessToken = ctx.Request.Query["access_token"];
                    var path = ctx.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/dashboardHub"))
                    {
                        ctx.Token = accessToken;
                    }
                    else if (string.IsNullOrEmpty(ctx.Token))
                    {
                        ctx.Token = ctx.Request.Cookies["access_token"];
                    }
                    return Task.CompletedTask;
                },

                // Return a structured JSON 401 so the frontend can distinguish
                // TOKEN_EXPIRED from other 401 scenarios and react accordingly
                // (e.g. auto-trigger a refresh call, then auto-logout if refresh fails).
                OnChallenge = async ctx =>
                {
                    ctx.HandleResponse(); // suppress the default redirect/challenge

                    string code    = "UNAUTHORIZED";
                    string message = "Authentication is required.";

                    if (ctx.AuthenticateFailure is SecurityTokenExpiredException)
                    {
                        code    = "TOKEN_EXPIRED";
                        message = "Your session has expired. Please refresh your token or log in again.";
                        ctx.Response.StatusCode = 401;
                    }
                    else if (ctx.AuthenticateFailure != null)
                    {
                        code    = "INVALID_TOKEN";
                        message = "The provided token is invalid.";
                        ctx.Response.StatusCode = 401;
                    }
                    else
                    {
                        ctx.Response.StatusCode = 401;
                    }

                    ctx.Response.ContentType = "application/json";
                    var payload = JsonSerializer.Serialize(new { code, message });
                    await ctx.Response.WriteAsync(payload);
                },

                // Optionally log/handle token validation failures
                OnAuthenticationFailed = ctx =>
                {
                    if (ctx.Exception is SecurityTokenExpiredException)
                    {
                        ctx.Response.Headers["X-Token-Expired"] = "true";
                    }
                    return Task.CompletedTask;
                }
            };
        });

    // ----------------------------------------------------------------
    // Authorization Policies
    // ----------------------------------------------------------------
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("AdminOnly",    policy => policy.RequireClaim("user_role_id", "1"));
        options.AddPolicy("StaffAndAbove", policy => policy.RequireClaim("user_role_id", "1", "2"));
        options.AddPolicy("AllUsers",     policy => policy.RequireClaim("user_role_id", "1", "2", "3"));
    });

    // ----------------------------------------------------------------
    // CORS
    // ----------------------------------------------------------------
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.SetIsOriginAllowed(origin => true)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        });
    });

    // ================================================================
    // App pipeline
    // ================================================================
    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Guns API V1");
            c.RoutePrefix = "swagger";
        });
    }

    app.UseCors("AllowAll");
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapGet("/", () => Results.Redirect("/swagger"));
    app.MapGet("/index.html", () => Results.Redirect("/swagger"));
    app.MapControllers();
    app.MapHub<DashboardHub>("/dashboardHub");

    app.MapGet("/health", () =>
        Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

    app.MapGet("/db-test", async (MyCon db) =>
    {
        try
        {
            var canConnect = await db.CanConnectAsync();
            return canConnect
                ? Results.Ok(new { status = "Database connection successful", timestamp = DateTime.UtcNow })
                : Results.Problem("Database connection failed");
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Database connection error");
        }
    });

    Console.WriteLine("Starting Guns API...");
    app.Run();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("ERROR: Backend failed to start!");
    Console.WriteLine(ex.ToString());
    Console.ResetColor();
    Environment.Exit(1);
}
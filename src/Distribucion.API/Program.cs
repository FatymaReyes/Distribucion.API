using Distribucion.Application.Interfaces;
using Distribucion.Application.Services;
using Distribucion.API.Authentication;
using Distribucion.API.Hubs;
using Distribucion.Infrastructure.Identity;
using Distribucion.Infrastructure.Persistence;
using Distribucion.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Cryptography;
using System.Threading.RateLimiting;

namespace Distribucion.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            var connectionString = builder.Configuration.GetConnectionString("DistribucionDb")
                ?? throw new InvalidOperationException("Connection string 'DistribucionDb' was not found.");
            builder.Services.AddDbContext<DistribucionDbContext>(options =>
                options.UseSqlServer(connectionString));
            builder.Services.AddProblemDetails();
            builder.Services.AddIdentityCore<DistribucionUser>(options =>
                {
                    options.Password.RequiredLength = 12;
                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireNonAlphanumeric = true;
                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.SignIn.RequireConfirmedEmail = false;
                })
                .AddRoles<IdentityRole>()
                .AddSignInManager()
                .AddEntityFrameworkStores<DistribucionDbContext>();
            builder.Services.AddJwtBearerAuthentication(builder.Configuration, builder.Environment);
            builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
            builder.Services.AddSingleton<SqlServerApplicationLock>();
            builder.Services.AddSingleton(provider =>
            {
                using var scope = provider.CreateScope();
                var passwordHasher = scope.ServiceProvider
                    .GetRequiredService<IPasswordHasher<DistribucionUser>>();
                var randomBytes = RandomNumberGenerator.GetBytes(32);
                try
                {
                    var randomPassword = Convert.ToBase64String(randomBytes);
                    var hash = passwordHasher.HashPassword(new DistribucionUser(), randomPassword);
                    return new DummyPasswordHash(hash);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(randomBytes);
                }
            });
            builder.Services.AddScoped<IdentityRoleInitializer>();
            builder.Services.AddScoped<IIdentityAccountProvisioningService, IdentityAccountProvisioningService>();
            builder.Services.AddScoped<IIdentityAccountStatusService, IdentityAccountStatusService>();
            builder.Services.AddScoped<IdentityAccountEligibilityValidator>();
            builder.Services.AddScoped<IIdentityCredentialValidator, IdentityCredentialValidator>();
            builder.Services.AddScoped<IAuthenticationService, IdentityAuthenticationService>();
            builder.Services.AddSingleton<IJwtAccessTokenIssuer, JwtAccessTokenIssuer>();
            builder.Services.AddScoped<IJwtSessionValidator, JwtSessionValidator>();
            builder.Services.AddScoped<IConductorRepository, ConductorRepository>();
            builder.Services.AddScoped<IConductorService, ConductorService>();
            builder.Services.AddScoped<ITiendaRepository, TiendaRepository>();
            builder.Services.AddScoped<ITiendaService, TiendaService>();
            builder.Services.AddScoped<IVehiculoRepository, VehiculoRepository>();
            builder.Services.AddScoped<IVehiculoService, VehiculoService>();
            builder.Services.AddScoped<IRutaRepository, RutaRepository>();
            builder.Services.AddScoped<IRutaService, RutaService>();
            builder.Services.AddScoped<IVersionRutaRepository, VersionRutaRepository>();
            builder.Services.AddScoped<IVersionRutaService, VersionRutaService>();
            builder.Services.AddScoped<IAsignacionRepository, AsignacionRepository>();
            builder.Services.AddScoped<IAsignacionService, AsignacionService>();
            builder.Services.AddScoped<IVisitaRepository, VisitaRepository>();
            builder.Services.AddScoped<IVisitaService, VisitaService>();
            builder.Services.AddScoped<IUbicacionGpsRepository, UbicacionGpsRepository>();
            builder.Services.AddScoped<IUbicacionGpsService, UbicacionGpsService>();
            builder.Services.AddScoped<ISeguimientoGpsAccessService, SeguimientoGpsAccessService>();
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.ContentType = "application/json";
                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new { message = "Demasiadas solicitudes." },
                        cancellationToken);
                };
                options.AddPolicy("auth-login", context =>
                    RateLimitPartition.GetSlidingWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 6,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));
                options.AddPolicy("auth-refresh", context =>
                    RateLimitPartition.GetSlidingWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 20,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 6,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));
                options.AddPolicy("auth-logout", context =>
                    RateLimitPartition.GetSlidingWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 30,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 6,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));
            });

            builder.Services.AddControllers();
            builder.Services.AddSignalR();
            builder.Services.AddSingleton<SeguimientoConnectionRegistry>();
            builder.Services.AddSingleton<IAuthenticationSessionRevocationNotifier>(serviceProvider =>
                serviceProvider.GetRequiredService<SeguimientoConnectionRegistry>());
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            var app = builder.Build();

            _ = app.Services.GetRequiredService<IJwtAccessTokenIssuer>();
            _ = app.Services.GetRequiredService<DummyPasswordHash>();

            await using (var scope = app.Services.CreateAsyncScope())
            {
                var roleInitializer = scope.ServiceProvider.GetRequiredService<IdentityRoleInitializer>();
                await roleInitializer.InitializeAsync(CancellationToken.None);
            }

            // Configure the HTTP request pipeline.
            app.UseExceptionHandler();
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseRouting();
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();
            app.MapHub<SeguimientoHub>(SeguimientoHub.Route);

            app.Run();
        }
    }
}

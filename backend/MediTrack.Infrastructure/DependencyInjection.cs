using MediTrack.Application.Common.Interfaces;
using MediTrack.Infrastructure.Auth;
using MediTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MediTrack.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<MediTrackDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Default"),
                sql => sql.EnableRetryOnFailure()));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<MediTrackDbContext>());

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        services.AddSingleton<IClock, Clock>();

        services.AddScoped<IAuditWriter, Audit.AuditWriter>();
        services.AddSingleton<IEmailSender, Notifications.DevEmailSender>();
        services.AddHostedService<Notifications.ReminderBackgroundService>();
        services.AddScoped<Seed.DemoDataSeeder>();

        return services;
    }
}

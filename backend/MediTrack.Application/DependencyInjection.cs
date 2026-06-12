using FluentValidation;
using MediTrack.Application.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace MediTrack.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<AuthService>(includeInternalTypes: true);
        services.AddScoped<AuthService>();
        services.AddScoped<Doctors.DoctorService>();
        services.AddScoped<Appointments.AppointmentService>();
        return services;
    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VetClinic.Services.Appointments;
using VetClinic.Services.Pets;
using VetClinic.Services.Vets;

namespace VetClinic.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddVetClinicServices(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IPetService, PetService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IVetService, VetService>();
        return services;
    }
}

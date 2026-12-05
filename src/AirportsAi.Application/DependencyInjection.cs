using AirportsAi.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AirportsAi.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Where MediatR's licence key is read from: user secrets locally, or the environment variable
    /// MediatR__LicenseKey. MediatR also reads MEDIATR_LICENSE_KEY itself.
    /// </summary>
    public const string MediatRLicenseKeySetting = "MediatR:LicenseKey";

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            configuration.AddOpenBehavior(typeof(ValidationBehaviour<,>));
            configuration.LicenseKeyFactory = provider =>
                provider.GetService<IConfiguration>()?[MediatRLicenseKeySetting];
        });

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        // Validation messages in English whatever the machine's language, so they read the same
        // locally, on the server and in tests.
        ValidatorOptions.Global.LanguageManager.Enabled = false;

        return services;
    }
}

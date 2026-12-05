using AirportsAi.Application;
using AirportsAi.Domain;

namespace AirportsAi.Infrastructure;

/// <summary>
/// Names this assembly in the architecture tests. Its parameters are the layers this one may
/// depend on, which also keeps those references in the compiled assembly.
/// </summary>
public record InfrastructureAssemblyReferenceType(
    ApplicationAssemblyReferenceType Application,
    DomainAssemblyReferenceType Domain);

using AirportsAi.Application;
using AirportsAi.Domain;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

namespace AirportsAi.Api;

/// <summary>
/// Names this assembly in the architecture tests. Its parameters are the layers this one may
/// depend on, which also keeps those references in the compiled assembly.
/// </summary>
public record ApiAssemblyReferenceType(
    PresentationAssemblyReferenceType Presentation,
    InfrastructureAssemblyReferenceType Infrastructure,
    ApplicationAssemblyReferenceType Application,
    DomainAssemblyReferenceType Domain);

using AirportsAi.Application;
using AirportsAi.Contracts;
using AirportsAi.Domain;

namespace AirportsAi.Presentation;

/// <summary>
/// Names this assembly in the architecture tests. Its parameters are the layers this one may
/// depend on, which also keeps those references in the compiled assembly.
/// </summary>
public record PresentationAssemblyReferenceType(
    ApplicationAssemblyReferenceType Application,
    ContractsAssemblyReferenceType Contracts,
    DomainAssemblyReferenceType Domain);

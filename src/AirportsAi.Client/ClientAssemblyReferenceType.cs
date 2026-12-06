using AirportsAi.Contracts;

namespace AirportsAi.Client;

/// <summary>
/// Names this assembly in the architecture tests. Its parameters are the projects this one may
/// depend on, which also keeps those references in the compiled assembly: only the contracts,
/// never the server's own projects.
/// </summary>
public record ClientAssemblyReferenceType(ContractsAssemblyReferenceType Contracts);

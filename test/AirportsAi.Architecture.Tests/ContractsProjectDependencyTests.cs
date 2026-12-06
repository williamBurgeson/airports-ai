using AirportsAi.Api;
using AirportsAi.Application;
using AirportsAi.Contracts;
using AirportsAi.Domain;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

namespace AirportsAi.Architecture.Tests;

/// <summary>
/// The contracts are the wire types the API and its clients share, so they depend on none of the
/// server's projects: a client that references them gets nothing of the server with them.
/// </summary>
public class ContractsProjectDependencyTests
{
    // Assemblies Contracts shouldn't depend on

    [Fact]
    public void Contracts_Should_Not_Depend_On_Domain() =>
        typeof(ContractsAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<DomainAssemblyReferenceType>("Contracts should not depend on Domain");

    [Fact]
    public void Contracts_Should_Not_Depend_On_Application() =>
        typeof(ContractsAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApplicationAssemblyReferenceType>("Contracts should not depend on Application");

    [Fact]
    public void Contracts_Should_Not_Depend_On_Infrastructure() =>
        typeof(ContractsAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<InfrastructureAssemblyReferenceType>("Contracts should not depend on Infrastructure");

    [Fact]
    public void Contracts_Should_Not_Depend_On_Presentation() =>
        typeof(ContractsAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<PresentationAssemblyReferenceType>("Contracts should not depend on Presentation");

    [Fact]
    public void Contracts_Should_Not_Depend_On_Api() =>
        typeof(ContractsAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApiAssemblyReferenceType>("Contracts should not depend on Api");
}

using AirportsAi.Api;
using AirportsAi.Application;
using AirportsAi.Client;
using AirportsAi.Contracts;
using AirportsAi.Domain;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

namespace AirportsAi.Architecture.Tests;

/// <summary>
/// The client knows the API only by its contracts, as any app on a phone or PC would: none of the
/// server's projects travel with it.
/// </summary>
public class ClientProjectDependencyTests
{
    // Assemblies Client should depend on

    [Fact]
    public void Client_Should_Depend_On_Contracts() =>
        typeof(ClientAssemblyReferenceType)
            .Assembly
            .ShouldReference<ContractsAssemblyReferenceType>("Client should depend on Contracts");

    // Assemblies Client shouldn't depend on

    [Fact]
    public void Client_Should_Not_Depend_On_Domain() =>
        typeof(ClientAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<DomainAssemblyReferenceType>("Client should not depend on Domain");

    [Fact]
    public void Client_Should_Not_Depend_On_Application() =>
        typeof(ClientAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApplicationAssemblyReferenceType>("Client should not depend on Application");

    [Fact]
    public void Client_Should_Not_Depend_On_Infrastructure() =>
        typeof(ClientAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<InfrastructureAssemblyReferenceType>("Client should not depend on Infrastructure");

    [Fact]
    public void Client_Should_Not_Depend_On_Presentation() =>
        typeof(ClientAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<PresentationAssemblyReferenceType>("Client should not depend on Presentation");

    [Fact]
    public void Client_Should_Not_Depend_On_Api() =>
        typeof(ClientAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApiAssemblyReferenceType>("Client should not depend on Api");
}

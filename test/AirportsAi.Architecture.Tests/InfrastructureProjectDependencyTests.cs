using AirportsAi.Api;
using AirportsAi.Application;
using AirportsAi.Domain;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

namespace AirportsAi.Architecture.Tests;

public class InfrastructureProjectDependencyTests
{
    // Assemblies Infrastructure should depend on

    [Fact]
    public void Infrastructure_Should_Depend_On_Application() =>
        typeof(InfrastructureAssemblyReferenceType)
            .Assembly
            .ShouldReference<ApplicationAssemblyReferenceType>("Infrastructure should depend on Application");

    [Fact]
    public void Infrastructure_Should_Depend_On_Domain() =>
        typeof(InfrastructureAssemblyReferenceType)
            .Assembly
            .ShouldReference<DomainAssemblyReferenceType>("Infrastructure should depend on Domain");

    // Assemblies Infrastructure shouldn't depend on

    [Fact]
    public void Infrastructure_Should_Not_Depend_On_Presentation() =>
        typeof(InfrastructureAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<PresentationAssemblyReferenceType>("Infrastructure should not depend on Presentation");

    [Fact]
    public void Infrastructure_Should_Not_Depend_On_Api() =>
        typeof(InfrastructureAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApiAssemblyReferenceType>("Infrastructure should not depend on Api");
}

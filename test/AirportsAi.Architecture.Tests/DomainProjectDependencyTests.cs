using AirportsAi.Api;
using AirportsAi.Application;
using AirportsAi.Domain;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

namespace AirportsAi.Architecture.Tests;

public class DomainProjectDependencyTests
{
    // Assemblies Domain shouldn't depend on

    [Fact]
    public void Domain_Should_Not_Depend_On_Application() =>
        typeof(DomainAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApplicationAssemblyReferenceType>("Domain should not depend on Application");

    [Fact]
    public void Domain_Should_Not_Depend_On_Infrastructure() =>
        typeof(DomainAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<InfrastructureAssemblyReferenceType>("Domain should not depend on Infrastructure");

    [Fact]
    public void Domain_Should_Not_Depend_On_Presentation() =>
        typeof(DomainAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<PresentationAssemblyReferenceType>("Domain should not depend on Presentation");

    [Fact]
    public void Domain_Should_Not_Depend_On_Api() =>
        typeof(DomainAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApiAssemblyReferenceType>("Domain should not depend on Api");
}

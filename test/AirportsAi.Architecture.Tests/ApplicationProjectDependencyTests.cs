using AirportsAi.Api;
using AirportsAi.Application;
using AirportsAi.Domain;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

namespace AirportsAi.Architecture.Tests;

public class ApplicationProjectDependencyTests
{
    // Assemblies Application should depend on

    [Fact]
    public void Application_Should_Depend_On_Domain() =>
        typeof(ApplicationAssemblyReferenceType)
            .Assembly
            .ShouldReference<DomainAssemblyReferenceType>("Application should depend on Domain");

    // Assemblies Application shouldn't depend on

    [Fact]
    public void Application_Should_Not_Depend_On_Infrastructure() =>
        typeof(ApplicationAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<InfrastructureAssemblyReferenceType>("Application should not depend on Infrastructure");

    [Fact]
    public void Application_Should_Not_Depend_On_Presentation() =>
        typeof(ApplicationAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<PresentationAssemblyReferenceType>("Application should not depend on Presentation");

    [Fact]
    public void Application_Should_Not_Depend_On_Api() =>
        typeof(ApplicationAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApiAssemblyReferenceType>("Application should not depend on Api");
}

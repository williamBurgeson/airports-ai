using AirportsAi.Api;
using AirportsAi.Application;
using AirportsAi.Domain;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

namespace AirportsAi.Architecture.Tests;

public class ApiProjectDependencyTests
{
    // Assemblies Api should depend on

    [Fact]
    public void Api_Should_Depend_On_Presentation() =>
        typeof(ApiAssemblyReferenceType)
            .Assembly
            .ShouldReference<PresentationAssemblyReferenceType>("Api should depend on Presentation");

    [Fact]
    public void Api_Should_Depend_On_Infrastructure() =>
        typeof(ApiAssemblyReferenceType)
            .Assembly
            .ShouldReference<InfrastructureAssemblyReferenceType>("Api should depend on Infrastructure");

    [Fact]
    public void Api_Should_Depend_On_Application() =>
        typeof(ApiAssemblyReferenceType)
            .Assembly
            .ShouldReference<ApplicationAssemblyReferenceType>("Api should depend on Application");

    [Fact]
    public void Api_Should_Depend_On_Domain() =>
        typeof(ApiAssemblyReferenceType)
            .Assembly
            .ShouldReference<DomainAssemblyReferenceType>("Api should depend on Domain");
}

using AirportsAi.Api;
using AirportsAi.Application;
using AirportsAi.Contracts;
using AirportsAi.Domain;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

namespace AirportsAi.Architecture.Tests;

public class PresentationProjectDependencyTests
{
    // Assemblies Presentation should depend on

    [Fact]
    public void Presentation_Should_Depend_On_Application() =>
        typeof(PresentationAssemblyReferenceType)
            .Assembly
            .ShouldReference<ApplicationAssemblyReferenceType>("Presentation should depend on Application");

    [Fact]
    public void Presentation_Should_Depend_On_Contracts() =>
        typeof(PresentationAssemblyReferenceType)
            .Assembly
            .ShouldReference<ContractsAssemblyReferenceType>("Presentation serves the contracts' types");

    [Fact]
    public void Presentation_Should_Depend_On_Domain() =>
        typeof(PresentationAssemblyReferenceType)
            .Assembly
            .ShouldReference<DomainAssemblyReferenceType>("Presentation should depend on Domain");

    // Assemblies Presentation shouldn't depend on

    [Fact]
    public void Presentation_Should_Not_Depend_On_Infrastructure() =>
        typeof(PresentationAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<InfrastructureAssemblyReferenceType>("Presentation should not depend on Infrastructure");

    [Fact]
    public void Presentation_Should_Not_Depend_On_Api() =>
        typeof(PresentationAssemblyReferenceType)
            .Assembly
            .ShouldNotReference<ApiAssemblyReferenceType>("Presentation should not depend on Api");
}

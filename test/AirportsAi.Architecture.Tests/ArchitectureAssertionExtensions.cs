using System.Reflection;
using AwesomeAssertions;

namespace AirportsAi.Architecture.Tests;

public static class ArchitectureAssertionExtensions
{
    public static void ShouldReference<TAssemblyMarkerType>(
        this Assembly assembly, string because = "", params object[] becauseArgs) =>
        References<TAssemblyMarkerType>(assembly).Should().BeTrue(because, becauseArgs);

    public static void ShouldNotReference<TAssemblyMarkerType>(
        this Assembly assembly, string because = "", params object[] becauseArgs) =>
        References<TAssemblyMarkerType>(assembly).Should().BeFalse(because, becauseArgs);

    private static bool References<TAssemblyMarkerType>(Assembly assembly)
    {
        var targetAssembly = typeof(TAssemblyMarkerType).Assembly;
        return assembly.GetReferencedAssemblies()
            .Select(Assembly.Load)
            .Any(a => a == targetAssembly);
    }
}

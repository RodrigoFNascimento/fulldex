using System.Reflection;
using Xunit;

namespace FullDex.Tests.Architecture;

/// <summary>
/// Verifies the dependency direction between application layers.
/// </summary>
public sealed class DependencyRuleTests
{
    /// <summary>
    /// Verifies that the domain does not reference outer layers or frameworks.
    /// </summary>
    [Fact]
    public void Domain_does_not_reference_outer_layers_or_frameworks()
    {
        // Arrange
        var references = GetReferenceNames(typeof(FullDex.Domain.PokedexProgress).Assembly);

        // Act
        var forbiddenReferences = references
            .Intersect([
                "FullDex.Application",
                "FullDex.Infrastructure",
                "FullDex",
                "Avalonia",
                "PKHeX.Core",
                "Velopack"])
            .ToArray();

        // Assert
        Assert.Empty(forbiddenReferences);
    }

    /// <summary>
    /// Verifies that the application does not reference outer layers or frameworks.
    /// </summary>
    [Fact]
    public void Application_does_not_reference_outer_layers_or_frameworks()
    {
        // Arrange
        var references = GetReferenceNames(typeof(FullDex.Application.ISaveFileParser).Assembly);

        // Act
        var forbiddenReferences = references
            .Intersect([
                "FullDex.Infrastructure",
                "FullDex",
                "Avalonia",
                "PKHeX.Core",
                "Velopack"])
            .ToArray();

        // Assert
        Assert.Empty(forbiddenReferences);
    }

    /// <summary>
    /// Verifies that infrastructure does not reference the desktop layer.
    /// </summary>
    [Fact]
    public void Infrastructure_does_not_reference_the_desktop_layer()
    {
        // Arrange
        var references = GetReferenceNames(typeof(FullDex.Infrastructure.PkhexSaveFileParser).Assembly);

        // Act
        var forbiddenReferences = references
            .Intersect(["FullDex"])
            .ToArray();

        // Assert
        Assert.Empty(forbiddenReferences);
    }

    /// <summary>
    /// Verifies that the desktop layer references its required outer layers.
    /// </summary>
    [Fact]
    public void Desktop_references_the_application_and_infrastructure_layers()
    {
        // Arrange
        var references = GetReferenceNames(typeof(FullDex.Desktop.App).Assembly);

        // Act
        var requiredReferences = new[]
        {
            "FullDex.Application",
            "FullDex.Infrastructure"
        };

        // Assert
        Assert.All(requiredReferences, reference => Assert.Contains(reference, references));
    }

    private static IReadOnlySet<string> GetReferenceNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
}

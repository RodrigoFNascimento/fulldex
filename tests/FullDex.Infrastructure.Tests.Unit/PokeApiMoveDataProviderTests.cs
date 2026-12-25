using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Verifies parsing of PokéAPI move data.
/// </summary>
public sealed class PokeApiMoveDataProviderTests
{
    /// <summary>
    /// Verifies that a status move has no power.
    /// </summary>
    [Fact]
    public void Status_move_has_no_power()
    {
        // Arrange
        var json = PokeApiMoveDataProvider.Reduce("""{ "id": 45, "power": null, "damage_class": { "name": "status" }, "past_values": [] }""");

        // Act
        var data = PokeApiMoveDataProvider.Select(PokeApiMoveDataProvider.Parse(json, 45), GameFamily.RubySapphireEmerald);

        // Assert
        Assert.Equal(new MoveBattleData(null, MoveCategory.Status), data);
    }
}

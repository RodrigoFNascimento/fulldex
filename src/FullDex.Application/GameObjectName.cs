namespace FullDex.Application;

/// <summary>
/// Pairs the identifier of a game object, such as a move or an ability, with its localized name.
/// </summary>
/// <param name="Id">The identifier in the games' internal numbering.</param>
/// <param name="Name">The localized name.</param>
public sealed record GameObjectName(int Id, string Name);

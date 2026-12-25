namespace FullDex.Domain;

/// <summary>
/// Identifies a group of species that can breed with each other, numbered as the games store it.
/// </summary>
public enum EggGroup
{
    /// <summary>
    /// The Monster group.
    /// </summary>
    Monster = 1,

    /// <summary>
    /// The Water 1 group.
    /// </summary>
    Water1,

    /// <summary>
    /// The Bug group.
    /// </summary>
    Bug,

    /// <summary>
    /// The Flying group.
    /// </summary>
    Flying,

    /// <summary>
    /// The Field group.
    /// </summary>
    Field,

    /// <summary>
    /// The Fairy group.
    /// </summary>
    Fairy,

    /// <summary>
    /// The Grass group.
    /// </summary>
    Grass,

    /// <summary>
    /// The Human-Like group.
    /// </summary>
    HumanLike,

    /// <summary>
    /// The Water 3 group.
    /// </summary>
    Water3,

    /// <summary>
    /// The Mineral group.
    /// </summary>
    Mineral,

    /// <summary>
    /// The Amorphous group.
    /// </summary>
    Amorphous,

    /// <summary>
    /// The Water 2 group.
    /// </summary>
    Water2,

    /// <summary>
    /// The Ditto group, which breeds with every group except Undiscovered.
    /// </summary>
    Ditto,

    /// <summary>
    /// The Dragon group.
    /// </summary>
    Dragon,

    /// <summary>
    /// The Undiscovered group, whose species can't breed.
    /// </summary>
    Undiscovered
}

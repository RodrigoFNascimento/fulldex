namespace FullDex.Domain;

/// <summary>
/// Contains the forms of one species that a save records, and which of them the player has seen.
/// </summary>
/// <param name="Forms">
/// The form numbers the save records for the species, in the games' internal numbering, where 0 is the regular form.
/// Forms that last only for a battle, such as Mega Evolutions, aren't included.
/// </param>
/// <param name="SeenForms">The form numbers the save records as seen, which are all in <paramref name="Forms"/>.</param>
/// <remarks>
/// The saves record which forms were seen, but record caught only for the whole species, so a form has no caught state.
/// </remarks>
public sealed record SpeciesForms(IReadOnlyList<int> Forms, IReadOnlySet<int> SeenForms)
{
    /// <summary>
    /// Gets the number of forms seen.
    /// </summary>
    public int SeenCount => Forms.Count(SeenForms.Contains);
}

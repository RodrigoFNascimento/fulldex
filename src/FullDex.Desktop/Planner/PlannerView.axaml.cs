using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace FullDex.Desktop;

/// <summary>
/// Shows the goals, and the chosen goal's map, places, and species.
/// </summary>
public partial class PlannerView : UserControl
{
    /// <summary>
    /// Occurs when the player opens a species in the Pokédex screen, with how focus moves there.
    /// </summary>
    internal event Action<SpeciesStateViewModel, NavigationMethod>? SpeciesOpened;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlannerView"/> class.
    /// </summary>
    public PlannerView()
    {
        InitializeComponent();
        PlannerList.PassEnterToWindow();
        PlannerList.PageWithSelection();
        PlaceList.PageWithSelection();
    }

    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;

    /// <summary>
    /// Focuses the selected goal.
    /// </summary>
    internal void FocusSelectedGoal() =>
        this.GetVisualDescendants()
            .OfType<ListBoxItem>()
            .FirstOrDefault(item => item.IsSelected && item.DataContext is SpeciesGoalOption && item.IsEffectivelyVisible)
            ?.Focus(NavigationMethod.Tab);

    /// <summary>
    /// Opens the selected species in the Pokédex screen when Enter is pressed in the species list.
    /// </summary>
    /// <param name="e">The key event data.</param>
    /// <param name="focused">The focused control, if any.</param>
    /// <returns>Whether the key was handled.</returns>
    internal bool HandleKey(KeyEventArgs e, Visual? focused)
    {
        if (e.Key != Key.Enter
            || e.KeyModifiers != KeyModifiers.None
            || focused is null
            || !PlannerList.IsVisualAncestorOf(focused)
            || ViewModel.Planner.SelectedSpecies is not { } species)
        {
            return false;
        }

        SpeciesOpened?.Invoke(species, NavigationMethod.Tab);
        return true;
    }

    private void PlannerList_OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual source
            && source.FindAncestorOfType<ListBoxItem>(includeSelf: true) is { DataContext: SpeciesStateViewModel species })
        {
            e.Handled = true;
            SpeciesOpened?.Invoke(species, NavigationMethod.Pointer);
        }
    }

    private void ShowHiddenSpeciesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        ViewModel.ShowHiddenPlannerSpecies();

        // Once the list has species, the button above it replaces the one in the empty list's message, so keep the focus.
        if (sender is Button { IsEffectivelyVisible: false } && ShowHiddenButton.IsEffectivelyVisible)
        {
            ShowHiddenButton.Focus();
        }
    }

    private void PlannerMap_OnPlaceClicked(object? sender, RegionMapPlaceClickedEventArgs e)
    {
        e.Handled = ViewModel.Planner.SelectPlaceOnMap(e.LocationIds);
    }
}

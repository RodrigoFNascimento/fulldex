using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace FullDex.Desktop;

/// <summary>
/// Shows what the player owns of each species, and where each Pokémon of the selected species is.
/// </summary>
public partial class CollectionView : UserControl
{
    /// <summary>
    /// Occurs when the player opens a species in the Pokédex screen, with how focus moves there.
    /// </summary>
    internal event Action<SpeciesStateViewModel, NavigationMethod>? SpeciesOpened;

    /// <summary>
    /// Initializes a new instance of the <see cref="CollectionView"/> class.
    /// </summary>
    public CollectionView()
    {
        InitializeComponent();
        CollectionList.PassEnterToWindow();
        CollectionList.PageWithSelection();
    }

    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;

    /// <summary>
    /// Focuses the search box and selects its text, when the screen is shown.
    /// </summary>
    /// <returns>Whether the search box was focused.</returns>
    internal bool FocusSearchBox()
    {
        // Ask the screen, not the box: until a screen is first shown, its content isn't in the window's visual tree, and a
        // control outside the tree reports itself as visible.
        if (!IsEffectivelyVisible)
        {
            return false;
        }

        CollectionSearchBox.Focus(NavigationMethod.Tab);
        CollectionSearchBox.SelectAll();
        return true;
    }

    /// <summary>
    /// Focuses the selected species in the list.
    /// </summary>
    internal void FocusSelectedSpecies() => CollectionList.FocusSelectedItem();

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
            || !CollectionList.IsVisualAncestorOf(focused)
            || ViewModel.Collection.SelectedRow is not { } row)
        {
            return false;
        }

        SpeciesOpened?.Invoke(row.Species, NavigationMethod.Tab);
        return true;
    }

    private void CollectionSearchBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !string.IsNullOrEmpty(CollectionSearchBox.Text))
        {
            CollectionSearchBox.Text = string.Empty;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = CollectionList.FocusSelectedItem();
        }
    }

    private void OpenCollectionSpeciesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel.Collection.SelectedRow is { } row)
        {
            // A click leaves the focus ring off; Space or Enter on the focused button keeps it.
            SpeciesOpened?.Invoke(row.Species, sender is Button { IsPointerOver: true } ? NavigationMethod.Pointer : NavigationMethod.Tab);
        }
    }
}

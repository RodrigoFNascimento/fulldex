using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Shows the species list or grid with its search and filters, and the selected species' details.
/// </summary>
public partial class PokedexView : UserControl
{
    private const double SpriteRowMinHeight = 64;
    private const double SpriteRowMaxHeight = 150;
    private const double ShortCardGap = 14;

    /// <summary>
    /// Initializes a new instance of the <see cref="PokedexView"/> class.
    /// </summary>
    public PokedexView()
    {
        InitializeComponent();
        SpeciesList.PassEnterToWindow();
        SpeciesGrid.PassEnterToWindow();
        SpeciesList.PageWithSelection();
        SpeciesGrid.PageWithSelection();
    }

    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;

    private ListBox VisibleSpeciesList => ViewModel.ShowsSpeciesGrid ? SpeciesGrid : SpeciesList;

    /// <summary>
    /// Sizes the detail panel's first row for the sprite above the card, or, once the theme moves the sprite into the card
    /// in a short window, to a gap above it. A row definition can't be styled, so the window sets it.
    /// </summary>
    /// <param name="showsSprite">Whether the sprite is drawn above the card.</param>
    internal void ShowSpriteRow(bool showsSprite)
    {
        var row = DetailGrid.RowDefinitions[0];
        row.MinHeight = showsSprite ? SpriteRowMinHeight : ShortCardGap;
        row.MaxHeight = showsSprite ? SpriteRowMaxHeight : ShortCardGap;
    }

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

        SearchBox.Focus(NavigationMethod.Tab);
        SearchBox.SelectAll();
        return true;
    }

    /// <summary>
    /// Focuses the selected species in the list or the grid.
    /// </summary>
    /// <param name="method">How focus moves, which decides whether the focus ring is drawn.</param>
    /// <returns>Whether the species was focused.</returns>
    internal bool FocusSelectedSpecies(NavigationMethod method = NavigationMethod.Tab) => VisibleSpeciesList.FocusSelectedItem(method);

    /// <summary>
    /// Scrolls the selected species into view after the screen switches between the list and the grid.
    /// </summary>
    internal void ScrollSelectionIntoView() =>
        // The view that was hidden lays out its items only once it's shown, so wait for that layout pass.
        Dispatcher.UIThread.Post(
            () =>
            {
                var speciesList = VisibleSpeciesList;
                if (speciesList.SelectedItem is { } item)
                {
                    speciesList.ScrollIntoView(item);
                }
            },
            DispatcherPriority.Loaded);

    /// <summary>
    /// Handles the keys that switch detail tabs, and those that move between the species and the detail tabs.
    /// </summary>
    /// <param name="e">The key event data.</param>
    /// <param name="focused">The focused control, if any.</param>
    /// <returns>Whether the key was handled.</returns>
    internal bool HandleKey(KeyEventArgs e, Visual? focused)
    {
        var inSpeciesRows = focused is not null && SpeciesList.IsVisualAncestorOf(focused);
        var inSpeciesList = inSpeciesRows || (focused is not null && SpeciesGrid.IsVisualAncestorOf(focused));
        var inDetailTabs = focused is not null && DetailTabList.IsVisualAncestorOf(focused);

        var isTabShortcut = e.Key == Key.Tab
            && (e.KeyModifiers == KeyModifiers.Control || e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift));
        var isListArrow = inSpeciesRows && e.KeyModifiers == KeyModifiers.None && e.Key is Key.Left or Key.Right;
        if (isTabShortcut || isListArrow)
        {
            var forward = isTabShortcut ? !e.KeyModifiers.HasFlag(KeyModifiers.Shift) : e.Key == Key.Right;
            if (!ViewModel.SelectAdjacentDetailTab(forward))
            {
                return false;
            }

            if (inDetailTabs)
            {
                DetailTabList.FocusSelectedItem();
            }

            return true;
        }

        if (e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        if (e.Key == Key.Enter && inSpeciesList)
        {
            return DetailTabList.FocusSelectedItem();
        }

        return e.Key == Key.Escape && !inSpeciesList && ViewModel.ShowsPokedex && FocusSelectedSpecies();
    }

    private void SearchBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !string.IsNullOrEmpty(SearchBox.Text))
        {
            SearchBox.Text = string.Empty;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = VisibleSpeciesList.FocusSelectedItem();
        }
    }

    private void AddFilterItem_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: SpeciesFilterChip filter })
        {
            return;
        }

        e.Handled = true;
        ViewModel.Filters.AddFilter(filter);
        // The new chip's drop-down opens at once, so choosing the filter and its value is one step.
        var picker = filter switch
        {
            SpeciesFilterChip.Type => TypeChipPicker,
            SpeciesFilterChip.Generation => GenerationChipPicker,
            SpeciesFilterChip.Move => MoveChipPicker,
            _ => AbilityChipPicker
        };
        Dispatcher.UIThread.Post(() =>
        {
            picker.Focus(NavigationMethod.Tab);
            picker.IsDropDownOpen = true;
        });
    }

    private void RemoveFilterButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SpeciesFilterChip filter })
        {
            return;
        }

        e.Handled = true;
        ViewModel.Filters.RemoveFilter(filter);
        // The removed chip's button disappears, so keep keyboard focus in the toolbar.
        Dispatcher.UIThread.Post(() =>
        {
            if (AddFilterButton.IsEffectivelyVisible)
            {
                AddFilterButton.Focus(NavigationMethod.Tab);
            }
            else
            {
                SearchBox.Focus(NavigationMethod.Tab);
            }
        });
    }

    private async void ExportMissingButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var missing = ViewModel.MissingSpecies;
        if (missing.Count == 0)
        {
            ViewModel.StatusMessage = UiText.NothingMissing;
            return;
        }

        var file = await TopLevel.GetTopLevel(this)!.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = UiText.ExportMissingTitle,
            SuggestedFileName = UiText.ExportMissingFileName,
            DefaultExtension = "csv",
            ShowOverwritePrompt = true,
            FileTypeChoices =
            [
                new FilePickerFileType(UiText.CsvFileType) { Patterns = ["*.csv"], MimeTypes = ["text/csv"] },
                new FilePickerFileType(UiText.PlainTextFileType) { Patterns = ["*.txt"], MimeTypes = ["text/plain"] }
            ]
        });
        if (file is null)
        {
            return;
        }

        using (file)
        {
            // CSV starts with a byte order mark so spreadsheet apps read accented names, such as Flabébé, as UTF-8.
            var plainText = MissingSpeciesExport.IsPlainText(file.Name);
            var text = plainText ? MissingSpeciesExport.ToPlainText(missing) : MissingSpeciesExport.ToCsv(missing);
            try
            {
                await using var stream = await file.OpenWriteAsync();
                if (stream.CanSeek)
                {
                    stream.SetLength(0);
                }

                await using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: !plainText));
                await writer.WriteAsync(text);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                ViewModel.StatusMessage = string.Format(UiText.ExportFailedFormat, file.Name);
                return;
            }

            ViewModel.StatusMessage = string.Format(UiText.ExportedMissingFormat, missing.Count, file.Name);
        }
    }

    private void EvolutionStage_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: EvolutionStageViewModel stage })
        {
            ViewModel.SelectEvolutionStage(stage.SpeciesId);
            e.Handled = true;
        }
    }
}

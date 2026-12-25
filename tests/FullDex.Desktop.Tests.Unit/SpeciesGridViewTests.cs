using System.Xml.Linq;
using Avalonia.Input;
using FullDex.Application;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the grid view of the species: the switch between list and grid, the tile layout, and the arrow keys.
/// </summary>
public sealed class SpeciesGridViewTests
{
    /// <summary>
    /// Verifies that the species show as a list on first launch.
    /// </summary>
    [Fact]
    public void List_view_shows_when_no_view_is_saved()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();

        // Act
        var viewModel = new MainWindowViewModel(nameProvider);

        // Assert
        Assert.True(viewModel.ShowsSpeciesList);
        Assert.False(viewModel.ShowsSpeciesGrid);
    }

    /// <summary>
    /// Verifies that the grid view chosen in an earlier session is restored.
    /// </summary>
    [Fact]
    public void Saved_grid_view_is_restored()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, ShowSpeciesGrid: true));

        // Act
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Assert
        Assert.True(viewModel.ShowsSpeciesGrid);
        Assert.False(viewModel.ShowsSpeciesList);
    }

    /// <summary>
    /// Verifies that choosing the grid saves it with the other options and announces both views.
    /// </summary>
    [Fact]
    public void Choosing_the_grid_saves_it()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: true));
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        // Act
        viewModel.ShowsSpeciesGrid = true;

        // Assert
        Assert.False(viewModel.ShowsSpeciesList);
        Assert.Contains(nameof(MainWindowViewModel.ShowsSpeciesGrid), changed);
        Assert.Contains(nameof(MainWindowViewModel.ShowsSpeciesList), changed);
        preferencesStore.Received(1).Save(new UserPreferences(ShowUnseenSpecies: true, ShowSpeciesGrid: true));
    }

    /// <summary>
    /// Verifies that the list button only chooses the list, because the switch unchecks the other button when one is
    /// chosen.
    /// </summary>
    [Fact]
    public void Unchecking_a_view_does_not_change_the_view()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>()) { ShowsSpeciesGrid = true };

        // Act
        viewModel.ShowsSpeciesList = false;
        var afterUnchecking = viewModel.ShowsSpeciesGrid;
        viewModel.ShowsSpeciesList = true;

        // Assert
        Assert.True(afterUnchecking);
        Assert.False(viewModel.ShowsSpeciesGrid);
    }

    /// <summary>
    /// Verifies that the grid shows the list's species and selection in a virtualized tile panel.
    /// </summary>
    [Fact]
    public void Grid_shares_the_list_species_and_virtualizes_its_tiles()
    {
        // Arrange
        var document = ViewMarkup.Load("PokedexView.axaml");
        var listBoxes = document.Descendants().Where(element => element.Name.LocalName == "ListBox").ToArray();

        // Act
        var list = listBoxes.Single(element => (string?)element.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml")) == "SpeciesList");
        var grid = listBoxes.Single(element => (string?)element.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml")) == "SpeciesGrid");
        var gridPanel = grid.Descendants().Single(element => element.Name.LocalName == "ItemsPanelTemplate").Elements().Single();

        // Assert
        Assert.Equal((string?)list.Attribute("ItemsSource"), (string?)grid.Attribute("ItemsSource"));
        Assert.Equal((string?)list.Attribute("SelectedItem"), (string?)grid.Attribute("SelectedItem"));
        Assert.Equal("{Binding ShowsSpeciesList}", (string?)list.Attribute("IsVisible"));
        Assert.Equal("{Binding ShowsSpeciesGrid}", (string?)grid.Attribute("IsVisible"));
        Assert.Equal(nameof(VirtualizingTileGrid), gridPanel.Name.LocalName);
    }

    /// <summary>
    /// Verifies that the columns share the width and are never fewer than one.
    /// </summary>
    /// <param name="width">The available width.</param>
    /// <param name="expected">The expected number of columns.</param>
    [Theory]
    [InlineData(100, 1)]
    [InlineData(305, 1)]
    [InlineData(306, 2)]
    [InlineData(470, 3)]
    public void Columns_fit_the_width(double width, int expected)
    {
        // Arrange
        const double minItemWidth = 148;
        const double spacing = 10;

        // Act
        var columns = VirtualizingTileGrid.GetColumnCount(width, minItemWidth, spacing);

        // Assert
        Assert.Equal(expected, columns);
    }

    /// <summary>
    /// Verifies that the arrow keys move through the grid in four directions: in a grid of 3 columns and 8 tiles, Left
    /// and Right move to the previous and next tile across rows, Up and Down move by a row, and Down from above the gap
    /// in the short last row moves to the last tile.
    /// </summary>
    /// <param name="direction">The direction of the key.</param>
    /// <param name="fromIndex">The index of the focused tile.</param>
    /// <param name="expected">The expected index, or -1 when the key moves past the grid.</param>
    [Theory]
    [InlineData(NavigationDirection.Right, 0, 1)]
    [InlineData(NavigationDirection.Right, 2, 3)]
    [InlineData(NavigationDirection.Right, 7, -1)]
    [InlineData(NavigationDirection.Left, 3, 2)]
    [InlineData(NavigationDirection.Left, 0, -1)]
    [InlineData(NavigationDirection.Down, 1, 4)]
    [InlineData(NavigationDirection.Down, 5, 7)]
    [InlineData(NavigationDirection.Down, 6, -1)]
    [InlineData(NavigationDirection.Up, 4, 1)]
    [InlineData(NavigationDirection.Up, 2, -1)]
    [InlineData(NavigationDirection.First, 5, 0)]
    [InlineData(NavigationDirection.Last, 1, 7)]
    [InlineData(NavigationDirection.PageDown, 1, 7)]
    [InlineData(NavigationDirection.PageUp, 7, 1)]
    [InlineData(NavigationDirection.Down, -1, 0)]
    public void Arrow_keys_move_in_four_directions(NavigationDirection direction, int fromIndex, int expected)
    {
        // Arrange
        const int count = 8;
        const int columns = 3;
        const int rowsPerPage = 2;

        // Act
        var target = VirtualizingTileGrid.GetTargetIndex(direction, fromIndex, count, columns, rowsPerPage);

        // Assert
        Assert.Equal(expected, target);
    }
}

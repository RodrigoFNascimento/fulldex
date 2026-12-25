using Avalonia;
using FullDex.Application;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies which interface size a window shows, and that the choice is remembered.
/// </summary>
public sealed class InterfaceSizeTests
{
    /// <summary>
    /// Verifies that the window shows the largest size, up to the chosen one, that leaves the layout its least size.
    /// </summary>
    /// <param name="chosen">The size the player chose.</param>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="expected">The size the window shows.</param>
    [Theory]
    [InlineData(InterfaceSize.Normal, 1920, 1080, InterfaceSize.Normal)]
    [InlineData(InterfaceSize.Large, 950, 650, InterfaceSize.Large)]
    [InlineData(InterfaceSize.Large, 949, 650, InterfaceSize.Normal)]
    [InlineData(InterfaceSize.Large, 950, 649, InterfaceSize.Normal)]
    [InlineData(InterfaceSize.ExtraLarge, 1140, 780, InterfaceSize.ExtraLarge)]
    [InlineData(InterfaceSize.ExtraLarge, 1139, 780, InterfaceSize.Large)]
    [InlineData(InterfaceSize.ExtraLarge, 760, 520, InterfaceSize.Normal)]
    public void Window_shows_the_largest_interface_size_that_fits(
        InterfaceSize chosen,
        double width,
        double height,
        InterfaceSize expected)
    {
        // Arrange
        var window = new Size(width, height);

        // Act
        var shown = InterfaceScale.Fit(chosen, window);

        // Assert
        Assert.Equal(expected, shown);
    }

    /// <summary>
    /// Verifies that the interface has its normal size when no size is saved.
    /// </summary>
    [Fact]
    public void Normal_size_is_chosen_when_no_size_is_saved()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();

        // Act
        var viewModel = new MainWindowViewModel(nameProvider);

        // Assert
        Assert.Equal(InterfaceSize.Normal, viewModel.InterfaceSize);
        Assert.Empty(viewModel.InterfaceSizeNote);
    }

    /// <summary>
    /// Verifies that choosing a size saves it with the other options and announces the change.
    /// </summary>
    [Fact]
    public void Choosing_a_size_saves_it()
    {
        // Arrange
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: true, Theme: AppTheme.Dark));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), preferencesStore: preferencesStore);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        // Act
        viewModel.SelectedInterfaceSize = viewModel.InterfaceSizes[1];

        // Assert
        Assert.Contains(nameof(MainWindowViewModel.InterfaceSize), changed);
        preferencesStore.Received(1).Save(
            new UserPreferences(ShowUnseenSpecies: true, Theme: AppTheme.Dark, InterfaceSize: InterfaceSize.Large));
    }

    /// <summary>
    /// Verifies that changing another option keeps the saved size.
    /// </summary>
    [Fact]
    public void Saved_size_is_kept_when_another_option_changes()
    {
        // Arrange
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, InterfaceSize: InterfaceSize.ExtraLarge));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), preferencesStore: preferencesStore);

        // Act
        viewModel.ShowUnseenSpecies = true;

        // Assert
        preferencesStore.Received(1).Save(
            new UserPreferences(ShowUnseenSpecies: true, InterfaceSize: InterfaceSize.ExtraLarge));
    }

    /// <summary>
    /// Verifies that a note names both sizes while the window shows less than the chosen one.
    /// </summary>
    [Fact]
    public void Note_names_the_shown_and_chosen_sizes_when_the_window_is_too_small()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());
        viewModel.SelectedInterfaceSize = viewModel.InterfaceSizes[2];

        // Act
        viewModel.ShownInterfaceSize = InterfaceSize.Large;

        // Assert
        Assert.Contains(viewModel.InterfaceSizes[1].Label, viewModel.InterfaceSizeNote);
        Assert.Contains(viewModel.InterfaceSizes[2].Label, viewModel.InterfaceSizeNote);
    }
}

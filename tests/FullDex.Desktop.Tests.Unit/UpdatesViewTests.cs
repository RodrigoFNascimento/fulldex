using System.Xml.Linq;
using FullDex.Application;
using FullDex.Desktop.Resources;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the update options in the settings menu and the note that offers a newer version.
/// </summary>
public sealed class UpdatesViewTests
{
    private static readonly AppUpdate Installable = new("0.2.0", new Uri("https://example.test/v0.2.0"), CanInstall: true);

    /// <summary>
    /// Verifies that the startup check offers a newer version.
    /// </summary>
    [Fact]
    public async Task Startup_check_offers_a_newer_version()
    {
        // Arrange
        var updates = new UpdatesViewModel(CreateUpdater(Installable), UserPreferences.Default, () => { });

        // Act
        await updates.CheckAtStartupAsync();

        // Assert
        Assert.True(updates.ShowsNote);
        Assert.Equal(UiText.UpdateAndRestart, updates.ActionText);
        Assert.Equal(string.Format(UiText.UpdateAvailableFormat, "0.2.0"), updates.StatusText);
        Assert.False(updates.IsBusy);
    }

    /// <summary>
    /// Verifies that nothing is requested at startup when the option is off, or in a development build.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task Startup_check_is_left_out_when_turned_off_or_in_a_development_build(bool checkOnStartup, bool isDevelopmentBuild)
    {
        // Arrange
        var updater = CreateUpdater(Installable);
        updater.IsDevelopmentBuild.Returns(isDevelopmentBuild);
        var preferences = UserPreferences.Default with { CheckForUpdatesOnStartup = checkOnStartup };
        var updates = new UpdatesViewModel(updater, preferences, () => { });

        // Act
        await updates.CheckAtStartupAsync();

        // Assert
        await updater.DidNotReceive().FindUpdateAsync(Arg.Any<CancellationToken>());
        Assert.False(updates.ShowsNote);
    }

    /// <summary>
    /// Verifies that only a check the player asked for reports that it failed.
    /// </summary>
    [Fact]
    public async Task Only_a_requested_check_reports_a_failure()
    {
        // Arrange
        var updater = CreateUpdater(null);
        updater.FindUpdateAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new AppUpdateException("Offline."));
        var updates = new UpdatesViewModel(updater, UserPreferences.Default, () => { });

        // Act
        await updates.CheckAtStartupAsync();
        var afterStartup = updates.StatusText;
        await updates.CheckAsync();

        // Assert
        Assert.Equal(string.Format(UiText.CurrentVersionFormat, "0.1.0"), afterStartup);
        Assert.Equal(UiText.UpdateCheckFailed, updates.StatusText);
        Assert.False(updates.IsBusy);
    }

    /// <summary>
    /// Verifies that a skipped version shows no note but stays in the settings menu, and that a later one shows again.
    /// </summary>
    [Fact]
    public async Task Skipped_version_shows_no_note_until_a_newer_one()
    {
        // Arrange
        var updater = CreateUpdater(Installable);
        var saves = 0;
        var updates = new UpdatesViewModel(updater, UserPreferences.Default, () => saves++);
        await updates.CheckAsync();

        // Act
        updates.Skip();
        var showsSkipped = updates.ShowsNote;
        var actionAfterSkip = updates.ActionText;
        updater.FindUpdateAsync(Arg.Any<CancellationToken>()).Returns(Installable with { Version = "0.3.0" });
        await updates.CheckAsync();

        // Assert
        Assert.False(showsSkipped);
        Assert.Equal(UiText.UpdateAndRestart, actionAfterSkip);
        Assert.Equal("0.2.0", updates.SkippedVersion);
        Assert.Equal(1, saves);
        Assert.True(updates.ShowsNote);
    }

    /// <summary>
    /// Verifies that a copy that can't replace itself offers the download page and never installs.
    /// </summary>
    [Fact]
    public async Task Copy_that_cannot_install_offers_the_download_page()
    {
        // Arrange
        var updater = CreateUpdater(Installable with { CanInstall = false });
        var updates = new UpdatesViewModel(updater, UserPreferences.Default, () => { });
        await updates.CheckAsync();

        // Act
        await updates.InstallAsync();

        // Assert
        Assert.Equal(UiText.OpenDownloadPage, updates.ActionText);
        await updater.DidNotReceive().InstallAndRestartAsync(Arg.Any<AppUpdate>(), Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Verifies that the release notes are those of the running version until a newer one is found.
    /// </summary>
    [Fact]
    public async Task Release_notes_follow_the_version_on_offer()
    {
        // Arrange
        var currentPage = new Uri("https://example.test/v0.1.0");
        var updater = CreateUpdater(Installable);
        updater.CurrentReleasePage.Returns(currentPage);
        var updates = new UpdatesViewModel(updater, UserPreferences.Default, () => { });
        var changed = new List<string?>();
        updates.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        // Act
        var before = (updates.ReleaseNotesPage, updates.ReleaseNotesHint);
        await updates.CheckAsync();

        // Assert
        Assert.Equal((currentPage, string.Format(UiText.WhatsNewHintFormat, "0.1.0")), before);
        Assert.Equal(Installable.ReleasePage, updates.ReleaseNotesPage);
        Assert.Equal(string.Format(UiText.WhatsNewHintFormat, "0.2.0"), updates.ReleaseNotesHint);
        Assert.Contains(nameof(UpdatesViewModel.ReleaseNotesPage), changed);
        Assert.Contains(nameof(UpdatesViewModel.ReleaseNotesHint), changed);
    }

    /// <summary>
    /// Verifies that the release notes have no action of their own when the download page, which has them, is on offer.
    /// </summary>
    [Fact]
    public async Task Release_notes_are_left_out_when_the_download_page_is_offered()
    {
        // Arrange
        var updater = CreateUpdater(Installable with { CanInstall = false });
        updater.CurrentReleasePage.Returns(new Uri("https://example.test/v0.1.0"));
        var updates = new UpdatesViewModel(updater, UserPreferences.Default, () => { });

        // Act
        await updates.CheckAsync();

        // Assert
        Assert.Null(updates.ReleaseNotesPage);
    }

    /// <summary>
    /// Verifies that an update that fails says so and stays on offer.
    /// </summary>
    [Fact]
    public async Task Failed_update_stays_on_offer()
    {
        // Arrange
        var updater = CreateUpdater(Installable);
        updater.InstallAndRestartAsync(Arg.Any<AppUpdate>(), Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new AppUpdateException("No space."));
        var updates = new UpdatesViewModel(updater, UserPreferences.Default, () => { });
        await updates.CheckAsync();

        // Act
        await updates.InstallAsync();

        // Assert
        Assert.Equal(string.Format(UiText.UpdateFailedFormat, "0.2.0"), updates.StatusText);
        Assert.Equal(Installable, updates.Update);
        Assert.False(updates.IsBusy);
    }

    /// <summary>
    /// Verifies that the update options are saved with the other preferences.
    /// </summary>
    [Fact]
    public async Task Update_options_are_saved_with_the_preferences()
    {
        // Arrange
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(UserPreferences.Default);
        var viewModel = new MainWindowViewModel(
            Substitute.For<ISpeciesNameProvider>(),
            preferencesStore: store,
            appUpdater: CreateUpdater(Installable));
        await viewModel.Updates.CheckAsync();

        // Act
        viewModel.Updates.CheckOnStartup = false;
        viewModel.Updates.Skip();

        // Assert
        store.Received().Save(UserPreferences.Default with { CheckForUpdatesOnStartup = false, SkippedVersion = "0.2.0" });
    }

    /// <summary>
    /// Verifies that the release workflow doesn't name the package FullDex. Velopack owns the local application data folder
    /// named after the package, and the FullDex folder there holds the player's settings and save history.
    /// </summary>
    [Fact]
    public void Package_does_not_install_over_the_settings_folder()
    {
        // Arrange
        var workflow = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestAssets", "release.yml"));

        // Act
        var packageId = workflow.Split("--packId ")[1].Split([' ', '\n'])[0];

        // Assert
        Assert.Equal("FullDexApp", packageId);
    }

    /// <summary>
    /// Verifies that the workflow packs with the version of the Velopack tool that matches the library.
    /// </summary>
    [Fact]
    public void Velopack_tool_matches_the_library()
    {
        // Arrange
        var assets = Path.Combine(AppContext.BaseDirectory, "TestAssets");
        var workflow = File.ReadAllText(Path.Combine(assets, "release.yml"));
        var project = XDocument.Load(Path.Combine(assets, "FullDex.Infrastructure.csproj"));

        // Act
        var libraryVersion = (string?)project.Descendants("PackageReference")
            .Single(reference => (string?)reference.Attribute("Include") == "Velopack")
            .Attribute("Version");

        // Assert
        Assert.Contains($"vpk --version {libraryVersion}\n", workflow, StringComparison.Ordinal);
    }

    private static IAppUpdater CreateUpdater(AppUpdate? update)
    {
        var updater = Substitute.For<IAppUpdater>();
        updater.CurrentVersion.Returns("0.1.0");
        updater.FindUpdateAsync(Arg.Any<CancellationToken>()).Returns(update);
        return updater;
    }
}

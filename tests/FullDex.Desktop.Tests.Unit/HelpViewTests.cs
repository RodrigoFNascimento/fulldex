using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the help screen's topics, and when it's shown.
/// </summary>
public sealed class HelpViewTests
{
    /// <summary>Verifies that every topic has a title and texts of its own in each language, and none is a missing key.</summary>
    /// <param name="culture">The language.</param>
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Every_topic_has_texts_in_the_language_of_the_app(string culture)
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

        // Act
        var topics = HelpTopic.CreateAll();
        CultureInfo.CurrentUICulture = originalCulture;

        // Assert
        Assert.Equal(Enum.GetValues<HelpTopicId>(), topics.Select(topic => topic.Id));
        Assert.All(topics, topic => Assert.NotEmpty(topic.Entries));
        // A missing text shows its key, which is one word. Every explanation is a sentence.
        Assert.All(topics.SelectMany(topic => topic.Entries), entry => Assert.Contains(' ', entry.Text));
        Assert.All(topics, topic => Assert.Contains(' ', topic.Title));
    }

    /// <summary>Verifies that the help opens on the asked topic, and otherwise on the last one that was read.</summary>
    [Fact]
    public void Help_opens_on_the_asked_topic_or_the_last_one_read()
    {
        // Arrange
        var help = new HelpViewModel();

        // Act
        help.Show(HelpTopicId.Planner);
        var asked = help.SelectedTopic?.Id;
        help.IsShown = false;
        help.Show();

        // Assert
        Assert.Equal(HelpTopicId.Planner, asked);
        Assert.Equal(HelpTopicId.Planner, help.SelectedTopic?.Id);
        Assert.True(help.IsShown);
    }

    /// <summary>Verifies that opening a save, or choosing the screen that is behind the help, shows that screen.</summary>
    [Fact]
    public void Opening_a_save_or_choosing_a_screen_closes_the_help()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());
        viewModel.Help.Show();

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(
            SaveFileKind.GameBoyAdvance,
            new PokedexProgress(0, 0, 3, new HashSet<int>(), new HashSet<int>())));
        var afterOpening = viewModel.Help.IsShown;
        viewModel.Help.Show();
        viewModel.ShowsPokedex = true;

        // Assert
        Assert.False(afterOpening);
        Assert.False(viewModel.Help.IsShown);
    }
}

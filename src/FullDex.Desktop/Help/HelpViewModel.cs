using CommunityToolkit.Mvvm.ComponentModel;

namespace FullDex.Desktop;

/// <summary>
/// Exposes the help screen: whether it's shown, its topics, and the chosen one.
/// </summary>
internal sealed class HelpViewModel : ObservableObject
{
    private bool isShown;
    private HelpTopic selectedTopic;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpViewModel"/> class.
    /// </summary>
    public HelpViewModel()
    {
        Topics = HelpTopic.CreateAll();
        selectedTopic = Topics[0];
    }

    /// <summary>
    /// Gets the topics, in the order they're listed.
    /// </summary>
    public IReadOnlyList<HelpTopic> Topics { get; }

    /// <summary>
    /// Gets or sets the topic that is shown. A list without a selection leaves the topic as it is.
    /// </summary>
    public HelpTopic? SelectedTopic
    {
        get => selectedTopic;
        set
        {
            if (value is not null)
            {
                SetProperty(ref selectedTopic, value);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the help screen covers the other screens.
    /// </summary>
    public bool IsShown
    {
        get => isShown;
        set => SetProperty(ref isShown, value);
    }

    /// <summary>
    /// Shows the help screen.
    /// </summary>
    /// <param name="topic">The topic to show, or <see langword="null"/> for the last one that was read.</param>
    public void Show(HelpTopicId? topic = null)
    {
        if (topic is { } id)
        {
            SelectedTopic = Topics.Single(candidate => candidate.Id == id);
        }

        IsShown = true;
    }
}

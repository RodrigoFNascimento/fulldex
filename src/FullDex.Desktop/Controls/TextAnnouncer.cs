using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;

namespace FullDex.Desktop;

/// <summary>
/// Announces a text to screen readers each time it changes while it's on screen, such as an error banner or a note.
/// </summary>
/// <remarks>
/// The text waits until it's visible and its window is active, because screen readers ignore other windows. See
/// <see cref="ScreenReader"/> for why a live region isn't enough on Windows.
/// </remarks>
internal sealed class TextAnnouncer
{
    /// <summary>
    /// Defines the attached property that says whether, and how urgently, a text is announced. Use it instead of
    /// <see cref="AutomationProperties.LiveSettingProperty"/>, which it sets where a live region works.
    /// </summary>
    public static readonly AttachedProperty<AutomationLiveSetting> AnnouncesProperty =
        AvaloniaProperty.RegisterAttached<TextAnnouncer, TextBlock, AutomationLiveSetting>("Announces");

    private static readonly AttachedProperty<TextAnnouncer?> AnnouncerProperty =
        AvaloniaProperty.RegisterAttached<TextAnnouncer, TextBlock, TextAnnouncer?>("Announcer");

    // The settings menu and the banner show the same update text, which is announced once.
    private static readonly TimeSpan RepeatTime = TimeSpan.FromSeconds(1);

    private static string? lastMessage;
    private static long lastTime;
    private static WeakReference<TextBlock>? lastOwner;

    private readonly TextBlock owner;
    private string? announced;
    private string? pending;

    static TextAnnouncer() => AnnouncesProperty.Changed.AddClassHandler<TextBlock>((text, _) => OnAnnouncesChanged(text));

    private TextAnnouncer(TextBlock owner)
    {
        this.owner = owner;
        owner.PropertyChanged += (_, args) =>
        {
            if (args.Property == TextBlock.TextProperty)
            {
                // The same text is news again after another one, such as the result of a second update check.
                announced = null;
                Schedule();
            }
            else if (args.Property == Visual.BoundsProperty)
            {
                // A text that was set while it was hidden gets its bounds when it appears.
                Schedule();
            }
        };
        owner.Loaded += (_, _) =>
        {
            // Opening a menu moves the focus into it, and what the menu already said isn't news.
            if (TopLevel.GetTopLevel(owner) is PopupRoot)
            {
                announced = owner.Text;
                pending = null;
            }
        };
    }

    /// <summary>
    /// Gets whether, and how urgently, a text is announced.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The setting.</returns>
    public static AutomationLiveSetting GetAnnounces(TextBlock text) => text.GetValue(AnnouncesProperty);

    /// <summary>
    /// Sets whether, and how urgently, a text is announced.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The setting. Turning it off, such as while a text counts a download, keeps an announcement that's due.</param>
    public static void SetAnnounces(TextBlock text, AutomationLiveSetting value) => text.SetValue(AnnouncesProperty, value);

    private static void OnAnnouncesChanged(TextBlock text)
    {
        AutomationProperties.SetLiveSetting(text, OperatingSystem.IsWindows() ? AutomationLiveSetting.Off : GetAnnounces(text));
        if (text.GetValue(AnnouncerProperty) is not { } announcer)
        {
            announcer = new TextAnnouncer(text);
            text.SetValue(AnnouncerProperty, announcer);
        }

        announcer.Schedule();
    }

    private void Schedule()
    {
        if (string.IsNullOrEmpty(owner.Text))
        {
            pending = null;
            return;
        }

        if (GetAnnounces(owner) == AutomationLiveSetting.Off || owner.Text == announced)
        {
            return;
        }

        var isScheduled = pending is not null;
        pending = owner.Text;
        if (!isScheduled)
        {
            DispatcherTimer.RunOnce(AnnouncePending, ScreenReader.Delay);
        }
    }

    private void AnnouncePending()
    {
        var message = pending;
        pending = null;
        if (message is null || !owner.IsEffectivelyVisible || GetWindow() is not { } window)
        {
            return;
        }

        if (!window.IsActive)
        {
            window.Activated += OnActivated;
            return;
        }

        announced = message;
        var now = Environment.TickCount64;
        if (message == lastMessage
            && now - lastTime < RepeatTime.TotalMilliseconds
            && !(lastOwner?.TryGetTarget(out var last) == true && last == owner))
        {
            return;
        }

        (lastMessage, lastTime, lastOwner) = (message, now, new WeakReference<TextBlock>(owner));
        ScreenReader.Announce(
            window,
            message,
            isUrgent: GetAnnounces(owner) == AutomationLiveSetting.Assertive,
            source: owner);

        void OnActivated(object? sender, EventArgs e)
        {
            window.Activated -= OnActivated;
            Schedule();
        }
    }

    // A menu is a window of its own that never becomes active, so its texts belong to the window that opened it.
    private Window? GetWindow()
    {
        var topLevel = TopLevel.GetTopLevel(owner);
        while (topLevel is PopupRoot popup)
        {
            topLevel = popup.ParentTopLevel;
        }

        return topLevel as Window;
    }
}

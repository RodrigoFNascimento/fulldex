using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.VisualTree;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Scrolls content that takes focus as a whole, and gives assistive technologies all of its text, because the texts inside
/// it can't take focus.
/// </summary>
public sealed class ReadablePane : ScrollViewer
{
    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(ScrollViewer);

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new ReadablePanePeer(this);

    private sealed class ReadablePanePeer(ReadablePane owner) : ScrollViewerAutomationPeer(owner)
    {
        protected override string? GetNameCore()
        {
            var texts = new List<string>();
            Add(texts, base.GetNameCore());
            if (Owner is ReadablePane { Content: Visual content })
            {
                Read(content, texts);
            }

            return string.Join(SpokenText.SentenceSeparator, texts);
        }

        // A named part is read by its name instead of its texts. The name of a list only repeats the heading above it.
        private static void Read(Visual visual, List<string> texts)
        {
            if (!visual.IsVisible)
            {
                return;
            }

            if (visual is Control control and not ItemsControl && AutomationProperties.GetName(control) is { Length: > 0 } name)
            {
                Add(texts, name);
                return;
            }

            if (visual is TextBlock block)
            {
                Add(texts, block.Text);
                return;
            }

            foreach (var child in visual.GetVisualChildren())
            {
                Read(child, texts);
            }
        }

        // Each text ends as a sentence, so that a screen reader pauses after it.
        private static void Add(List<string> texts, string? text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                text = text.Trim();
                texts.Add(text[^1] is '.' or '?' or '!' or ':' or '…' ? text : text + ".");
            }
        }
    }
}

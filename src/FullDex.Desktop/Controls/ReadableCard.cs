using Avalonia.Automation.Peers;
using Avalonia.Controls;

namespace FullDex.Desktop;

/// <summary>
/// Draws a card that takes focus as a whole, so that assistive technologies read its automation name, which a plain
/// <see cref="Border"/> doesn't expose.
/// </summary>
public sealed class ReadableCard : Border
{
    static ReadableCard() => FocusableProperty.OverrideDefaultValue<ReadableCard>(true);

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(Border);

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new ReadableCardPeer(this);

    private sealed class ReadableCardPeer(ReadableCard owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

        protected override bool IsContentElementCore() => true;

        protected override bool IsControlElementCore() => true;
    }
}

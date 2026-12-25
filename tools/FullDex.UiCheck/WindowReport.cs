using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace FullDex.UiCheck;

/// <summary>
/// Names what can be wrong with a part of a window.
/// </summary>
internal enum WindowProblemKind
{
    /// <summary>
    /// A control or text is partly hidden, and the user can't scroll to the rest.
    /// </summary>
    CutOff,

    /// <summary>
    /// A text ends with an ellipsis, because it has too little room.
    /// </summary>
    TextShortened,

    /// <summary>
    /// A control has no name for a screen reader.
    /// </summary>
    NoAccessibleName
}

/// <summary>
/// Describes a problem with a part of a window.
/// </summary>
/// <param name="Kind">What is wrong.</param>
/// <param name="Description">The control or text, and where it is.</param>
internal sealed record WindowProblem(WindowProblemKind Kind, string Description);

/// <summary>
/// Describes a window as text: its visible controls and texts, where they are, and what is cut off.
/// </summary>
internal static class WindowReport
{
    // Layout rounding moves an edge by less than this.
    private const double Tolerance = 1.5;
    private const int ListedItems = 3;

    /// <summary>
    /// Describes the visible part of a window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="isFull">Whether every visible item of a list is described, rather than the first few and the selected one.</param>
    /// <returns>A line for each control or text, and a line for each problem.</returns>
    public static (IReadOnlyList<string> Lines, IReadOnlyList<WindowProblem> Problems) Create(Window window, bool isFull)
    {
        var lines = new List<string>();
        var problems = new List<WindowProblem>();
        Visit(window, 0);
        return (lines, problems);

        void Visit(Visual visual, int depth)
        {
            if (!visual.IsVisible || visual is ScrollBar)
            {
                return;
            }

            if (visual is Control control && GetVisibleArea(control, window) is { Width: > 0, Height: > 0 })
            {
                CheckText(control);
                if (IsInteractive(control))
                {
                    lines.Add(new string(' ', depth * 2) + Describe(control));
                    CheckArea(control);
                    if (GetLabel(control).Length == 0)
                    {
                        problems.Add(new WindowProblem(WindowProblemKind.NoAccessibleName, Describe(control)));
                    }

                    depth++;
                }
                else if (control is TextBlock { Text.Length: > 0 } text && !IsInsideItem(text))
                {
                    lines.Add($"{new string(' ', depth * 2)}Text \"{Shorten(text.Text)}\" {Format(GetArea(text, window))}");
                }
            }

            var items = 0;
            foreach (var child in visual.GetVisualChildren())
            {
                if (!isFull && child is ListBoxItem { IsSelected: false, IsFocused: false } && ++items > ListedItems)
                {
                    // An item left out of the report can still have a problem.
                    if (GetVisibleArea((Control)child, window) is { Width: > 0, Height: > 0 })
                    {
                        CheckArea((Control)child);
                    }

                    foreach (var part in child.GetVisualDescendants().OfType<Control>().Where(part => part.IsEffectivelyVisible))
                    {
                        CheckText(part);
                    }

                    continue;
                }

                Visit(child, depth);
            }

            if (items > ListedItems)
            {
                lines.Add($"{new string(' ', depth * 2)}... {items - ListedItems} more items (--full lists them)");
            }
        }

        void CheckText(Control control)
        {
            if (control is not TextBlock { Text.Length: > 0 } text || GetVisibleArea(text, window) is not { Width: > 0, Height: > 0 })
            {
                return;
            }

            var layout = text.TextLayout;
            var room = text.Bounds.Size.Deflate(text.Padding);
            if (layout.TextLines.Any(line => line.HasCollapsed))
            {
                problems.Add(new WindowProblem(WindowProblemKind.TextShortened, $"\"{Shorten(text.Text)}\" {Format(GetArea(text, window))}"));
            }
            else if (layout.Width > room.Width + Tolerance || layout.Height > room.Height + Tolerance)
            {
                problems.Add(new WindowProblem(WindowProblemKind.CutOff, FormattableString.Invariant(
                    $"text \"{Shorten(text.Text)}\" needs {layout.Width:0}x{layout.Height:0}, has {room.Width:0}x{room.Height:0} {Format(GetArea(text, window))}")));
            }
            else if (!IsInsideItem(text))
            {
                CheckArea(text);
            }
        }

        void CheckArea(Control control)
        {
            if (GetCutOff(control, window) is { } container)
            {
                problems.Add(new WindowProblem(WindowProblemKind.CutOff, $"{Describe(control)} by {container}"));
            }
        }
    }

    /// <summary>
    /// Describes a control in one line.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <returns>Its type, name, label, area in the window, and state.</returns>
    public static string Describe(Control control)
    {
        var name = string.IsNullOrEmpty(control.Name) ? string.Empty : $"#{control.Name}";
        var area = TopLevel.GetTopLevel(control) is { } window ? " " + Format(GetArea(control, window)) : string.Empty;
        var states = new (string Name, bool Applies)[]
        {
            ("focused", control.IsFocused),
            ("focus-ring", control.IsFocused && control.Classes.Contains(":focus-visible")),
            ("selected", control is ListBoxItem { IsSelected: true }),
            ("checked", control is ToggleButton { IsChecked: true }),
            ("open", control is ComboBox { IsDropDownOpen: true }),
            ("disabled", !control.IsEffectivelyEnabled)
        };
        var state = string.Concat(states.Where(state => state.Applies).Select(state => $" [{state.Name}]"));
        var value = control is TextBox { Text.Length: > 0 } box ? $" text=\"{Shorten(box.Text)}\"" : string.Empty;
        return $"{control.GetType().Name}{name} \"{Shorten(GetLabel(control))}\"{value}{area}{state}";
    }

    /// <summary>
    /// Gets the name a user knows a control by.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <returns>The accessible name, or the texts in the control when it has none.</returns>
    public static string GetLabel(Control control)
    {
        if (AutomationProperties.GetName(control) is { Length: > 0 } name)
        {
            return name;
        }

        if (control is TextBlock block)
        {
            return block.Text ?? string.Empty;
        }

        // The texts of a list, a scrolled area, or a text box are content, not its name.
        return control is ListBox or ScrollViewer or TextBox
            ? string.Empty
            : string.Join(' ', control.GetVisualDescendants()
                .OfType<Control>()
                .Where(part => part.IsVisible)
                .Select(part => part is TextBlock text ? text.Text : AutomationProperties.GetName(part))
                .Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    /// <summary>
    /// Determines whether the user can act on a control itself, rather than on the control it's a part of.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <returns><see langword="true"/> for a control such as a button or a list item.</returns>
    public static bool IsInteractive(Control control) =>
        control is Button or ListBox or ListBoxItem or TextBox or ComboBox or ComboBoxItem or MenuItem or ScrollViewer { Focusable: true }
        && control.TemplatedParent is not (ScrollBar or TextBox or ComboBox or ListBox or MenuItem);

    /// <summary>
    /// Gets the area of a control in a window, including what is cut off.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <param name="window">The window.</param>
    /// <returns>The area, or an empty one when the control isn't in the window.</returns>
    public static Rect GetArea(Visual control, Visual window) =>
        control.TransformToVisual(window) is { } transform ? new Rect(control.Bounds.Size).TransformToAABB(transform) : default;

    private static bool IsInsideItem(Control control) =>
        control.GetVisualAncestors().OfType<Control>().Any(ancestor => IsInteractive(ancestor) && ancestor is not (ListBox or ScrollViewer));

    private static Rect GetVisibleArea(Control control, Window window) =>
        control.GetVisualAncestors()
            .Where(ancestor => ancestor.ClipToBounds || ancestor == window)
            .Aggregate(GetArea(control, window), (area, ancestor) => area.Intersect(GetArea(ancestor, window)));

    // The user can scroll to what a scrolled area hides, so only a direction that doesn't scroll cuts a control off. Past a
    // scrolled area, only what it shows matters.
    private static string? GetCutOff(Control control, Window window)
    {
        var area = GetArea(control, window);
        foreach (var ancestor in control.GetVisualAncestors().OfType<Control>().Where(ancestor => ancestor.ClipToBounds || ancestor == window))
        {
            var clip = GetArea(ancestor, window);
            var isPastWidth = area.Left < clip.Left - Tolerance || area.Right > clip.Right + Tolerance;
            var isPastHeight = area.Top < clip.Top - Tolerance || area.Bottom > clip.Bottom + Tolerance;
            if (ancestor is ScrollContentPresenter presenter)
            {
                isPastWidth &= !presenter.CanHorizontallyScroll;
                isPastHeight &= !presenter.CanVerticallyScroll;
            }

            if (isPastWidth || isPastHeight)
            {
                return $"{ancestor.GetType().Name}{(string.IsNullOrEmpty(ancestor.Name) ? string.Empty : "#" + ancestor.Name)} {Format(clip)}";
            }

            area = area.Intersect(clip);
        }

        return null;
    }

    private static string Format(Rect area) =>
        string.Create(CultureInfo.InvariantCulture, $"({area.X:0},{area.Y:0} {area.Width:0}x{area.Height:0})");

    private static string Shorten(string? text)
    {
        var line = (text ?? string.Empty).ReplaceLineEndings(" ");
        return line.Length > 80 ? line[..77] + "..." : line;
    }
}

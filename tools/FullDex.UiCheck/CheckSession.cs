using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FullDex.Application;
using FullDex.Desktop;
using FullDex.Infrastructure;

namespace FullDex.UiCheck;

/// <summary>
/// Shows FullDex's window without a screen, and uses it as a user would, with keys and clicks.
/// </summary>
internal sealed class CheckSession : IDisposable
{
    private static readonly TimeSpan SettleLimit = TimeSpan.FromSeconds(20);

    // The window is settled once this many frames in a row are the same.
    private const int SettledFrames = 8;

    private readonly CheckOptions options;
    private readonly MainWindow window;
    private int images;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckSession"/> class, and shows the window on its first screen.
    /// </summary>
    /// <param name="options">What to show.</param>
    public CheckSession(CheckOptions options)
    {
        this.options = options;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = options.Language;
        var saves = Directory.CreateDirectory(Path.Combine(options.Output, "saves")).FullName;
        var found = new List<string>();
        var recent = new List<string>();
        var added = new List<string>();
        switch (options.State)
        {
            case CheckState.Welcome:
                break;
            case CheckState.Saves:
                found.Add(SyntheticSaveParser.Write(saves, options.Game));
                found.Add(SyntheticSaveParser.Write(saves, "Crystal"));
                break;
            case CheckState.AllGames:
                added.Add(SyntheticSaveParser.Write(saves, options.Game));
                added.Add(SyntheticSaveParser.Write(saves, "Crystal"));
                recent.Add(added[0]);
                break;
            default:
                recent.Add(options.SavePath ?? SyntheticSaveParser.Write(saves, options.Game));
                break;
        }

        // The downloads are kept between online checks. An offline check reads an empty folder, so it never depends on them.
        var cache = Path.Combine(options.Output, options.IsOnline ? "pokeapi" : "offline");
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FullDex");
        window = new MainWindow(
            new SaveFileReader(new SyntheticSaveParser()),
            new PkhexSpeciesNameProvider(),
            new PokeApiRegionalPokedexProvider(client, cache),
            new PokeApiSpeciesDetailsProvider(client, cache),
            new MemoryPreferencesStore(new UserPreferences(
                options.ShowsAll,
                options.ShowsAll,
                RecentSaves: recent,
                CollectionSaves: added,
                Theme: options.Theme,
                ShowSpeciesGrid: options.State == CheckState.Grid,
                InterfaceSize: options.InterfaceSize,
                ShowAllMyGames: options.State == CheckState.AllGames)),
            new PkhexSpeciesGameDataProvider(),
            new PokeApiGameTextProvider(client, cache),
            new PokeApiMoveDataProvider(client, cache),
            new PokeApiEncounterChanceProvider(client, cache),
            new MemorySaveHistoryStore(),
            new FixedSaveLocator(found),
            new FixedUpdate(options.UpdateVersion),
            new PokespriteProvider(client, options.IsOnline ? Path.Combine(options.Output, "pokesprite") : cache))
        {
            Width = options.Size.Width,
            Height = options.Size.Height
        };
        ViewModel.SpeciesInfoDownloadDelay = TimeSpan.Zero;
        window.Show();
        ShowState();
    }

    /// <summary>
    /// Gets the window's view model.
    /// </summary>
    public MainWindowViewModel ViewModel => (MainWindowViewModel)window.DataContext!;

    /// <summary>
    /// Gets the control with keyboard focus, or <see langword="null"/>.
    /// </summary>
    public Control? FocusedControl => window.FocusManager?.GetFocusedElement() as Control;

    /// <summary>
    /// Finds what is wrong with the visible part of the window.
    /// </summary>
    /// <returns>The problems.</returns>
    public IReadOnlyList<WindowProblem> FindProblems() => WindowReport.Create(window, isFull: false).Problems;

    /// <summary>
    /// Does one step.
    /// </summary>
    /// <param name="name">The name of the step.</param>
    /// <param name="argument">The text after its colon.</param>
    /// <exception cref="ArgumentException">The step is unknown, or can't be done.</exception>
    public void Do(string name, string argument)
    {
        switch (name)
        {
            case "key":
                Press(argument.Trim());
                break;
            case "type":
                window.KeyTextInput(argument);
                break;
            case "click":
                Click(Find(argument.Trim()));
                break;
            case "hover":
                MoveTo(Find(argument.Trim()));
                break;
            case "size":
                var size = CheckOptions.ParseSize(argument.Trim());
                window.Width = size.Width;
                window.Height = size.Height;
                break;
            case "theme":
                var theme = CheckOptions.ParseName<AppTheme>(argument.Trim());
                ViewModel.SelectedTheme = ViewModel.Themes.Single(option => option.Value == theme);
                break;
            case "interface":
                var interfaceSize = CheckOptions.ParseName<InterfaceSize>(argument.Trim());
                ViewModel.SelectedInterfaceSize = ViewModel.InterfaceSizes.Single(option => option.Value == interfaceSize);
                break;
            case "wait":
                RunTimers(TimeSpan.FromMilliseconds(int.Parse(argument, CultureInfo.InvariantCulture)));
                break;
            case "report":
                PrintReport();
                return;
            case "shot":
                SaveImage(argument.Trim());
                return;
            default:
                throw new ArgumentException($"Unknown step \"{name}\".");
        }

        Settle();
        if (!options.ShowsOnlyProblems)
        {
            Console.WriteLine($"{name}:{argument} -> {DescribeFocus()}");
        }
    }

    /// <summary>
    /// Writes the description of the window, and its problems, to the console, or only the focus and the problems when the
    /// options ask for that.
    /// </summary>
    public void PrintReport()
    {
        var (lines, problems) = WindowReport.Create(window, options.IsFull);
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"== Window {window.ClientSize.Width:0}x{window.ClientSize.Height:0}, {ViewModel.Theme} theme, {ViewModel.ShownInterfaceSize} interface, {DescribeFocus()}"));
        foreach (var line in options.ShowsOnlyProblems ? [] : lines)
        {
            Console.WriteLine(line);
        }

        Console.WriteLine($"== Problems: {problems.Count}");
        foreach (var problem in problems)
        {
            Console.WriteLine($"{problem.Kind}: {problem.Description}");
        }
    }

    /// <summary>
    /// Saves an image of the window and writes its path to the console.
    /// </summary>
    /// <param name="name">The file name without its extension, or an empty string for the next number.</param>
    /// <exception cref="ArgumentException">The name isn't a file name.</exception>
    public void SaveImage(string name)
    {
        images++;
        name = name.Length > 0 ? name : images.ToString(CultureInfo.InvariantCulture);
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException($"\"{name}\" isn't a file name.");
        }

        var path = Path.Combine(options.Output, name + ".png");
        using var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("The window has no frame.");
        frame.Save(path, PngBitmapEncoderOptions.Default);
        Console.WriteLine($"Image: {path}");
    }

    public void Dispose() => window.Close();

    private void ShowState()
    {
        // A save opens in the background, and the welcome screen looks for saves the same way.
        var isReady = options.State switch
        {
            CheckState.Welcome => () => true,
            CheckState.Saves => () => ViewModel.FoundSaves.HasSaves,
            _ => (Func<bool>)(() => ViewModel.HasProgress || ViewModel.HasDiagnostic)
        };
        Settle(isReady);
        switch (options.State)
        {
            case CheckState.Planner:
                Press("Ctrl+2");
                break;
            case CheckState.Collection:
                Press("Ctrl+3");
                break;
        }

        Settle();
    }

    private void Press(string keys)
    {
        // A digit alone is the number of a key code, not the name of a digit key.
        var parts = keys.Split('+');
        if (parts[^1] is [>= '0' and <= '9'])
        {
            parts[^1] = "D" + parts[^1];
        }

        KeyGesture gesture;
        try
        {
            gesture = KeyGesture.Parse(string.Join('+', parts));
        }
        catch (ArgumentException)
        {
            throw new ArgumentException($"\"{keys}\" isn't a key such as Down or Ctrl+Shift+Tab.");
        }

        // The two enumerations give Alt, Control, Shift, and Meta the same values.
        var modifiers = (RawInputModifiers)gesture.KeyModifiers;
        window.KeyPress(gesture.Key, modifiers, PhysicalKey.None, null);
        window.KeyRelease(gesture.Key, modifiers, PhysicalKey.None, null);
    }

    private void Click(Control control)
    {
        if (!control.IsEffectivelyEnabled)
        {
            throw new ArgumentException($"{WindowReport.Describe(control)} is disabled.");
        }

        var point = MoveTo(control);
        window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        // Move the pointer away, so its hover color isn't in the next image.
        window.MouseMove(new Point(0, 0), RawInputModifiers.None);
    }

    // Moves the pointer to the center of a control, and returns that point.
    private Point MoveTo(Control control)
    {
        control.BringIntoView();
        Settle();
        var point = WindowReport.GetArea(control, window).Center;
        if (window.InputHitTest(point) is not Visual hit || (hit != control && !control.IsVisualAncestorOf(hit)))
        {
            throw new ArgumentException($"{WindowReport.Describe(control)} is covered by another control or outside the window.");
        }

        window.MouseMove(point, RawInputModifiers.None);
        return point;
    }

    private Control Find(string target)
    {
        var number = 0;
        var text = target;
        if (target.LastIndexOf('#') is var mark and > 0 && int.TryParse(target[(mark + 1)..], out number))
        {
            text = target[..mark].Trim();
        }

        var controls = window.GetVisualDescendants().OfType<Control>()
            .Where(control => control.IsEffectivelyVisible && WindowReport.IsInteractive(control))
            .ToArray();
        var matches = controls.Where(control => Matches(control.Name) || Matches(WindowReport.GetLabel(control))).ToArray();
        if (matches.Length == 0)
        {
            matches = [.. controls.Where(control => WindowReport.GetLabel(control).Contains(text, StringComparison.OrdinalIgnoreCase))];
        }

        if (number > 0 ? number <= matches.Length : matches.Length == 1)
        {
            return matches[Math.Max(0, number - 1)];
        }

        throw new ArgumentException(matches.Length == 0
            ? $"No visible control is named \"{text}\"."
            : $"\"{target}\" doesn't choose one of {matches.Length} controls. Add its number, such as \"{text}#1\":{Environment.NewLine}"
                + string.Join(Environment.NewLine, matches.Take(10).Select((control, index) => $"  #{index + 1} {WindowReport.Describe(control)}")));

        bool Matches(string? name) => string.Equals(name, text, StringComparison.OrdinalIgnoreCase);
    }

    private string DescribeFocus() =>
        $"focus: {(FocusedControl is { } control ? WindowReport.Describe(control) : "none")}";

    // Runs the window until its background work is done and nothing in it changes anymore.
    // Settling runs jobs and frames, but not timers, which need the dispatcher's own loop.
    private static void RunTimers(TimeSpan time)
    {
        var frame = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => frame.Continue = false, time);
        Dispatcher.UIThread.PushFrame(frame);
    }

    private void Settle(Func<bool>? isReady = null)
    {
        var clock = Stopwatch.StartNew();
        var last = 0;
        for (var same = 0; same < SettledFrames;)
        {
            if (clock.Elapsed > SettleLimit)
            {
                Console.WriteLine($"Warning: the window was still changing after {SettleLimit.TotalSeconds:0} seconds.");
                return;
            }

            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Thread.Sleep(10);
            var current = GetFingerprint();
            same = current == last && IsIdle() && isReady?.Invoke() != false ? same + 1 : 0;
            last = current;
        }
    }

    private bool IsIdle() => new[]
    {
        ViewModel.GameIndexApplied,
        ViewModel.GameIndex,
        ViewModel.PokedexViewChange,
        ViewModel.MovesChange,
        ViewModel.AreaChange,
        ViewModel.SpeciesInfoChange,
        ViewModel.FormsTab.SpritesChange,
        ViewModel.CollectionForms.SpritesChange,
        ViewModel.Collection.SpritesChange,
        ViewModel.Planner.RatesLoaded,
        ViewModel.Planner.MyGamesIndexApplied
    }.All(task => task.IsCompleted);

    private int GetFingerprint()
    {
        var hash = new HashCode();
        foreach (var visual in window.GetVisualDescendants())
        {
            hash.Add(visual.Bounds);
            hash.Add(visual.IsVisible);
            hash.Add((visual as TextBlock)?.Text);
            hash.Add((visual as Image)?.Source);
        }

        return hash.ToHashCode();
    }
}

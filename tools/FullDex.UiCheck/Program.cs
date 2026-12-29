using System.Globalization;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;

namespace FullDex.UiCheck;

/// <summary>
/// Checks FullDex's window without a screen: shows a state, does steps, and describes the result as text and images.
/// </summary>
/// <remarks>
/// It never reads or writes the user's own FullDex data. See the desktop-ui-check skill in
/// <c>.claude/skills/desktop-ui-check</c> for the workflow.
/// </remarks>
internal static class Program
{
    private const string Usage = """
        Usage: dotnet run --project tools/FullDex.UiCheck -- [options]

        Shows the window, does the steps, and prints the visible controls, the problems found, and an image's path.

        Options:
          --state <state>    Welcome, Saves, Pokedex (the default), Grid, Planner, Collection, or AllGames.
          --game <game>      The game of the made-up save, such as FireRed (the default), Crystal, or UltraSun.
          --save <path>      Open a real save instead. The file is only read.
          --size <w>x<h>     The window's size, 1280x800 by default.
          --theme <theme>    Light (the default) or Dark.
          --interface <size> The interface size: Normal (the default), Large, or ExtraLarge. A small window shows less.
          --lang <language>  en (the default) or es.
          --update <version> Offer this newer version of FullDex, such as 1.1.0.
          --all              Show unseen species, and all data of every species.
          --online           Download sprites and PokéAPI data. Without it, every download fails at once.
          --problems         Print only the final focus and the problems, without the steps and the controls. Best for
                             checking several sizes and themes, with a report step for each.
          --full             List every visible item of a list, rather than the first three and the selected one.
          --out <folder>     The folder for the images, FullDex.UiCheck in the temporary folder by default.
          --do "<steps>"     The steps, separated by semicolons.

        Steps:
          key:<keys>         Press a key, such as key:Ctrl+F, key:Down, or key:Shift+Tab.
          type:<text>        Type into the focused control.
          click:<name>       Click the control with this x:Name, accessible name, or text, or the only one that
                             contains it. Add #2 for the second of several.
          hover:<name>       Move the pointer to the control, found as click finds it, to see its hover color.
          size:<w>x<h>       Resize the window.
          theme:<theme>      Change the theme.
          interface:<size>   Change the interface size.
          wait:<ms>          Wait while timers run, such as the one that announces a message.
          report             Print the controls and problems now. The end of the run prints them anyway.
          shot[:<name>]      Save an image now. The end of the run saves final.png anyway.

        Examples:
          dotnet run --project tools/FullDex.UiCheck -- --size 760x520 --do "key:Ctrl+F; type:pika; key:Enter"
          dotnet run --project tools/FullDex.UiCheck -- --problems --do "report; size:760x520; report; theme:Dark"
        """;

    /// <summary>
    /// Runs a check.
    /// </summary>
    /// <param name="args">The options.</param>
    /// <returns>Zero when every step was done, even if the report lists problems, or one otherwise.</returns>
    public static int Main(string[] args)
    {
        if (args is ["--help" or "-h"])
        {
            Console.WriteLine(Usage);
            return 0;
        }

        Console.OutputEncoding = System.Text.Encoding.UTF8;
        try
        {
            var options = CheckOptions.Parse(args);
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = options.Language;
            if (!options.IsOnline)
            {
                NetworkBlock.Start();
            }

            CreateAppBuilder()
                .LogToTextWriter(new BindingErrorWriter(Console.Out), LogEventLevel.Warning, LogArea.Binding)
                .SetupWithoutStarting();
            using var session = new CheckSession(options);
            foreach (var (name, argument) in options.Steps)
            {
                session.Do(name, argument);
            }

            session.PrintReport();
            session.SaveImage("final");
            return 0;
        }
        catch (Exception exception) when (exception is ArgumentException or CultureNotFoundException)
        {
            Console.Error.WriteLine($"{exception.Message}{Environment.NewLine}Run with --help for the options and steps.");
            return 1;
        }
    }

    /// <summary>
    /// Creates the application that shows windows without a screen.
    /// </summary>
    /// <returns>The builder, for the caller to finish and start on the thread that will use the windows.</returns>
    public static AppBuilder CreateAppBuilder() =>
        AppBuilder.Configure<CheckApp>()
            .UseSkia()
            .UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

/// <summary>
/// Gives the window FullDex's styles without <see cref="Desktop.App"/>, which opens the user's own data.
/// </summary>
internal sealed class CheckApp : Avalonia.Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        Styles.Add(new StyleInclude(new Uri("avares://FullDex/")) { Source = new Uri("avares://FullDex/Themes/PokedexTheme.axaml") });
    }
}

/// <summary>
/// Writes Avalonia's binding errors, except those for a value that is empty until a save or species is shown.
/// </summary>
/// <param name="output">The writer for the other errors.</param>
internal sealed class BindingErrorWriter(TextWriter output) : TextWriter
{
    public override System.Text.Encoding Encoding => output.Encoding;

    public override void WriteLine(string? value)
    {
        if (value?.Contains("'Value is null.'", StringComparison.Ordinal) != true)
        {
            output.WriteLine(value);
        }
    }
}

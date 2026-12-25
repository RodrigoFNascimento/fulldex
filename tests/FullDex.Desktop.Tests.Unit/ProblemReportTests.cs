using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies how FullDex reacts to unexpected errors and guides the player to report them.
/// </summary>
public sealed class ProblemReportTests
{
    /// <summary>
    /// Verifies that the address fills in fields that the form has, with their values escaped.
    /// </summary>
    [Fact]
    public void Address_fills_in_the_fields_of_the_form()
    {
        // Arrange
        var form = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestAssets", "bug_report.yml"));

        // Act
        var address = ProblemReport.CreateAddress("1.2.3", "Linux 6 #1 & more");

        // Assert
        Assert.Equal(
            "https://github.com/RodrigoFNascimento/fulldex/issues/new?template=bug_report.yml&version=1.2.3&os=Linux%206%20%231%20%26%20more",
            address.AbsoluteUri);
        Assert.Contains("id: version\n", form);
        Assert.Contains("id: os\n", form);
    }

    /// <summary>
    /// Verifies that errors that keep coming close the app.
    /// </summary>
    [Fact]
    public void Repeated_errors_close_the_app()
    {
        // Arrange
        var policy = new UnexpectedErrorPolicy();
        var now = DateTimeOffset.UnixEpoch;

        // Act
        var results = Enumerable.Range(0, UnexpectedErrorPolicy.MaximumErrors).Select(_ => policy.CanContinue(now)).ToArray();

        // Assert
        Assert.All(results[..^1], Assert.True);
        Assert.False(results[^1]);
    }

    /// <summary>
    /// Verifies that errors far apart never close the app.
    /// </summary>
    [Fact]
    public void Occasional_errors_keep_the_app_open()
    {
        // Arrange
        var policy = new UnexpectedErrorPolicy();
        var start = DateTimeOffset.UnixEpoch;

        // Act
        var results = Enumerable.Range(0, 20).Select(index => policy.CanContinue(start + (index * UnexpectedErrorPolicy.Period))).ToArray();

        // Assert
        Assert.All(results, Assert.True);
    }
}

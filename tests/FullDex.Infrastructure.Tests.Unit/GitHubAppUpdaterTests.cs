using System.Net;
using System.Text;
using FullDex.Application;
using Xunit;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Verifies how a copy that can't replace itself, such as the macOS package, finds newer versions.
/// </summary>
public sealed class GitHubAppUpdaterTests
{
    private static readonly Uri Repository = new("https://github.com/owner/fulldex");

    /// <summary>
    /// Verifies that a newer release is offered as a download from its own page.
    /// </summary>
    [Fact]
    public async Task Newer_release_is_offered_as_a_download()
    {
        // Arrange
        var handler = new StubHandler("""{ "tag_name": "v0.10.0" }""");
        var updater = new GitHubAppUpdater(new HttpClient(handler), Repository, "0.9.0+abc123");

        // Act
        var update = await updater.FindUpdateAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new AppUpdate("0.10.0", new Uri("https://github.com/owner/fulldex/releases/tag/v0.10.0"), CanInstall: false), update);
        Assert.Equal("0.9.0", updater.CurrentVersion);
        Assert.Equal([new Uri("https://api.github.com/repos/owner/fulldex/releases/latest")], handler.RequestedUris);
    }

    /// <summary>
    /// Verifies that the running version and older ones aren't offered.
    /// </summary>
    [Theory]
    [InlineData("0.2.0", "v0.2.0")]
    [InlineData("0.3.0-beta.1", "v0.2.0")]
    public async Task Same_or_older_release_is_not_offered(string current, string latest)
    {
        // Arrange
        var handler = new StubHandler($$"""{ "tag_name": "{{latest}}" }""");
        var updater = new GitHubAppUpdater(new HttpClient(handler), Repository, current);

        // Act
        var update = await updater.FindUpdateAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(update);
    }

    /// <summary>
    /// Verifies that a failed request or an unexpected response is reported as a failed check.
    /// </summary>
    [Theory]
    [InlineData("", HttpStatusCode.Forbidden)]
    [InlineData("not json", HttpStatusCode.OK)]
    [InlineData("{}", HttpStatusCode.OK)]
    [InlineData("""{ "tag_name": null }""", HttpStatusCode.OK)]
    [InlineData("""{ "tag_name": "nightly" }""", HttpStatusCode.OK)]
    public async Task Failed_check_throws_the_update_exception(string body, HttpStatusCode statusCode)
    {
        // Arrange
        var updater = new GitHubAppUpdater(new HttpClient(new StubHandler(body, statusCode)), Repository, "0.1.0");

        // Act
        var exception = await Record.ExceptionAsync(() => updater.FindUpdateAsync(TestContext.Current.CancellationToken));

        // Assert
        Assert.IsType<AppUpdateException>(exception);
    }

    /// <summary>
    /// Verifies that a copy that Velopack didn't install refuses to replace itself.
    /// </summary>
    [Fact]
    public async Task Copy_that_is_not_installed_does_not_install_updates()
    {
        // Arrange
        var updater = new GitHubAppUpdater(new HttpClient(new StubHandler("{}")), Repository, "0.1.0");
        var update = new AppUpdate("0.2.0", Repository, CanInstall: true);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            updater.InstallAndRestartAsync(update, new Progress<int>(), TestContext.Current.CancellationToken));

        // Assert
        Assert.IsType<AppUpdateException>(exception);
    }

    /// <summary>
    /// Verifies that only the version set in the project file counts as a development build.
    /// </summary>
    [Theory]
    [InlineData("0.0.0-dev+abc123", true)]
    [InlineData("0.1.0", false)]
    public void Development_build_is_recognized_by_its_version(string version, bool expected)
    {
        // Arrange
        var updater = new GitHubAppUpdater(new HttpClient(new StubHandler("{}")), Repository, version);

        // Act
        var isDevelopmentBuild = updater.IsDevelopmentBuild;

        // Assert
        Assert.Equal(expected, isDevelopmentBuild);
    }

    /// <summary>
    /// Verifies that a released version links to its own page, and a development build to none.
    /// </summary>
    [Theory]
    [InlineData("0.1.0+abc123", "https://github.com/owner/fulldex/releases/tag/v0.1.0")]
    [InlineData("0.0.0-dev+abc123", null)]
    public void Only_a_released_version_has_a_release_page(string version, string? expected)
    {
        // Arrange
        var updater = new GitHubAppUpdater(new HttpClient(new StubHandler("{}")), Repository, version);

        // Act
        var page = updater.CurrentReleasePage;

        // Assert
        Assert.Equal(expected, page?.AbsoluteUri);
    }

    private sealed class StubHandler(string body, HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        public List<Uri> RequestedUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedUris.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}

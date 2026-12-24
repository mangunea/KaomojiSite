using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace KaomojiSite.Tests;

[Collection("app")]
public class AdminSecurityTests
{
    private const string GitHubAuthorizeUrl = "https://github.com/login/oauth/authorize";
    private readonly TestApp _app;
    public AdminSecurityTests(TestApp app) => _app = app;

    // A client that does NOT follow redirects, so we can inspect them.
    private HttpClient NoRedirectClient() =>
        _app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Fact]
    public async Task Anonymous_visitor_is_sent_to_sign_in()
    {
        var response = await NoRedirectClient().GetAsync("/Admin");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith(GitHubAuthorizeUrl, response.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("Approve")]
    [InlineData("Reject")]
    public async Task Anonymous_visitor_cannot_approve_or_reject(string handler)
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = "1" });

        var response = await NoRedirectClient().PostAsync($"/Admin?handler={handler}", form);

        // Turned away at the sign-in step, before any change could happen.
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith(GitHubAuthorizeUrl, response.Headers.Location!.ToString());
    }
}
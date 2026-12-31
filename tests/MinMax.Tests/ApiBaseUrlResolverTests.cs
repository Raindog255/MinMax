using MinMax.Application;

namespace MinMax.Tests;

public class ApiBaseUrlResolverTests
{
    [Fact]
    public void Keeps_localhost_when_page_is_loopback()
    {
        var result = ApiBaseUrlResolver.Resolve(
            "http://localhost:5080/",
            "http://127.0.0.1:5081/");

        Assert.Equal("http://localhost:5080/", result);
    }

    [Fact]
    public void Rewrites_loopback_api_to_lan_page_host()
    {
        var result = ApiBaseUrlResolver.Resolve(
            "http://localhost:5080/",
            "http://192.168.1.20:5081/");

        Assert.Equal("http://192.168.1.20:5080/", result);
    }

    [Fact]
    public void Rewrites_to_tailscale_host()
    {
        var result = ApiBaseUrlResolver.Resolve(
            "http://127.0.0.1:5080",
            "http://100.64.1.2:5081/");

        Assert.Equal("http://100.64.1.2:5080/", result);
    }

    [Fact]
    public void Leaves_explicit_non_loopback_api_unchanged()
    {
        var result = ApiBaseUrlResolver.Resolve(
            "http://api.home.example:5080/",
            "http://192.168.1.20:5081/");

        Assert.Equal("http://api.home.example:5080/", result);
    }

    [Theory]
    [InlineData("https://minmax.ts.net/")]
    [InlineData("https://minmax.ts.net:8443/")]
    public void Uses_https_for_the_api_when_the_page_is_https(string page)
    {
        var result = ApiBaseUrlResolver.Resolve("http://localhost:5080/", page);

        Assert.Equal("https://minmax.ts.net:5080/", result);
    }
}

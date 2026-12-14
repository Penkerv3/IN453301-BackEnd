using System.Net;
using System.Net.Http.Json;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>3.2: CORS preflight and rate limiting.</summary>
public class SecurityApiTests
{
    private static HttpRequestMessage Preflight(string origin) =>
        new(HttpMethod.Options, "/api/v1/courses/1/registrations")
        {
            Headers =
            {
                { "Origin", origin },
                { "Access-Control-Request-Method", "POST" },
                { "Access-Control-Request-Headers", "content-type" },
            },
        };

    [Fact]
    public async Task Preflight_TuOriginChoPhep_Tra204VaHeaderCors()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var res = await client.SendAsync(Preflight("http://localhost:5173"));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Equal("http://localhost:5173", res.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("POST", res.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task Preflight_TuOriginLa_KhongCoHeaderAllowOrigin()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var res = await client.SendAsync(Preflight("http://evil.example"));

        // Assert
        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task PostRegistration_VuotHanMuc_Tra429ProblemDetails()
    {
        // Arrange: appsettings.json allows 5 writes per window
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        for (var i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 5 });

        // Act
        var sixth = await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 5 });

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.Equal("application/problem+json", sixth.Content.Headers.ContentType?.MediaType);
        var problem = await sixth.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.Equal("429", problem!["status"].ToString());
    }
}

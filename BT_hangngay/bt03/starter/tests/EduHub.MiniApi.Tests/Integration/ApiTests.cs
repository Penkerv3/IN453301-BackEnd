using System.Net;
using System.Net.Http.Json;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>3.2: integration tests through HTTP with ApiFactory (no real PostgreSQL or Redis).</summary>
public class ApiTests
{
    // TODO(bt03-3.2): write tests that create their own ApiFactory (await using var factory = new ApiFactory();)
    //   and an HttpClient (factory.CreateClient()), then check:
    //   1. GET /api/v1/courses twice: the first response has X-Cache: MISS, the second X-Cache: HIT,
    //      and factory.Repository.CoursesQueryCount == 1
    //   2. after a successful POST, the next GET is a MISS again
    //   3. preflight OPTIONS from http://localhost:5173 returns Access-Control-Allow-Origin;
    //      from another origin the header is missing
    //   4. too many POST requests -> 429 with Content-Type application/problem+json
    private static HttpRequestMessage Preflight(string origin)
    {
        return new HttpRequestMessage(HttpMethod.Options, "/api/v1/courses/1/registrations")
        {
            Headers =
            {
                { "Origin", origin },
                { "Access-Control-Request-Method", "POST" },
                { "Access-Control-Request-Headers", "content-type" },
            },
        };
    }

    [Fact]
    public async Task GetCourses_LanHai_TraHIT_VaChiDocDbMotLan()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var first = await client.GetAsync("/api/v1/courses");
        var second = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("MISS", first.Headers.GetValues("X-Cache").Single());
        Assert.Equal("HIT", second.Headers.GetValues("X-Cache").Single());
        Assert.Equal(1, factory.Repository.CoursesQueryCount);
    }

    [Fact]
    public async Task PostRegistration_XoaCache_GetSauDoLaMISS_VaSoDaDangKyTang()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        var before = await client.GetFromJsonAsync<List<CourseDto>>("/api/v1/courses");

        // Act
        var post = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 5 });
        var after = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        Assert.Equal("MISS", after.Headers.GetValues("X-Cache").Single());
        var courses = await after.Content.ReadFromJsonAsync<List<CourseDto>>();
        Assert.Equal(
            before!.Single(c => c.Id == 4).Registered + 1,
            courses!.Single(c => c.Id == 4).Registered
        );
    }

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
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 5 });
        }

        // Act
        var sixth = await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 5 });

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.Equal("application/problem+json", sixth.Content.Headers.ContentType?.MediaType);
        var problem = await sixth.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.Equal("429", problem!["status"].ToString());
    }
}

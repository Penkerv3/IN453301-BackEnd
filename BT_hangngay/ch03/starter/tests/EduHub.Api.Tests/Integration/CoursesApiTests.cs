using System.Net;
using System.Net.Http.Json;
using EduHub.Api.Dtos;
using EduHub.Api.Tests.Support;

namespace EduHub.Api.Tests.Integration;

// ch3c-T4: integration tests. The whole API (routing, validation, controller, service, EF Core) runs in memory
// through WebApplicationFactory (see Support/ApiFactory.cs: PostgreSQL is replaced by the InMemory provider).
// Note: GET /api/courses?search=... uses EF.Functions.ILike, which exists only for PostgreSQL, so do not test it here;
// the Postman collection covers it against the real database.
// The first test is finished as a model. Replace every Assert.Fail("TODO ...") with a real test.
public class CoursesApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public CoursesApiTests(ApiFactory factory)
    {
        factory.SeedAsync().GetAwaiter().GetResult();   // same sample data as Development (courses 1-4, members 1-5)
        _client = factory.CreateClient();
    }

    private static string UniqueTitle(string prefix) => $"{prefix} {Guid.NewGuid():N}";

    [Fact]
    public async Task GetCourse_Existing_Returns200_WithRegisteredCount()
    {
        var response = await _client.GetAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var course = await response.ReadAsync<CourseDetailDto>();
        Assert.Equal("Lập trình Web", course.Title);
        Assert.Equal(3, course.RegisteredCount);   // seed: 3 active registrations
    }

    [Fact]
    public async Task CreateCourse_Valid_Returns201_WithLocationHeader()
    {
        // TODO(ch3c-T4): POST /api/courses with a unique title (UniqueTitle) -> 201 and a Location header ending with /api/courses/{id}.
        var title = UniqueTitle("New course");

        var response = await _client.PostJsonAsync(
            "/api/courses",
            new
            {
                title,
                capacity = 20,
                fee = 100000,
            }
        );

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.ReadAsync<CourseDto>();
        Assert.Equal(title, created.Title);
        Assert.EndsWith($"/api/courses/{created.Id}", response.Headers.Location!.ToString());
    }

    // TODO(ch3c-T4): a [Theory] with [InlineData] bodies that must be rejected (title empty or too short, capacity 0, negative fee)
    //   -> 400, Content-Type application/problem+json, and an "errors" object in the body.
    [Theory]
    [InlineData("", 10, 0)]
    [InlineData("ab", 10, 0)]
    [InlineData("Valid title", 0, 0)]
    [InlineData("Valid title", 10, -1)]
    public async Task CreateCourse_InvalidBody_Returns400_ProblemJson(string title, int capacity, int fee)
    {
        var response = await _client.PostJsonAsync(
            "/api/courses",
            new
            {
                title,
                capacity,
                fee,
            }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Contains("\"errors\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetCourse_Missing_Returns404_ProblemJson()
    {
        // TODO(ch3c-T4): GET /api/courses/999999 -> 404 with application/problem+json.
        var response = await _client.GetAsync("/api/courses/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task CreateCourse_DuplicateTitle_Returns409()
    {
        // TODO(ch3c-T4): POST a course whose title already exists ("Lập trình Web") -> 409.
        var response = await _client.PostJsonAsync(
            "/api/courses",
            new
            {
                title = "Lập trình Web",
                capacity = 10,
                fee = 0,
            }
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task DeleteCourse_WithRegistrations_Returns409()
    {
        // TODO(ch3c-T4): DELETE /api/courses/1 (it has registrations) -> 409.
        var response = await _client.DeleteAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCourse_WithoutRegistrations_Returns204_ThenGetReturns404()
    {
        // TODO(ch3c-T4): create a course, DELETE it -> 204, then GET it -> 404.
        var createResponse = await _client.PostJsonAsync(
            "/api/courses",
            new
            {
                title = UniqueTitle("Temp"),
                capacity = 5,
                fee = 0,
            }
        );
        var created = await createResponse.ReadAsync<CourseDto>();

        var delete = await _client.DeleteAsync($"/api/courses/{created.Id}");
        var get = await _client.GetAsync($"/api/courses/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }
}

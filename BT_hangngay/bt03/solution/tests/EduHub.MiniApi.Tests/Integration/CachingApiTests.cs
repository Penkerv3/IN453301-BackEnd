using System.Net;
using System.Net.Http.Json;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>3.2: X-Cache header and invalidation through real HTTP requests.</summary>
public class CachingApiTests
{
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
        // Arrange: warm the cache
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
        Assert.Equal(before!.Single(c => c.Id == 4).Registered + 1, courses!.Single(c => c.Id == 4).Registered);
    }

    [Fact]
    public async Task PostRegistration_KhoaDaDay_Tra409()
    {
        // Arrange: course 4 has capacity 2
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 1 });
        await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 2 });

        // Act
        var third = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 3 });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
        Assert.Equal("application/problem+json", third.Content.Headers.ContentType?.MediaType);
    }
}

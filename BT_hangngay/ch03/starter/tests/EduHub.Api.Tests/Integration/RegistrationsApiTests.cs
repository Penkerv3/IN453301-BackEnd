using System.Net;
using System.Net.Http.Json;
using EduHub.Api.Dtos;
using EduHub.Api.Tests.Support;

namespace EduHub.Api.Tests.Integration;

// ch3c-T4: integration tests for registrations. Each test creates its own course and members,
// so the tests do not depend on each other or on the order they run in.
public class RegistrationsApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;
    public RegistrationsApiTests(ApiFactory factory) => _client = factory.CreateClient();

    private async Task<int> NewCourseAsync(int capacity)
    {
        var response = await _client.PostJsonAsync("/api/courses",
            new { title = $"Course {Guid.NewGuid():N}", capacity, fee = 0 });
        return (await response.ReadAsync<CourseDto>()).Id;
    }

    private async Task<int> NewMemberAsync()
    {
        var response = await _client.PostJsonAsync("/api/members",
            new { fullName = "Member", email = $"m.{Guid.NewGuid():N}@dthu.edu.vn" });
        return (await response.ReadAsync<MemberDto>()).Id;
    }

    [Fact]
    public async Task Register_Returns201_WithPendingStatus()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();

        var response = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.ReadAsync<RegistrationDto>();
        Assert.Equal(EduHub.Api.Domain.RegistrationStatus.Pending, dto.Status);
    }

    [Fact]
    public async Task Register_Twice_Returns409()
    {
        // TODO(ch3c-T4): register the same member twice in the same course -> the second call is 409.
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();
        await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });

        var second = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_WhenCourseIsFull_Returns409()
    {
        // TODO(ch3c-T4): a course with capacity 1; the second member gets 409.
        var course = await NewCourseAsync(capacity: 1);
        await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = await NewMemberAsync() });

        var response = await _client.PostJsonAsync(
            $"/api/courses/{course}/registrations",
            new { memberId = await NewMemberAsync() }
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_MissingCourseOrMember_Returns404()
    {
        // TODO(ch3c-T4): course 999999 -> 404; member 999999 -> 404.
        var course = await NewCourseAsync(5);

        var noCourse = await _client.PostJsonAsync(
            "/api/courses/999999/registrations",
            new { memberId = await NewMemberAsync() }
        );
        var noMember = await _client.PostJsonAsync(
            $"/api/courses/{course}/registrations",
            new { memberId = 999999 }
        );

        Assert.Equal(HttpStatusCode.NotFound, noCourse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, noMember.StatusCode);
    }

    [Fact]
    public async Task Register_MemberIdZero_Returns400()
    {
        // TODO(ch3c-T4): body { memberId: 0 } -> 400.
        var response = await _client.PostJsonAsync("/api/courses/1/registrations", new { memberId = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_ConfirmThenCancel_Returns200_ThenConfirmAgainReturns409()
    {
        // TODO(ch3c-T4): PATCH /api/registrations/{id} with { status: "confirmed" } -> 200, "cancelled" -> 200, "confirmed" again -> 409.
        //   (_client.PatchAsJsonAsync comes from System.Net.Http.Json.)
        var course = await NewCourseAsync(5);
        var createResponse = await _client.PostJsonAsync(
            $"/api/courses/{course}/registrations",
            new { memberId = await NewMemberAsync() }
        );
        var created = await createResponse.ReadAsync<RegistrationDto>();

        var confirm = await _client.PatchAsJsonAsync($"/api/registrations/{created.Id}", new { status = "confirmed" });
        var cancel = await _client.PatchAsJsonAsync($"/api/registrations/{created.Id}", new { status = "cancelled" });
        var again = await _client.PatchAsJsonAsync($"/api/registrations/{created.Id}", new { status = "confirmed" });

        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task ListByCourse_FiltersByStatus()
    {
        // TODO(ch3c-T4): GET /api/courses/{id}/registrations?status=confirmed returns only confirmed ones.
        var course = await NewCourseAsync(5);
        var createResponse = await _client.PostJsonAsync(
            $"/api/courses/{course}/registrations",
            new { memberId = await NewMemberAsync() }
        );
        var r = await createResponse.ReadAsync<RegistrationDto>();
        await _client.PatchAsJsonAsync($"/api/registrations/{r.Id}", new { status = "confirmed" });

        var confirmedResponse = await _client.GetAsync($"/api/courses/{course}/registrations?status=confirmed");
        var confirmed = await confirmedResponse.ReadAsync<List<RegistrationDto>>();
        var pendingResponse = await _client.GetAsync($"/api/courses/{course}/registrations?status=pending");
        var pending = await pendingResponse.ReadAsync<List<RegistrationDto>>();

        Assert.Single(confirmed);
        Assert.Empty(pending);
    }
}

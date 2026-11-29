// 3.2
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connStr = "Host=localhost;Port=5432;Database=eduhub_db;Username=postgres;Password=123456";

app.MapGet("/api/v1/courses/{courseId:int}/registrations", async (int courseId) =>
{
    await using var conn = new NpgsqlConnection(connStr);
    await conn.OpenAsync();

    const string sql =
    """
        SELECT r.id, r.member_id, m.full_name, r.course_id, c.title, r.status, r.created_at
        FROM registrations r
        JOIN members m ON r.member_id = m.id
        JOIN courses c ON r.course_id = c.id
        WHERE r.course_id = @cId
        ORDER BY r.id ASC;
    """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("cId", courseId);

    var list = new List<RegistrationResponse>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new RegistrationResponse
        (
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetInt32(3),
            reader.GetString(4),
            reader.GetString(5),
            reader.GetDateTime(6)
        ));
    }
    return Results.Ok(list);
});

app.MapPost("/api/v1/courses/{courseId:int}/registrations", async (int courseId, RegisterCourseDto body, HttpContext ctx) =>
{
    await using var conn = new NpgsqlConnection(connStr);
    await conn.OpenAsync();

    const string sql =
    """
        INSERT INTO registrations (member_id, course_id, status)
        VALUES (@mId, @cId, 'pending')
        RETURNING id, member_id, course_id, status, created_at;
    """;

    try
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("mId", body.MemberId);
        cmd.Parameters.AddWithValue("cId", courseId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            var result = new RegistrationResult
            (
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetString(3),
                reader.GetDateTime(4)
            );
            return Results.Created($"/api/v1/registrations/{result.Id}", result);
        }
        return Results.StatusCode(StatusCodes.Status500InternalServerError);
    }

    catch (PostgresException ex) when (ex.SqlState == "23505")
    {
        return Results.Problem
        (
            statusCode: StatusCodes.Status409Conflict,
            title: "Member already registration",
            detail: $"Member {body.MemberId} is already registered for course {courseId}.",
            instance: ctx.Request.Path,
            type: "https://eduhub.dthu.edu.vn/errors/member-already-registration"
        );
    }
});

app.Run();

record RegisterCourseDto(int MemberId);
record RegistrationResult(int Id, int MemberId, int CourseId, string Status, DateTime CreatedAt);
record RegistrationResponse(int Id, int MemberId, string MemberName, int CourseId, string CourseTitle, string Status, DateTime CreatedAt);
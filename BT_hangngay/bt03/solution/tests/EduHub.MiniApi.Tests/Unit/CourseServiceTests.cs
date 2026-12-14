using EduHub.MiniApi.Caching;
using EduHub.MiniApi.Data;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>Cache-aside logic of CourseService with a mocked repository (Moq) and an in-memory cache.</summary>
public class CourseServiceTests
{
    private static readonly List<CourseDto> Courses = [new(1, "Lập trình Web", 40, 3)];

    private static Mock<IEduHubRepository> RepoReturningCourses()
    {
        var repo = new Mock<IEduHubRepository>();
        repo.Setup(r => r.GetCoursesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Courses);
        return repo;
    }

    private static MemoryDistributedCache NewCache() =>
        new(Options.Create(new MemoryDistributedCacheOptions()));

    [Fact]
    public async Task GetCourses_LanHai_LayTuCache_KhongGoiDb()
    {
        // Arrange
        var repo = RepoReturningCourses();
        var service = new CourseService(repo.Object, NewCache(), NullLogger<CourseService>.Instance);

        // Act
        var first = await service.GetCoursesAsync();
        var second = await service.GetCoursesAsync();

        // Assert
        Assert.False(first.FromCache);
        Assert.True(second.FromCache);
        Assert.Equal(Courses, second.Courses);
        repo.Verify(r => r.GetCoursesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Invalidate_LanDocSau_LaMiss()
    {
        // Arrange
        var repo = RepoReturningCourses();
        var service = new CourseService(repo.Object, NewCache(), NullLogger<CourseService>.Instance);
        await service.GetCoursesAsync();

        // Act
        await service.InvalidateAsync();
        var afterInvalidate = await service.GetCoursesAsync();

        // Assert
        Assert.False(afterInvalidate.FromCache);
        repo.Verify(r => r.GetCoursesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetCourses_RedisLoi_VanDocDb()
    {
        // Arrange: every cache call throws, as when the Redis container is stopped
        var repo = RepoReturningCourses();
        var cache = new Mock<IDistributedCache>();
        cache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new TimeoutException("Redis is down"));
        cache.Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(),
                 It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new TimeoutException("Redis is down"));
        var service = new CourseService(repo.Object, cache.Object, NullLogger<CourseService>.Instance);

        // Act
        var result = await service.GetCoursesAsync();

        // Assert
        Assert.False(result.FromCache);
        Assert.Equal(Courses, result.Courses);
    }
}

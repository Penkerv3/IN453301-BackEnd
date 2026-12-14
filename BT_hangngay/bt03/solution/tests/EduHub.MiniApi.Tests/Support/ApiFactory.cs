using EduHub.MiniApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EduHub.MiniApi.Tests.Support;

/// <summary>
/// Runs the real API (routing, CORS, rate limiter, endpoints) in memory.
/// PostgreSQL is replaced by FakeEduHubRepository and Redis by an in-memory IDistributedCache,
/// so the tests need neither Docker nor a database.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public FakeEduHubRepository Repository { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEduHubRepository>();
            services.AddSingleton<IEduHubRepository>(Repository);

            services.RemoveAll<IDistributedCache>();     // drop the Redis registration
            services.AddDistributedMemoryCache();        // same interface, kept in RAM
        });
    }
}

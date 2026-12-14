using EduHub.MiniApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EduHub.MiniApi.Tests.Support;

/// <summary>
/// Runs the real API in memory for integration tests (slide "Integration test với WebApplicationFactory").
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public FakeEduHubRepository Repository { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(
            services =>
            {
                // TODO(bt03-3.2): so the tests need neither PostgreSQL nor Redis:
                //   - replace IEduHubRepository with Repository (services.RemoveAll<...>(), then AddSingleton)
                //   - replace IDistributedCache with an in-memory one (RemoveAll, then AddDistributedMemoryCache)
                services.RemoveAll<IEduHubRepository>();
                services.AddSingleton<IEduHubRepository>(Repository);

                services.RemoveAll<IDistributedCache>();
                services.AddDistributedMemoryCache();
            }
        );
    }
}

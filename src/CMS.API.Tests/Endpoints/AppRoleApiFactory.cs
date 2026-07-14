using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>
/// Hosts the real API pipeline (routing, model binding, JSON, status codes) with the
/// data layer swapped for a mock, so endpoint tests need no SQL Server.
/// </summary>
public class AppRoleApiFactory : WebApplicationFactory<Program>
{
    public Mock<IAppRoleRepository> AppRoles { get; } = new();
    public Mock<ILookupRepository> Lookups { get; } = new();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IAppRoleRepository>();
            services.RemoveAll<ILookupRepository>();
            services.AddScoped(_ => AppRoles.Object);
            services.AddScoped(_ => Lookups.Object);
        });

        return base.CreateHost(builder);
    }
}

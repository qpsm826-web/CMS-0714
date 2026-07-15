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
    public Mock<IAppUserRepository> AppUsers { get; } = new();
    public Mock<IPublishStatusRepository> PublishStatuses { get; } = new();
    public Mock<IPartnerRepository> Partners { get; } = new();
    public Mock<ICourseGroupRepository> CourseGroups { get; } = new();
    public Mock<ICourseRepository> Courses { get; } = new();
    public Mock<ILookupRepository> Lookups { get; } = new();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IAppRoleRepository>();
            services.RemoveAll<IAppUserRepository>();
            services.RemoveAll<IPublishStatusRepository>();
            services.RemoveAll<IPartnerRepository>();
            services.RemoveAll<ICourseGroupRepository>();
            services.RemoveAll<ICourseRepository>();
            services.RemoveAll<ILookupRepository>();
            services.AddScoped(_ => AppRoles.Object);
            services.AddScoped(_ => AppUsers.Object);
            services.AddScoped(_ => PublishStatuses.Object);
            services.AddScoped(_ => Partners.Object);
            services.AddScoped(_ => CourseGroups.Object);
            services.AddScoped(_ => Courses.Object);
            services.AddScoped(_ => Lookups.Object);
        });

        return base.CreateHost(builder);
    }
}

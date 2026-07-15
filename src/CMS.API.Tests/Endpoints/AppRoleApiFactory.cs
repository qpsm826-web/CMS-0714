using CMS.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>
/// Hosts the real API pipeline (routing, model binding, JSON, status codes) with the
/// data layer swapped for a mock, so endpoint tests need no SQL Server.
///
/// The global "require authenticated user" fallback policy is switched off here so the CRUD
/// endpoint tests can exercise routes/verbs/status codes without minting a token per request —
/// the authentication wiring itself is covered by <see cref="AuthorizationEndpointTests"/>.
/// </summary>
public class AppRoleApiFactory : WebApplicationFactory<Program>
{
    public Mock<IAuthRepository> Auth { get; } = new();
    public Mock<IAppRoleRepository> AppRoles { get; } = new();
    public Mock<IAppUserRepository> AppUsers { get; } = new();
    public Mock<IPublishStatusRepository> PublishStatuses { get; } = new();
    public Mock<IPartnerRepository> Partners { get; } = new();
    public Mock<ICourseGroupRepository> CourseGroups { get; } = new();
    public Mock<ICourseRepository> Courses { get; } = new();
    public Mock<IFeaturedPromoItemRepository> FeaturedPromoItems { get; } = new();
    public Mock<ILookupRepository> Lookups { get; } = new();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IAuthRepository>();
            services.RemoveAll<IAppRoleRepository>();
            services.RemoveAll<IAppUserRepository>();
            services.RemoveAll<IPublishStatusRepository>();
            services.RemoveAll<IPartnerRepository>();
            services.RemoveAll<ICourseGroupRepository>();
            services.RemoveAll<ICourseRepository>();
            services.RemoveAll<IFeaturedPromoItemRepository>();
            services.RemoveAll<ILookupRepository>();
            services.AddScoped(_ => Auth.Object);
            services.AddScoped(_ => AppRoles.Object);
            services.AddScoped(_ => AppUsers.Object);
            services.AddScoped(_ => PublishStatuses.Object);
            services.AddScoped(_ => Partners.Object);
            services.AddScoped(_ => CourseGroups.Object);
            services.AddScoped(_ => Courses.Object);
            services.AddScoped(_ => FeaturedPromoItems.Object);
            services.AddScoped(_ => Lookups.Object);

            // Drop the global authenticated-user requirement for CRUD endpoint tests.
            services.PostConfigure<AuthorizationOptions>(options => options.FallbackPolicy = null);
        });

        return base.CreateHost(builder);
    }
}

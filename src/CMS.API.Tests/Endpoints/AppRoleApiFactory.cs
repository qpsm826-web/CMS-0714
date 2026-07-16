using System.Security.Claims;
using System.Text.Encodings.Web;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
    public Mock<IRowAuditRepository> RowAudits { get; } = new();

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
            services.RemoveAll<IRowAuditRepository>();
            services.AddScoped(_ => Auth.Object);
            services.AddScoped(_ => AppRoles.Object);
            services.AddScoped(_ => AppUsers.Object);
            services.AddScoped(_ => PublishStatuses.Object);
            services.AddScoped(_ => Partners.Object);
            services.AddScoped(_ => CourseGroups.Object);
            services.AddScoped(_ => Courses.Object);
            services.AddScoped(_ => FeaturedPromoItems.Object);
            services.AddScoped(_ => Lookups.Object);
            services.AddScoped(_ => RowAudits.Object);

            // Authenticate every request as an Admin so CRUD endpoint tests exercise the REAL
            // authorization pipeline — the global fallback policy AND any [Authorize(Roles="Admin")]
            // gate on the admin controllers — without minting a JWT per request. (Auth rejection
            // paths, e.g. 401 for anonymous, are covered separately via SecuredApiFactory.)
            services.AddAuthentication(TestAdminAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAdminAuthHandler>(
                    TestAdminAuthHandler.SchemeName, null);
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = TestAdminAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAdminAuthHandler.SchemeName;
            });
        });

        return base.CreateHost(builder);
    }
}

/// <summary>
/// Test authentication handler that authenticates every request as a fixed Admin user, so endpoint
/// tests run through the real authorization pipeline (fallback policy + role gates) as an authorized
/// caller. Used only by <see cref="AppRoleApiFactory"/>.
/// </summary>
internal sealed class TestAdminAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "TestAdmin";

    public TestAdminAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "test-admin"),
            new Claim("userName", "test-admin"),
            new Claim("userId", "test-admin"),
            new Claim(ClaimTypes.Role, "Admin"),
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

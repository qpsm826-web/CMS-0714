using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>
/// Hosts the API with the real "require authenticated user" fallback policy left intact, so
/// authorization behaviour can be exercised end-to-end. The data layer is still mocked (no SQL):
/// <see cref="Auth"/> supplies the JWT signing secret, <see cref="AppRoles"/> backs the protected
/// endpoint used to prove a valid token is accepted.
/// </summary>
public class SecuredApiFactory : WebApplicationFactory<Program>
{
    public Mock<IAuthRepository> Auth { get; } = new();
    public Mock<IAppRoleRepository> AppRoles { get; } = new();
    public Mock<IAppUserRepository> AppUsers { get; } = new();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IAuthRepository>();
            services.RemoveAll<IAppRoleRepository>();
            services.RemoveAll<IAppUserRepository>();
            services.AddScoped(_ => Auth.Object);
            services.AddScoped(_ => AppRoles.Object);
            services.AddScoped(_ => AppUsers.Object);
        });

        return base.CreateHost(builder);
    }
}

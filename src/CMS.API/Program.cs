using CMS.API.Auditing;
using CMS.API.Data;
using CMS.API.Middleware;
using CMS.API.Repositories;
using CMS.API.Security;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Dapper type handlers for DateOnly / TimeOnly columns.
SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
SqlMapper.AddTypeHandler(new TimeOnlyTypeHandler());

// QuestPDF requires an explicit license before the first render. CoursePdfDocument's
// static constructor also sets it (so tests that render without hosting Program work);
// this line keeps the choice visible at startup. Community tier: <$1M revenue and not
// government/public-sector or publicly traded — verify with finance before release.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

const string LocalhostCors = "LocalhostCors";

builder.Services.AddControllers();

// JWT bearer authentication. The signing key is resolved at validation time from
// SysConfig.appConfig.symmetricSecurityKey — the same key the AuthController signs with.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();
builder.Services.ConfigureOptions<JwtBearerConfiguration>();

// Every endpoint requires an authenticated user unless it opts out with [AllowAnonymous]
// (only AuthController does). The fallback policy applies where no other auth metadata exists.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CMS API",
        Version = "v1",
        Description = "CMS backend API (Dapper, .NET 9)."
    });

    var xmlPath = Path.Combine(AppContext.BaseDirectory, "CMS.API.xml");
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    // Let the Swagger UI send the "Authorization: Bearer <token>" header from /api/auth/login.
    var bearerScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the JWT returned by POST /api/auth/login.",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", bearerScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [bearerScheme] = [] });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy(LocalhostCors, policy => policy
        .SetIsOriginAllowed(origin =>
            Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

// Expose the current request (and its JWT) to the audit writer so it can stamp the acting user.
builder.Services.AddHttpContextAccessor();

builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

// Cross-cutting audit writer, called by repositories after Insert/Update/Delete (wired next step).
builder.Services.AddScoped<RowAuditWriter>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IAppRoleRepository, AppRoleRepository>();
builder.Services.AddScoped<IAppUserRepository, AppUserRepository>();
builder.Services.AddScoped<IPublishStatusRepository, PublishStatusRepository>();
builder.Services.AddScoped<IPartnerRepository, PartnerRepository>();
builder.Services.AddScoped<ICourseGroupRepository, CourseGroupRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IFeaturedPromoItemRepository, FeaturedPromoItemRepository>();
builder.Services.AddScoped<ILookupRepository, LookupRepository>();
builder.Services.AddScoped<IRowAuditRepository, RowAuditRepository>();

var app = builder.Build();

// Outermost: turn any unhandled exception into one safe, generic 500 (never leaking internals).
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Swagger is a development aid only. Serving it in production would expose the full API surface
// (routes + schemas) to anonymous callers, so it is gated to the Development environment.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CMS API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseCors(LocalhostCors);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

/// <summary>Exposed so CMS.API.Tests can host the API with WebApplicationFactory.</summary>
public partial class Program;

using GhaylFlow.Modules.Reporting.Contracts;
using GhaylFlow.Modules.Identity.Reporting;
using Asp.Versioning;
using GhaylFlow.Framework.Core.Context;
using GhaylFlow.Framework.Eventing;
using GhaylFlow.Framework.Persistence;
using GhaylFlow.Framework.Quota;
using GhaylFlow.Framework.Storage;
using GhaylFlow.Framework.Storage.Local;
using GhaylFlow.Framework.Storage.Services;
using GhaylFlow.Framework.Web.Modules;
using GhaylFlow.Modules.Identity.Authorization;
using GhaylFlow.Modules.Identity.Authorization.Jwt;
using Microsoft.AspNetCore.SignalR;
using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Identity.Data;
using GhaylFlow.Modules.Identity.Domain;
using GhaylFlow.Modules.Identity.Features.v1.Groups.AddUsersToGroup;
using GhaylFlow.Modules.Identity.Features.v1.Groups.CreateGroup;
using GhaylFlow.Modules.Identity.Features.v1.Groups.DeleteGroup;
using GhaylFlow.Modules.Identity.Features.v1.Groups.GetGroupById;
using GhaylFlow.Modules.Identity.Features.v1.Groups.GetGroupMembers;
using GhaylFlow.Modules.Identity.Features.v1.Groups.GetGroups;
using GhaylFlow.Modules.Identity.Features.v1.Groups.RemoveUserFromGroup;
using GhaylFlow.Modules.Identity.Features.v1.Groups.UpdateGroup;
using GhaylFlow.Modules.Identity.Features.v1.Impersonation.EndImpersonation;
using GhaylFlow.Modules.Identity.Features.v1.Impersonation.GetImpersonationGrants;
using GhaylFlow.Modules.Identity.Features.v1.Impersonation.RevokeImpersonationGrant;
using GhaylFlow.Modules.Identity.Features.v1.Impersonation.StartImpersonation;
using GhaylFlow.Modules.Identity.Features.v1.Permissions.GetPermissionCatalog;
using GhaylFlow.Modules.Identity.Features.v1.Roles;
using GhaylFlow.Modules.Identity.Features.v1.Roles.DeleteRole;
using GhaylFlow.Modules.Identity.Features.v1.Roles.GetRoleById;
using GhaylFlow.Modules.Identity.Features.v1.Roles.GetRoles;
using GhaylFlow.Modules.Identity.Features.v1.Roles.GetRoleWithPermissions;
using GhaylFlow.Modules.Identity.Features.v1.Roles.UpdateRolePermissions;
using GhaylFlow.Modules.Identity.Features.v1.Roles.UpsertRole;
using GhaylFlow.Modules.Identity.Features.v1.Sessions.AdminRevokeAllSessions;
using GhaylFlow.Modules.Identity.Features.v1.Sessions.AdminRevokeSession;
using GhaylFlow.Modules.Identity.Features.v1.Sessions.GetMySessions;
using GhaylFlow.Modules.Identity.Features.v1.Sessions.GetTenantSessions;
using GhaylFlow.Modules.Identity.Features.v1.Sessions.GetUserSessions;
using GhaylFlow.Modules.Identity.Features.v1.Sessions.RevokeAllSessions;
using GhaylFlow.Modules.Identity.Features.v1.Sessions.RevokeSession;
using GhaylFlow.Modules.Identity.Features.v1.Tokens.RefreshToken;
using GhaylFlow.Modules.Identity.Features.v1.Tokens.TokenGeneration;
using GhaylFlow.Modules.Identity.Features.v1.TwoFactor.Disable;
using GhaylFlow.Modules.Identity.Features.v1.TwoFactor.Enroll;
using GhaylFlow.Modules.Identity.Features.v1.TwoFactor.VerifyEnroll;
using GhaylFlow.Modules.Identity.Features.v1.Users.AssignUserRoles;
using GhaylFlow.Modules.Identity.Features.v1.Users.ChangePassword;
using GhaylFlow.Modules.Identity.Features.v1.Users.AdminConfirmEmail;
using GhaylFlow.Modules.Identity.Features.v1.Users.ConfirmEmail;
using GhaylFlow.Modules.Identity.Features.v1.Users.ResendConfirmationEmail;
using GhaylFlow.Modules.Identity.Features.v1.Users.DeleteUser;
using GhaylFlow.Modules.Identity.Features.v1.Users.ForgotPassword;
using GhaylFlow.Modules.Identity.Features.v1.Users.GetUserById;
using GhaylFlow.Modules.Identity.Features.v1.Users.GetUserGroups;
using GhaylFlow.Modules.Identity.Features.v1.Users.GetUserPermissions;
using GhaylFlow.Modules.Identity.Features.v1.Users.GetUserProfile;
using GhaylFlow.Modules.Identity.Features.v1.Users.GetUserRoles;
using GhaylFlow.Modules.Identity.Features.v1.Users.GetUsers;
using GhaylFlow.Modules.Identity.Features.v1.Users.RegisterUser;
using GhaylFlow.Modules.Identity.Features.v1.Users.ResetPassword;
using GhaylFlow.Modules.Identity.Features.v1.Users.SearchUsers;
using GhaylFlow.Modules.Identity.Features.v1.Users.SelfRegistration;
using GhaylFlow.Modules.Identity.Features.v1.Users.SetProfileImage;
using GhaylFlow.Modules.Identity.Features.v1.Users.ToggleUserStatus;
using GhaylFlow.Modules.Identity.Features.v1.Users.UpdateUser;
using GhaylFlow.Modules.Identity.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace GhaylFlow.Modules.Identity;

public class IdentityModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDataProvider, DirectoryReportProvider>();

        GhaylFlow.Framework.Shared.Constants.PermissionConstants.Register(
            GhaylFlow.Modules.Identity.Contracts.Authorization.IdentityPermissions.All);

        var services = builder.Services;
        services.Configure<PermissionSyncOptions>(builder.Configuration.GetSection(PermissionSyncOptions.SectionName));
        services.AddScoped<RolePermissionSyncer>();
        services.AddHostedService<RolePermissionSyncHostedService>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, PathAwareAuthorizationHandler>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<ICurrentUserService>());
        services.AddScoped<ICurrentUserInitializer>(sp => sp.GetRequiredService<ICurrentUserService>());
        services.AddScoped<IRequestContextService, RequestContextService>();
        services.AddScoped<IRequestContext>(sp => sp.GetRequiredService<IRequestContextService>());
        services.Configure<HubOptions>(options => options.AddFilter<SessionHubFilter>());
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IImpersonationGrantService, ImpersonationGrantService>();

        // User services - focused single-responsibility services
        services.AddTransient<IUserRegistrationService, UserRegistrationService>();
        services.AddTransient<IUserProfileService, UserProfileService>();
        services.AddTransient<IActiveUserDirectory, ActiveUserDirectory>();
        services.AddTransient<IUserStatusService, UserStatusService>();
        services.AddTransient<IUserRoleService, UserRoleService>();
        services.AddTransient<IUserPasswordService, UserPasswordService>();
        services.AddTransient<IUserPermissionService, UserPermissionService>();

        // Facade for backward compatibility
        services.AddTransient<IUserService, UserService>();

        services.AddTransient<IRoleService, RoleService>();
        services.AddHeroStorage(builder.Configuration);
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddHeroDbContext<IdentityDbContext>();
        // Eventing itself is bootstrapped by the host (AddEventingCore) — the outbox is framework
        // infrastructure, not Identity's. Handler registration stays per module.
        services.AddIntegrationEventHandlers(typeof(IdentityModule).Assembly);
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<IdentityDbContext>(
                name: "db:identity",
                failureStatus: HealthStatus.Unhealthy);
        services.AddScoped<IDbInitializer, IdentityDbInitializer>();

        // Configure password policy options
        services.Configure<PasswordPolicyOptions>(builder.Configuration.GetSection("PasswordPolicy"));

        // Tenant subscription grace period (shared "Billing" section) — used by the login expiry check.
        services.Configure<TenantGraceOptions>(builder.Configuration.GetSection(TenantGraceOptions.SectionName));

        services.AddOptions<TwoFactorOptions>()
            .BindConfiguration(nameof(TwoFactorOptions))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Register password history service
        services.AddScoped<IPasswordHistoryService, PasswordHistoryService>();

        // Register password expiry service
        services.AddScoped<IPasswordExpiryService, PasswordExpiryService>();

        // Register session service and background cleanup
        services.AddScoped<IMobileNotificationDelivery, MobileNotificationDelivery>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddHostedService<SessionCleanupHostedService>();

        // Register group role service for group-derived permissions
        services.AddScoped<IGroupRoleService, GroupRoleService>();

        // Quota gauge: reports live user count per tenant for the Users quota.
        services.AddScoped<IQuotaGaugeProvider, UserCountQuotaGaugeProvider>();

        services.AddIdentity<GhaylUser, GhaylRole>(options =>
        {
            options.Password.RequiredLength = IdentityModuleConstants.PasswordLength;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = true;
            options.User.RequireUniqueEmail = true;

            // Account lockout: 5 consecutive failed logins → 15-minute lockout (applies to new users by default).
            // IdentityService's login flow drives AccessFailedAsync / IsLockedOutAsync.
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
           .AddEntityFrameworkStores<IdentityDbContext>()
           .AddDefaultTokenProviders();

        //metrics
        services.AddSingleton<IdentityMetrics>();

        services.ConfigureJwtAuth();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var apiVersionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/identity")
            .WithTags("Identity")
            .WithApiVersionSet(apiVersionSet);

        // tokens
        group.MapMobileSessions();
        group.MapGenerateTokenEndpoint().AllowAnonymous().RequireRateLimiting("auth");
        group.MapRefreshTokenEndpoint().AllowAnonymous().RequireRateLimiting("auth");

        // The outbox is dispatched by the framework's OutboxDispatcherHostedService (on by default), which now claims
        // rows with FOR UPDATE SKIP LOCKED so several instances can drain safely. This module still registers no
        // dispatcher of its own: the outbox is framework infrastructure, not Identity's.

        // roles
        group.MapGetRolesEndpoint();
        group.MapGetRoleByIdEndpoint();
        group.MapDeleteRoleEndpoint();
        group.MapGetRolePermissionsEndpoint();
        group.MapUpdateRolePermissionsEndpoint();
        group.MapCreateOrUpdateRoleEndpoint();

        // permission catalog — every permission registered with the host,
        // filtered to the caller's tenant context (root vs admin set)
        group.MapGetPermissionCatalogEndpoint();

        // users
        group.MapAssignUserRolesEndpoint();
        group.MapChangePasswordEndpoint();
        group.MapAdminConfirmEmailEndpoint();
        group.MapResendConfirmationEmailEndpoint().RequireRateLimiting("auth");
        group.MapConfirmEmailEndpoint().RequireRateLimiting("auth");
        group.MapDeleteUserEndpoint();
        group.MapGetUserByIdEndpoint();
        group.MapGetCurrentUserPermissionsEndpoint();
        group.MapGetMeEndpoint();
        group.MapGetUserRolesEndpoint();
        group.MapGetUsersListEndpoint();
        group.MapSearchUsersEndpoint();
        group.MapRegisterUserEndpoint();
        group.MapForgotPasswordEndpoint().RequireRateLimiting("auth");
        group.MapResetPasswordEndpoint().RequireRateLimiting("auth");
        group.MapSelfRegisterUserEndpoint().RequireRateLimiting("auth");
        group.MapToggleUserStatusEndpoint();
        group.MapUpdateUserEndpoint();
        group.MapSetProfileImageEndpoint();

        // sessions - user endpoints
        group.MapGetMySessionsEndpoint();
        group.MapRevokeSessionEndpoint();
        group.MapRevokeAllSessionsEndpoint();

        // sessions - admin endpoints
        group.MapGetTenantSessionsEndpoint();
        group.MapGetUserSessionsEndpoint();
        group.MapAdminRevokeSessionEndpoint();
        group.MapAdminRevokeAllSessionsEndpoint();

        // groups
        group.MapGetGroupsEndpoint();
        group.MapGetGroupByIdEndpoint();
        group.MapCreateGroupEndpoint();
        group.MapUpdateGroupEndpoint();
        group.MapDeleteGroupEndpoint();
        group.MapGetGroupMembersEndpoint();
        group.MapAddUsersToGroupEndpoint();
        group.MapRemoveUserFromGroupEndpoint();

        // user groups
        group.MapGetUserGroupsEndpoint();

        // impersonation
        group.MapStartImpersonationEndpoint();
        group.MapEndImpersonationEndpoint();
        group.MapGetImpersonationGrantsEndpoint();
        group.MapRevokeImpersonationGrantEndpoint();

        // two-factor authentication (TOTP)
        group.MapEnrollTwoFactorEndpoint();
        group.MapVerifyEnrollTwoFactorEndpoint();
        group.MapDisableTwoFactorEndpoint();
    }
}

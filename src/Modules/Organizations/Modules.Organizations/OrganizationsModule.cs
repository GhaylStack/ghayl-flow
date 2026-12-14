using GhaylFlow.Modules.Reporting.Contracts;
using GhaylFlow.Modules.Organizations.Reporting;
using GhaylFlow.Modules.Organizations.Features.v1.RevokeScopeGrant;
using GhaylFlow.Modules.Organizations.Features.v1.AddScopeGrant;
using GhaylFlow.Modules.Organizations.Features.v1.EndMembership;
using GhaylFlow.Modules.Organizations.Features.v1.AddMembership;
using GhaylFlow.Modules.Organizations.Features.v1.SetUnitActivity;
using GhaylFlow.Modules.Organizations.Features.v1.MoveUnit;
using GhaylFlow.Modules.Organizations.Features.v1.UpdateUnit;
using GhaylFlow.Modules.Organizations.Features.v1.CreateUnit;
using GhaylFlow.Modules.Organizations.Features.v1.SaveUnitType;
using GhaylFlow.Modules.Organizations.Features.v1.GetUnitHistory;
using GhaylFlow.Modules.Organizations.Features.v1.GetScopeGrants;
using GhaylFlow.Modules.Organizations.Features.v1.GetMemberships;
using GhaylFlow.Modules.Organizations.Features.v1.GetUnit;
using GhaylFlow.Modules.Organizations.Features.v1.GetUnitTree;
using GhaylFlow.Modules.Organizations.Features.v1.SearchUnits;
using GhaylFlow.Modules.Organizations.Features.v1.ListUnitTypes;
using GhaylFlow.Modules.Organizations.Features.v1.GetOrganizationCapabilities;
using Asp.Versioning;
using GhaylFlow.Framework.Persistence;
using GhaylFlow.Framework.Shared.Constants;
using GhaylFlow.Framework.Web.Modules;
using GhaylFlow.Modules.Organizations.Authorization;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Organizations.Contracts.Authorization;
using GhaylFlow.Modules.Organizations.Data;
using GhaylFlow.Modules.Organizations.Features;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylFlow.Modules.Organizations.OrganizationsModule), 900)]

namespace GhaylFlow.Modules.Organizations;

public sealed class OrganizationsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDirectoryScope, DirectoryScope>();
        PermissionConstants.Register(OrganizationsPermissions.All);
        builder.Services.AddHeroDbContext<OrganizationsDbContext>();
        builder.Services.AddScoped<IDbInitializer, OrganizationsDbInitializer>();
        builder.Services.AddScoped<OrganizationAccess>();
        builder.Services.AddScoped<IOrganizationAccess>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationDuty>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationParticipants>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<OrganizationWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<OrganizationsDbContext>("db:organizations");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versionSet = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/organizations")
            .WithTags("Organizations").WithApiVersionSet(versionSet).RequireAuthorization();

        group.MapGetOrganizationCapabilitiesEndpoint();
        group.MapListUnitTypesEndpoint();
        group.MapSearchUnitsEndpoint();
        group.MapGetUnitTreeEndpoint();
        group.MapGetUnitEndpoint();
        group.MapGetMembershipsEndpoint();
        group.MapGetScopeGrantsEndpoint();
        group.MapGetUnitHistoryEndpoint();
        group.MapSetUnitTypeEndpoint();
        group.MapCreateUnitEndpoint();
        group.MapUpdateUnitEndpoint();
        group.MapSetUnitParentEndpoint();
        group.MapSetUnitActivityEndpoint();
        group.MapAddMembershipEndpoint();
        group.MapEndMembershipEndpoint();
        group.MapAddScopeGrantEndpoint();
        group.MapRevokeScopeGrantEndpoint();
    }
}

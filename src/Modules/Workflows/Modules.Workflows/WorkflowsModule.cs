using Hangfire;
using GhaylFlow.Modules.Workflows.Features.v1.PreviewRoute;
using GhaylFlow.Framework.Eventing;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using Asp.Versioning;
using GhaylFlow.Framework.Persistence;
using GhaylFlow.Framework.Shared.Constants;
using GhaylFlow.Framework.Web.Modules;
using GhaylFlow.Modules.Files.Contracts;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Workflows.Contracts;
using GhaylFlow.Modules.Workflows.Data;
using GhaylFlow.Modules.Workflows.Features;
using GhaylFlow.Modules.Workflows.Features.v1.CreatePurchase;
using GhaylFlow.Modules.Workflows.Features.v1.SaveWorkflowVersion;
using GhaylFlow.Modules.Workflows.Features.v1.ActivateWorkflowVersion;
using GhaylFlow.Modules.Workflows.Features.v1.CreateWorkflowRequest;
using GhaylFlow.Modules.Workflows.Features.v1.ActOnWorkflow;
using GhaylFlow.Modules.Workflows.Features.v1.GrantWorkflowDelegation;
using GhaylFlow.Modules.Workflows.Features.v1.RevokeWorkflowDelegation;
using GhaylFlow.Modules.Workflows.Features.v1.AttachWorkflowFile;
using GhaylFlow.Modules.Workflows.Features.v1.ListWorkflowDefinitions;
using GhaylFlow.Modules.Workflows.Features.v1.ListMyWorkflowRequests;
using GhaylFlow.Modules.Workflows.Features.v1.ListWorkflowUnits;
using GhaylFlow.Modules.Workflows.Features.v1.ListWorkflowTasks;
using GhaylFlow.Modules.Workflows.Features.v1.GetWorkflowRequest;
using GhaylFlow.Modules.Workflows.Features.v1.ListWorkflowDelegations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylFlow.Modules.Workflows.WorkflowsModule), 910)]

namespace GhaylFlow.Modules.Workflows;

public sealed class WorkflowsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        PermissionConstants.Register(WorkflowPermissions.All);
        builder.Services.AddSingleton<IOrganizationScopePermissions, WorkflowScopePermissions>();
        builder.Services.AddScoped<IFileAccessPolicy, WorkflowFilePolicy>();
        builder.Services.AddHeroDbContext<WorkflowsDbContext>();
        builder.Services.AddScoped<IDbInitializer, WorkflowsDbInitializer>();
        builder.Services.AddSingleton(new FlowCallbackBinding(FlowCallback.Read(builder.Configuration)));
        builder.Services.AddIntegrationEventHandlers(typeof(WorkflowsModule).Assembly);
        builder.Services.AddScoped<WorkflowAccess>();
        builder.Services.AddScoped<WorkflowWriter>();
        builder.Services.AddScoped<WorkflowNotificationPolicy>();
        builder.Services.AddScoped<IWorkflowNotificationPolicy>(sp => sp.GetRequiredService<WorkflowNotificationPolicy>());
        builder.Services.AddScoped<FlowDeadlineScanner>();
        builder.Services.AddScoped<FlowDeadlineJob>();
        builder.Services.AddHealthChecks().AddDbContextCheck<WorkflowsDbContext>("db:workflows");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versions = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/workflows")
            .WithTags("Workflows").WithApiVersionSet(versions).RequireAuthorization();
        endpoints.ServiceProvider.GetService<IRecurringJobManager>()?.AddOrUpdate<FlowDeadlineJob>(
            "flow-deadlines", job => job.RunAsync(CancellationToken.None), "* * * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });
        group.MapCreateWorkflowVersionEndpoint();
        group.MapSetActiveWorkflowVersionEndpoint();
        group.MapCreateWorkflowRequestEndpoint();
        group.MapSetWorkflowDecisionEndpoint();
        group.MapCreateWorkflowDelegationEndpoint();
        group.MapDeleteWorkflowDelegationEndpoint();
        group.MapAddWorkflowFileEndpoint();
        group.MapListWorkflowDefinitionsEndpoint();
        group.MapListMyWorkflowRequestsEndpoint();
        group.MapListWorkflowTasksEndpoint();
        group.MapListWorkflowUnitsEndpoint();
        group.MapGetWorkflowRequestEndpoint();
        group.MapListWorkflowDelegationsEndpoint();
        group.MapGetRoutePreviewEndpoint();
        group.MapCreatePurchaseEndpoint();
        group.MapListPurchasesEndpoint();
    }
}

internal sealed class WorkflowScopePermissions : IOrganizationScopePermissions
{
    public IReadOnlyCollection<string> Permissions { get; } = WorkflowPermissions.All.Select(p => p.Name).ToArray();
}

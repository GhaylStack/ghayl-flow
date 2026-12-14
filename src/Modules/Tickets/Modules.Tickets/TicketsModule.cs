using GhaylFlow.Modules.Reporting.Contracts;
using GhaylFlow.Modules.Tickets.Reporting;
using Hangfire;
using GhaylFlow.Modules.Tickets.Sla;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.SaveSlaPolicy;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.ListSlaPolicies;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.ListSlaUnits;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.GetSlaMetrics;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.GetSlaHistory;
using Asp.Versioning;
using GhaylFlow.Framework.Persistence;
using GhaylFlow.Framework.Shared.Constants;
using GhaylFlow.Framework.Web.Modules;
using GhaylFlow.Modules.Tickets.Contracts.Authorization;
using GhaylFlow.Modules.Tickets.Data;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.AddTicketComment;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.AssignTicket;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.CloseTicket;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.CreateTicket;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.DeleteTicket;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.GetTicketById;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.ListTicketComments;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.ListTrashedTickets;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.ReopenTicket;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.ResolveTicket;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.RestoreTicket;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.SearchTickets;
using GhaylFlow.Modules.Tickets.Features.v1.Tickets.UpdateTicket;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylFlow.Modules.Tickets.TicketsModule), 700)]

namespace GhaylFlow.Modules.Tickets;

public sealed class TicketsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDataProvider, TicketReportProvider>();

        PermissionConstants.Register(TicketsPermissions.All);

        builder.Services.AddScoped<GhaylFlow.Modules.Files.Contracts.IFileAccessPolicy, TicketFileAccessPolicy>();
        builder.Services.AddScoped<TicketServiceLevels>();
        builder.Services.AddScoped<TicketSlaScanner>();
        builder.Services.AddScoped<TicketSlaJob>();
        builder.Services.AddSingleton<IOrganizationScopePermissions, TicketScopePermissions>();
        builder.Services.AddOptions<TicketSlaOptions>().BindConfiguration("Tickets:Sla")
            .Validate(o => o.BatchSize is >= 1 and <= 500 && o.RetryMinutes is >= 1 and <= 1440).ValidateOnStart();
        builder.Services.AddHeroDbContext<TicketsDbContext>();
        builder.Services.AddScoped<IDbInitializer, TicketsDbInitializer>();

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<TicketsDbContext>(
                name: "db:tickets",
                failureStatus: HealthStatus.Unhealthy);
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        // No custom middleware needed
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints
            .MapGroup("api/v{version:apiVersion}")
            .WithTags("Tickets")
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();

        // Trash + comment routes register before the catch-all `{ticketId:guid}` GET so literal
        // segments win — minimal APIs match the first compatible pattern, so order matters.
        group.MapListTrashedTicketsEndpoint();
        group.MapAddTicketCommentEndpoint();
        group.MapListTicketCommentsEndpoint();

        group.MapRestoreTicketEndpoint();
        group.MapAssignTicketEndpoint();
        group.MapResolveTicketEndpoint();
        group.MapReopenTicketEndpoint();
        group.MapCloseTicketEndpoint();

        group.MapCreateSlaPolicyVersionEndpoint();
        group.MapListSlaPoliciesEndpoint();
        group.MapListSlaUnitsEndpoint();
        group.MapGetSlaMetricsEndpoint();
        group.MapGetSlaHistoryEndpoint();
        endpoints.ServiceProvider.GetService<IRecurringJobManager>()?.AddOrUpdate<TicketSlaJob>(
            "tickets-sla-scan", job => job.RunAsync(CancellationToken.None), "* * * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });
        group.MapCreateTicketEndpoint();
        group.MapSearchTicketsEndpoint();
        group.MapUpdateTicketEndpoint();
        group.MapDeleteTicketEndpoint();
        group.MapGetTicketByIdEndpoint();
    }
}

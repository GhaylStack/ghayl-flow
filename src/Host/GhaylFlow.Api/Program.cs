using GhaylFlow.Api;
using GhaylFlow.Framework.Eventing;
using GhaylFlow.Framework.Web;
using GhaylFlow.Framework.Web.Modules;
using GhaylFlow.Modules.Auditing;
using GhaylFlow.Modules.Identity;
using GhaylFlow.Modules.Identity.Contracts.v1.Tokens.TokenGeneration;
using GhaylFlow.Modules.Identity.Features.v1.Tokens.TokenGeneration;
using GhaylFlow.Modules.Multitenancy;
using GhaylFlow.Modules.Multitenancy.Contracts.v1.GetTenantStatus;
using GhaylFlow.Modules.Webhooks;
using GhaylFlow.Modules.Billing;
using GhaylFlow.Modules.Catalog;
using GhaylFlow.Modules.Organizations;
using GhaylFlow.Modules.Workflows;
using GhaylFlow.Modules.Reporting;
using GhaylFlow.Modules.Tickets;
using GhaylFlow.Modules.Multitenancy.Features.v1.GetTenantStatus;
using System.Reflection;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
DevelopmentSettings.AddLocalOverride(builder);

// Serialize enums as string names (reads still accept names or integers). [Flags] enums (AuditTag, BodyCapture)
// opt back to numeric via their own NumericEnumConverter since comma-joined flag strings break bitwise consumers. Frontends mirror this as string unions.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

if (builder.Environment.IsProduction())
{
    static void Require(IConfiguration config, string key)
    {
        if (string.IsNullOrWhiteSpace(config[key]))
        {
            throw new InvalidOperationException($"Missing required configuration '{key}' in Production.");
        }
    }

    var config = builder.Configuration;
    Require(config, "DatabaseOptions:ConnectionString");
    Require(config, "CachingOptions:Redis");
    Require(config, "JwtOptions:SigningKey");

    // Password-reset / confirmation links are built from this; without it those flows can only 500.
    // Absolute http(s) only: on Unix, Uri.TryCreate also accepts "/path" as a file:// URI.
    if (!Uri.TryCreate(config["FrontendOptions:DefaultOrigin"], UriKind.Absolute, out Uri? defaultOrigin)
        || (defaultOrigin.Scheme != Uri.UriSchemeHttp && defaultOrigin.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException(
            "Missing required configuration 'FrontendOptions:DefaultOrigin' in Production: set it to your dashboard URL, e.g. \"https://app.example.com\".");
    }
}

builder.Services.AddMediator(o =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.Assemblies = [
        typeof(GenerateTokenCommand),
        typeof(GenerateTokenCommandHandler),
        typeof(GetTenantStatusQuery),
        typeof(GetTenantStatusQueryHandler),
        typeof(GhaylFlow.Modules.Auditing.Contracts.AuditEnvelope),
        typeof(GhaylFlow.Modules.Auditing.Persistence.AuditDbContext),
        typeof(GhaylFlow.Modules.Webhooks.Contracts.v1.CreateWebhookSubscription.CreateWebhookSubscriptionCommand),
        typeof(GhaylFlow.Modules.Webhooks.WebhooksModule),
        typeof(GhaylFlow.Modules.Billing.Contracts.BillingContractsMarker),
        typeof(GhaylFlow.Modules.Billing.BillingModule),
        typeof(GhaylFlow.Modules.Catalog.Contracts.CatalogContractsMarker),
        typeof(GhaylFlow.Modules.Organizations.Contracts.OrganizationsContractsMarker),
        typeof(GhaylFlow.Modules.Workflows.Contracts.WorkflowsContractsMarker),
        typeof(GhaylFlow.Modules.Reporting.Contracts.ReportingContractsMarker),
        typeof(GhaylFlow.Modules.Catalog.CatalogModule),
        typeof(GhaylFlow.Modules.Organizations.OrganizationsModule),
        typeof(GhaylFlow.Modules.Workflows.WorkflowsModule),
        typeof(GhaylFlow.Modules.Reporting.ReportingModule),
        typeof(GhaylFlow.Modules.Tickets.Contracts.TicketsContractsMarker),
        typeof(GhaylFlow.Modules.Tickets.TicketsModule),
        typeof(GhaylFlow.Modules.Files.Contracts.v1.Commands.RequestUploadUrlCommand),
        typeof(GhaylFlow.Modules.Files.FilesModule),
        typeof(GhaylFlow.Modules.Chat.Contracts.v1.Commands.CreateChannelCommand),
        typeof(GhaylFlow.Modules.Chat.ChatModule),
        typeof(GhaylFlow.Modules.Notifications.Contracts.v1.Commands.MarkNotificationReadCommand),
        typeof(GhaylFlow.Modules.Notifications.NotificationsModule)];
});

var moduleAssemblies = new Assembly[]
{
    typeof(IdentityModule).Assembly,
    typeof(MultitenancyModule).Assembly,
    typeof(AuditingModule).Assembly,
    typeof(GhaylFlow.Modules.Files.FilesModule).Assembly,
    typeof(WebhooksModule).Assembly,
    typeof(BillingModule).Assembly,
    typeof(CatalogModule).Assembly,
    typeof(OrganizationsModule).Assembly,
    typeof(WorkflowsModule).Assembly,
    typeof(ReportingModule).Assembly,
    typeof(TicketsModule).Assembly,
    typeof(GhaylFlow.Modules.Chat.ChatModule).Assembly,
    typeof(GhaylFlow.Modules.Notifications.NotificationsModule).Assembly,
};

builder.AddHeroPlatform(o =>
{
    o.EnableCaching = true;
    o.EnableMailing = true;
    o.EnableJobs = true;
    o.EnableQuotas = true;
    o.EnableSse = true;
    o.EnableRealtime = true;
});

// The transactional outbox is framework infrastructure with exactly one owner
// (EventingDbContext), so the host registers it once for every module (issue #1349).
builder.Services.AddEventingCore(builder.Configuration);

builder.AddModules(moduleAssemblies);

// Self-heal deployments carrying retired per-module `{module}-outbox-dispatcher` Hangfire recurring jobs
// (the outbox is now dispatched by OutboxDispatcherHostedService). No-op once the storage is clean.
builder.Services.AddHostedService<GhaylFlow.Api.OrphanedOutboxRecurringJobCleanupService>();

// Demo data is provisioned by the DbMigrator's `seed-demo` verb, not the API — the API never mutates data on startup.
// See src/Host/GhaylFlow.DbMigrator/README.md.

var app = builder.Build();

app.UseHeroMultiTenantDatabases();
app.UseHeroPlatform(p =>
{
    p.MapModules = true;
    p.ServeStaticFiles = true;
    p.UseQuotas = true;
    p.MapSseEndpoints = true;
    p.MapRealtime = true;
});

app.MapGet("/", () => Results.Ok(new { message = "hello world!" }))
   .WithTags("GhaylFlow")
   .AllowAnonymous();
await app.RunAsync();

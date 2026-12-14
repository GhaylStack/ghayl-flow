using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GhaylFlow.Framework.Eventing;
using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using GhaylFlow.Modules.Workflows.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GhaylFlow.Modules.Workflows.Features;

public sealed record FlowCallbackBinding(FlowCallback? Target);

// One explicit operator binding. No URI, credentials or purchase details are persisted with the event.
public sealed class FlowCallback
{
    private readonly string tenant;
    private readonly Guid unit;
    private readonly Uri endpoint;
    private readonly IPAddress address;
    private readonly byte[] key;
    private readonly string fingerprint;

    private FlowCallback(string tenantId, Guid unitId, Uri url, IPAddress ip, byte[] secret)
    {
        tenant = tenantId;
        unit = unitId;
        endpoint = url;
        address = ip;
        key = secret;
        fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url.AbsoluteUri + "|" + ip)));
    }

    internal static string Correlation(Guid id) => $"flow-result-{id:N}";

    public static FlowCallback? Read(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection("FlowCallback");
        if (!section.GetValue<bool>("Enabled")) return null;
        var options = configuration.GetSection(nameof(EventingOptions)).Get<EventingOptions>() ?? new EventingOptions();
        var secret = new byte[32];
        if (!string.Equals(options.Provider, "InMemory", StringComparison.OrdinalIgnoreCase) ||
            // A dispatcher leases the entire batch before serial delivery. Do not let other events
            // consume the callback's lease. Keep the five-second transport well inside that lease.
            options.OutboxBatchSize != 1 || options.OutboxClaimLeaseSeconds < 300 || !options.EnableInbox ||
            options.OutboxMaxRetries is < 1 or > 10 ||
            section["TenantId"] is not { Length: > 0 } tenantId ||
            !Guid.TryParse(section["UnitId"], out var unitId) || unitId == Guid.Empty ||
            !Uri.TryCreate(section["Endpoint"], UriKind.Absolute, out var url) ||
            url.Scheme != Uri.UriSchemeHttps || url.Port != 443 || url.HostNameType != UriHostNameType.Dns ||
            url.IsLoopback || url.UserInfo.Length != 0 || url.Query.Length != 0 || url.Fragment.Length != 0 ||
            !string.Equals(url.IdnHost, section["AllowedHost"], StringComparison.OrdinalIgnoreCase) ||
            !IPAddress.TryParse(section["AllowedIPv4"], out var ip) || !IsPublic(ip) ||
            !Convert.TryFromBase64String(section["SigningKey"] ?? "", secret, out var length) || length != 32)
            throw new InvalidOperationException("Invalid Flow callback binding or eventing configuration.");
        return new FlowCallback(tenantId, unitId, url, ip, secret);
    }

    private static bool IsPublic(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
        var b = ip.GetAddressBytes();
        return b[0] is not (0 or 10 or 127 or >= 224) &&
            !(b[0] == 100 && b[1] is >= 64 and <= 127) &&
            !(b[0] == 169 && b[1] == 254) && !(b[0] == 172 && b[1] is >= 16 and <= 31) &&
            !(b[0] == 192 && b[1] is 0 or 168 or 88) &&
            !(b[0] == 198 && b[1] is 18 or 19 or 51) && !(b[0] == 203 && b[1] == 0);
    }

    public FlowCompletedEvent? Create(string tenantId, Guid unitId, Guid requestId, int revision, string outcome, DateTime utc) =>
        tenant == tenantId && unit == unitId && outcome is "Approved" or "Rejected"
            ? new(Guid.CreateVersion7(), utc, tenant, Correlation(requestId), "Workflows",
                unit, requestId, revision, outcome, fingerprint)
            : null;

    private string Sign(string text) =>
        Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(text)));

    internal async Task DeliverAsync(FlowCompletedEvent message, TimeProvider clock, CancellationToken ct)
    {
        // Connect to the pinned address. TLS still validates the DNS name on the approved URI.
        using var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseCookies = false, UseProxy = false, MaxResponseHeadersLength = 8,
            ConnectCallback = async (_, token) =>
            {
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    await socket.ConnectAsync(address, 443, token).ConfigureAwait(false);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            }
        };
        await SendAsync(message, clock, handler, ct).ConfigureAwait(false);
    }

    public async Task SendAsync(FlowCompletedEvent message, TimeProvider clock, HttpMessageHandler transport, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(transport);
        if (message.TenantId != tenant || message.UnitId != unit || message.Destination != fingerprint ||
            message.Outcome is not ("Approved" or "Rejected") || message.CorrelationId != Correlation(message.RequestId))
            throw new InvalidOperationException("Flow callback binding mismatch.");
        var body = JsonSerializer.Serialize(new
        {
            deliveryId = message.Id, tenantId = tenant, unitId = unit, requestId = message.RequestId,
            revision = message.Revision, outcome = message.Outcome, occurredOnUtc = message.OccurredOnUtc
        });
        var timestamp = clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var signature = Sign($"flow-v1\n{timestamp}\n{nonce}\n{body}");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("X-Flow-Time", timestamp);
        request.Headers.Add("X-Flow-Nonce", nonce);
        request.Headers.Add("X-Flow-Signature", signature);
        request.Headers.Add("Idempotency-Key", message.Id.ToString("D"));
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        using var client = new HttpClient(transport, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(5) };
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            if (response.IsSuccessStatusCode && response.Headers.TryGetValues("X-Flow-Ack", out var values) &&
                values.SingleOrDefault() is { Length: 64 } ack &&
                CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(ack),
                    Encoding.ASCII.GetBytes(Sign($"ack-v1\n{signature}")))) return;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception) { /* Keep remote content and transport diagnostics out of the outbox. */ }
        throw new InvalidOperationException("Flow callback failed or acknowledgement was invalid.");
    }
}

public sealed class FlowCallbackHandler(WorkflowsDbContext db, FlowCallbackBinding binding, TimeProvider clock)
    : IIntegrationEventHandler<FlowCompletedEvent>
{
    public async Task HandleAsync(FlowCompletedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var callback = binding.Target ?? throw new InvalidOperationException("Flow callback disabled.");
        if (db.TenantInfo?.Id != @event.TenantId || !await db.Requests.AnyAsync(r =>
            r.TenantId == @event.TenantId && r.UnitId == @event.UnitId && r.Id == @event.RequestId &&
            r.SourceType == "GhaylFlow" && r.Status == @event.Outcome && r.Revision == @event.Revision, ct).ConfigureAwait(false))
            throw new InvalidOperationException("Flow callback outcome mismatch.");
        await callback.DeliverAsync(@event, clock, ct).ConfigureAwait(false);
    }
}

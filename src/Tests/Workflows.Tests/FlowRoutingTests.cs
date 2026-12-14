using System.Net;
using GhaylFlow.Framework.Eventing;
using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Framework.Eventing.Outbox;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using System.Security.Cryptography;
using System.Text;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Features;
using GhaylFlow.Modules.Workflows.Features.v1.PreviewRoute;
using Microsoft.Extensions.Configuration;
using Shouldly;
using Xunit;

namespace Workflows.Tests;

public sealed class FlowRoutingTests
{
    [Fact]
    public void Conditional_ranges_use_original_indices_and_cannot_remove_the_first_reviewer()
    {
        PurchaseRule?[] rules = [null, new("OMR", Below: 50m), new("OMR", Minimum: 50m), new("USD", 10m)];
        PurchaseRouting.Select(rules, 49.999m, "OMR").ShouldBe([0, 1]);
        PurchaseRouting.Select(rules, 50m, "OMR").ShouldBe([0, 2]);
        PurchaseRouting.Select(rules, 50m, "USD").ShouldBe([0, 3]);
        PurchaseRouting.Select(rules, 50m, "EUR").ShouldBe([0]);
        var validator = new PreviewRouteCommandValidator();
        var preview = new PreviewRouteCommand(Guid.NewGuid(), 50m, "OMR", rules);
        validator.Validate(preview).IsValid.ShouldBeTrue();
        validator.Validate(preview with { Rules = [new("OMR", 50m)] }).IsValid.ShouldBeFalse();
        validator.Validate(preview with { Rules = [null, new("OMR", 50m, 50m)] }).IsValid.ShouldBeFalse();
        validator.Validate(preview with { Rules = [null, new("OMR", 2.0001m)] }).IsValid.ShouldBeFalse();
    }

    private static IConfigurationRoot Settings(Guid unit, byte[] key) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EventingOptions:OutboxBatchSize"] = "1",
            ["FlowCallback:Enabled"] = "true", ["FlowCallback:TenantId"] = "demo",
            ["FlowCallback:UnitId"] = unit.ToString(), ["FlowCallback:Endpoint"] = "https://review.example.org/outcome",
            ["FlowCallback:AllowedHost"] = "review.example.org", ["FlowCallback:AllowedIPv4"] = "93.184.216.34",
            ["FlowCallback:SigningKey"] = Convert.ToBase64String(key)
        }).Build();

    [Theory]
    [InlineData("FlowCallback:Endpoint", "https://other.example.org/outcome")]
    [InlineData("FlowCallback:Endpoint", "http://review.example.org/outcome")]
    [InlineData("FlowCallback:AllowedIPv4", "127.0.0.1")]
    [InlineData("FlowCallback:AllowedIPv4", "169.254.169.254")]
    [InlineData("FlowCallback:AllowedIPv4", "10.1.1.1")]
    [InlineData("FlowCallback:SigningKey", "")]
    [InlineData("EventingOptions:OutboxBatchSize", "100")]
    [InlineData("EventingOptions:OutboxBatchSize", "0")]
    [InlineData("EventingOptions:OutboxBatchSize", "2")]
    [InlineData("EventingOptions:OutboxClaimLeaseSeconds", "299")]
    [InlineData("EventingOptions:EnableInbox", "false")]
    [InlineData("EventingOptions:OutboxMaxRetries", "11")]
    public void Invalid_operator_bindings_fail_closed(string field, string value)
    {
        var settings = Settings(Guid.NewGuid(), RandomNumberGenerator.GetBytes(32));
        settings[field] = value;
        Should.Throw<InvalidOperationException>(() => FlowCallback.Read(settings));
    }

    [Fact]
    public async Task Callback_verifies_signed_receipt_and_rejects_replayed_acknowledgement()
    {
        var unit = Guid.NewGuid();
        var key = RandomNumberGenerator.GetBytes(32);
        var callback = FlowCallback.Read(Settings(unit, key))!;
        var request = Guid.NewGuid();
        var now = DateTime.UtcNow;
        callback.Create("other", unit, request, 4, "Approved", now).ShouldBeNull();
        callback.Create("demo", Guid.NewGuid(), request, 4, "Approved", now).ShouldBeNull();
        callback.Create("demo", unit, request, 4, "Pending", now).ShouldBeNull();
        var message = callback.Create("demo", unit, request, 4, "Approved", now)!;
        using var receiver = new Receiver(key);
        var ct = TestContext.Current.CancellationToken;
        await callback.SendAsync(message, TimeProvider.System, receiver, ct);
        await Should.ThrowAsync<InvalidOperationException>(() => callback.SendAsync(message, TimeProvider.System, receiver, ct));
        await Should.ThrowAsync<InvalidOperationException>(() => callback.SendAsync(message with { TenantId = "foreign" },
            TimeProvider.System, receiver, ct));
        receiver.Calls.ShouldBe(2);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public async Task Failed_receipt_retries_then_exhausts_the_attempt_budget(int failures, bool dead)
    {
        var unit = Guid.NewGuid();
        var key = RandomNumberGenerator.GetBytes(32);
        var callback = FlowCallback.Read(Settings(unit, key))!;
        var message = callback.Create("demo", unit, Guid.NewGuid(), 4, "Rejected", DateTime.UtcNow)!;
        var ct = TestContext.Current.CancellationToken;
        using var receiver = new Receiver(key);
        await callback.SendAsync(message, TimeProvider.System, receiver, ct);
        var store = Substitute.For<IOutboxStore>();
        var row = new OutboxMessage { Id = message.Id, Type = "Outcome", Payload = "test", RetryCount = failures };
        store.ClaimBatchAsync(1, Arg.Any<string>(), TimeSpan.FromSeconds(300), ct)
            .Returns(Task.FromResult<IReadOnlyList<OutboxMessage>>([row]));
        var serializer = Substitute.For<IEventSerializer>();
        serializer.Deserialize(row.Payload, row.Type).Returns(message);
        var bus = Substitute.For<IEventBus>();
        var receiptError = await Should.ThrowAsync<InvalidOperationException>(() => callback.SendAsync(message, TimeProvider.System, receiver, ct));
        bus.PublishAsync(message, ct).Returns(Task.FromException(receiptError));
        var dispatcher = new OutboxDispatcher(store, bus, serializer,
            Options.Create(new EventingOptions { OutboxBatchSize = 1, OutboxMaxRetries = 2 }),
            NullLogger<OutboxDispatcher>.Instance);
        await dispatcher.DispatchAsync(ct);
        await store.Received(1).MarkAsFailedAsync(row, Arg.Any<string>(), dead, ct);
        await store.DidNotReceive().MarkAsProcessedAsync(row, ct);
        receiver.Calls.ShouldBe(2);
    }

    private sealed class Receiver(byte[] key) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        private string? firstAck;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            string Sign(string text) => Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(text)));
            var time = request.Headers.GetValues("X-Flow-Time").Single();
            var nonce = request.Headers.GetValues("X-Flow-Nonce").Single();
            string body = await request.Content!.ReadAsStringAsync(cancellationToken);
            var signature = Sign($"flow-v1\n{time}\n{nonce}\n{body}");
            request.Headers.GetValues("X-Flow-Signature").Single().ShouldBe(signature);
            firstAck ??= Sign($"ack-v1\n{signature}");
            var response = new HttpResponseMessage(HttpStatusCode.NoContent);
            response.Headers.Add("X-Flow-Ack", firstAck);
            return response;
        }
    }
}

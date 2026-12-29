using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rfid.ReferenceModel;

if (args is not ([] or ["--replay"]))
{
    Console.Error.WriteLine("Usage: Rfid.ReferenceModel [--replay]");
    return 2;
}

var options = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    RespectRequiredConstructorParameters = true,
    Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) }
};

T Load<T>(string name) =>
    JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "examples", name)), options)
        ?? throw new InvalidDataException(name);

var changes = Load<Fixture<SubscriptionEvent>>("subscription-state-changes.json").Cases;
var snapshots = Load<Fixture<TagSnapshot>>("tag-snapshots.json").Cases;
var scenario = Load<ReadScenario>("rfid-reads.json");

// The fixture follows one vehicle through checkout and a subsequent full snapshot.
var projection = new SubscriptionProjection();
var vehicle = changes.Select(change => change.VehicleRef).Distinct().Single();
foreach (var change in changes)
{
    if (projection.Apply(change) != EventApplyResult.Applied)
    {
        throw new InvalidDataException($"Unexpected event order at {change.EventId}.");
    }
}

var store = new TagSnapshotStore();
var snapshot = snapshots.Single();
store.ApplyFull(snapshot);
var tag = store.Tags.Values.Single(item => item.VehicleRef == vehicle);
if (tag.SubscriptionState != projection.CurrentState || tag.UpdatedAt < changes.Last().RecordedAt)
{
    throw new InvalidDataException("The snapshot does not reflect the latest subscription event.");
}

var lastAllowed = new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);
var decisions = new List<AccessDecision>();
var intents = new List<OutputIntent>();
var outbox = new LocalOutbox();
foreach (var read in scenario.Cases)
{
    var context = new DecisionContext(read.ObservedAt < scenario.FieldPathUnavailableFrom,
        ControllerBusy: false, TimeSpan.FromMinutes(2), lastAllowed);
    var decision = AccessDecisionEngine.Evaluate(read, snapshot, context);
    decisions.Add(decision);
    if (decision.Decision == AccessOutcome.Allow)
    {
        lastAllowed[read.TagId] = decision.DecidedAt;
    }

    var index = decisions.Count;
    var issuedAt = decision.DecidedAt.AddSeconds(1);
    var payload = JsonSerializer.SerializeToUtf8Bytes(decision, options);
    var message = new OutboxMessage($"demo-outbox-{index:000}", decision.CorrelationId, 100 + index,
        issuedAt, OutboxState.Pending, null, "decision_issued", Convert.ToHexStringLower(SHA256.HashData(payload)), 1);
    outbox.Enqueue(message);
    // Simulate one upstream receipt. Other decisions remain queued locally.
    if (index == 2)
    {
        outbox.Acknowledge(message.MessageId, issuedAt.AddSeconds(1));
    }

    intents.Add(OutputIntentPlanner.Plan(decision, OutputMode.DryRun, fieldCommissioned: false,
        issuedAt.AddSeconds(1), $"demo-intent-{index:000}"));
}

var first = decisions.First();
var intent = intents.First();
var events = new[]
{
    new WashEvent("demo-event-read-001", first.CorrelationId, "tag_read", first.DecidedAt, "reader_edge", null, 1),
    new WashEvent("demo-event-decision-001", first.CorrelationId, "decision_issued", first.DecidedAt.AddSeconds(1),
        "access_api", JsonNamingPolicy.SnakeCaseLower.ConvertName(first.Decision.ToString()), 2),
    new WashEvent("demo-event-command-001", first.CorrelationId, "command_rejected", intent.RequestedAt,
        "plc_bridge", intent.Reason, 3)
};

object result = args.Length == 0
    ? new { decision = first, output_intent = intent }
    : new
    {
        subscription_state_changes = changes,
        tag_snapshots = snapshots,
        rfid_reads = scenario.Cases,
        decisions,
        output_intents = intents,
        local_outbox = outbox.Messages.OrderBy(item => item.Sequence),
        wash_events = events
    };
Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions(options) { WriteIndented = true }));
return 0;

internal sealed record Fixture<T>(T[] Cases);
internal sealed record ReadScenario(RfidRead[] Cases, DateTimeOffset FieldPathUnavailableFrom);
internal sealed record WashEvent(string EventId, string CorrelationId, string EventType, DateTimeOffset OccurredAt,
    string Source, string? Outcome, long Sequence);

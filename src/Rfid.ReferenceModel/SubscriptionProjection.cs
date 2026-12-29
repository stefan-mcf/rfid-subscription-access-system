using System.Text.Json.Serialization;

namespace Rfid.ReferenceModel;

public enum SubscriptionState
{
    PendingCheckout,
    Active,
    PastDue,
    Paused,
    Cancelled,
    Incomplete,
    Inactive
}

public enum EventApplyResult
{
    Applied,
    Duplicate,
    OutOfOrder
}

public sealed record SubscriptionEvent(
    string EventId,
    [property: JsonPropertyName("event_sequence")] long Sequence,
    SubscriptionState State,
    DateTimeOffset EffectiveAt,
    string ProviderEventRef,
    string AccountRef,
    string VehicleRef,
    DateTimeOffset RecordedAt);

public sealed class SubscriptionProjection
{
    private readonly HashSet<string> _processedEventIds = new(StringComparer.Ordinal);

    public long LastSequence { get; private set; }

    public SubscriptionState? CurrentState { get; private set; }

    public EventApplyResult Apply(SubscriptionEvent subscriptionEvent)
    {
        ArgumentNullException.ThrowIfNull(subscriptionEvent);

        if (_processedEventIds.Contains(subscriptionEvent.EventId))
        {
            return EventApplyResult.Duplicate;
        }

        if (subscriptionEvent.Sequence <= LastSequence)
        {
            return EventApplyResult.OutOfOrder;
        }

        _processedEventIds.Add(subscriptionEvent.EventId);
        LastSequence = subscriptionEvent.Sequence;
        CurrentState = subscriptionEvent.State;
        return EventApplyResult.Applied;
    }
}

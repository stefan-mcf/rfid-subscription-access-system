namespace Rfid.ReferenceModel;

public enum OutputMode
{
    DryRun,
    Live
}

public enum OutputIntentStatus
{
    Pending,
    Suppressed
}

public sealed record OutputIntent(
    string IntentId,
    string CorrelationId,
    int? WashProgram,
    OutputMode Mode,
    bool FieldCommissioned,
    bool ActuationPermitted,
    OutputIntentStatus Status,
    string Reason,
    DateTimeOffset RequestedAt,
    DateTimeOffset ExpiresAt);

public static class OutputIntentPlanner
{
    public static OutputIntent Plan(
        AccessDecision decision,
        OutputMode mode,
        bool fieldCommissioned,
        DateTimeOffset requestedAt,
        string intentId)
    {
        if (mode is not (OutputMode.DryRun or OutputMode.Live))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        if (decision.Decision != AccessOutcome.Allow ||
            decision.Reason != AccessReasons.ActiveSubscription ||
            decision.WashProgram is null or < 1 or > 3 ||
            requestedAt < decision.DecidedAt ||
            decision.ValidUntil is null)
        {
            return Suppressed("decision_not_allowed");
        }

        if (decision.ValidUntil <= requestedAt)
        {
            return Suppressed("decision_expired");
        }

        if (mode == OutputMode.DryRun)
        {
            return Suppressed("dry_run_only");
        }

        if (!fieldCommissioned)
        {
            return Suppressed("field_not_commissioned");
        }

        return new OutputIntent(
            intentId,
            decision.CorrelationId,
            decision.WashProgram.Value,
            mode,
            fieldCommissioned,
            true,
            OutputIntentStatus.Pending,
            "eligible",
            requestedAt,
            decision.ValidUntil.Value);

        OutputIntent Suppressed(string reason) => new(
            intentId,
            decision.CorrelationId,
            reason == "decision_not_allowed" ? null : decision.WashProgram,
            mode,
            fieldCommissioned,
            false,
            OutputIntentStatus.Suppressed,
            reason,
            requestedAt,
            reason is "decision_not_allowed" or "decision_expired" ? requestedAt : decision.ValidUntil!.Value);
    }
}

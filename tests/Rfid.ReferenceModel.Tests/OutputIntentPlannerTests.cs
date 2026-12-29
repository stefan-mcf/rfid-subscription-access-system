using Rfid.ReferenceModel;

namespace Rfid.ReferenceModel.Tests;

public sealed class OutputIntentPlannerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-07-30T02:00:00Z");

    [Fact]
    public void Dry_run_records_intent_without_actuation_permission()
    {
        var intent = OutputIntentPlanner.Plan(AllowedDecision(), OutputMode.DryRun, false, Now.AddSeconds(1), "demo-intent-001");

        Assert.Equal(OutputIntentStatus.Suppressed, intent.Status);
        Assert.False(intent.ActuationPermitted);
        Assert.Equal("dry_run_only", intent.Reason);
    }

    [Fact]
    public void Live_mode_still_requires_field_commissioning()
    {
        var intent = OutputIntentPlanner.Plan(AllowedDecision(), OutputMode.Live, false, Now.AddSeconds(1), "demo-intent-001");

        Assert.Equal(OutputIntentStatus.Suppressed, intent.Status);
        Assert.False(intent.ActuationPermitted);
        Assert.Equal("field_not_commissioned", intent.Reason);
    }

    [Fact]
    public void Denied_decision_never_prepares_an_output()
    {
        var denied = AllowedDecision() with
        {
            Decision = AccessOutcome.Deny,
            Reason = AccessReasons.UnknownTag,
            WashProgram = null,
            ValidUntil = null
        };

        var intent = OutputIntentPlanner.Plan(denied, OutputMode.Live, true, Now.AddSeconds(1), "demo-intent-001");

        Assert.Equal(OutputIntentStatus.Suppressed, intent.Status);
        Assert.False(intent.ActuationPermitted);
        Assert.Equal("decision_not_allowed", intent.Reason);
        Assert.Null(intent.WashProgram);
    }

    [Fact]
    public void Commissioned_live_path_can_prepare_a_pending_intent()
    {
        var intent = OutputIntentPlanner.Plan(AllowedDecision(), OutputMode.Live, true, Now.AddSeconds(1), "demo-intent-001");

        Assert.Equal(OutputIntentStatus.Pending, intent.Status);
        Assert.True(intent.ActuationPermitted);
        Assert.Equal("eligible", intent.Reason);
    }

    [Theory]
    [InlineData(OutputMode.Live, -1, "decision_not_allowed")]
    [InlineData(OutputMode.Live, 15, "decision_expired")]
    [InlineData(OutputMode.DryRun, 16, "decision_expired")]
    public void Requests_outside_the_decision_window_are_suppressed(OutputMode mode, int offset, string reason)
    {
        var at = Now.AddSeconds(offset);
        var intent = OutputIntentPlanner.Plan(AllowedDecision(), mode, true, at, "demo-intent-001");

        Assert.Equal(reason, intent.Reason);
        Assert.False(intent.ActuationPermitted);
        Assert.Equal(at, intent.ExpiresAt);
    }

    [Fact]
    public void Unsupported_modes_cannot_fall_through_to_live()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            OutputIntentPlanner.Plan(AllowedDecision(), (OutputMode)99, true, Now, "demo-intent-001"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Invalid_programs_are_suppressed(int program)
    {
        var invalid = AllowedDecision() with { WashProgram = program };
        var intent = OutputIntentPlanner.Plan(invalid, OutputMode.Live, true, Now, "demo-intent-001");
        Assert.False(intent.ActuationPermitted);
        Assert.Null(intent.WashProgram);
    }

    private static AccessDecision AllowedDecision() =>
        new(
            "demo-decision-001",
            "A1B2C3D4",
            AccessOutcome.Allow,
            AccessReasons.ActiveSubscription,
            2,
            Now.AddSeconds(15),
            Now);
}

using System.Numerics;
using NUnit.Framework;
using PowerFantasy.Simulation;

public sealed class SentinelCombatTests
{
    [Test]
    public void StunExpiresAtOriginalTimeAfterFollowUp()
    {
        var state = new SentinelState();
        state.Stun();
        state.AdvanceClock(0.25f);
        state.Stun();
        Assert.That(state.StunRemaining, Is.EqualTo(0.5f));
        state.AdvanceClock(0.5f);
        Assert.That(state.StunRemaining, Is.Zero);
    }

    [Test]
    public void LeadingUsesTransverseVelocityAndCapsPrediction()
    {
        var aim = SentinelState.LeadAim(Vector3.Zero, new Vector3(0, 0, 40),
            new Vector3(500, 0, 0), 30, CombatDifficulty.Normal);
        Assert.That(aim.X, Is.GreaterThan(0).And.LessThanOrEqualTo(8));
        Assert.That(aim.Z, Is.EqualTo(40));
    }

    [Test]
    public void DodgeRespondsToCollisionCourseAndCannotRepeatImmediately()
    {
        var state = new SentinelState();
        var bolt = new EnergyBolt(1, new Vector3(0, 0, -5), new Vector3(0, 0, 20), 1f);
        Assert.That(state.TryDodge(bolt, Vector3.Zero, 1, CombatDifficulty.Normal), Is.True);
        Assert.That(state.TryDodge(bolt, Vector3.Zero, 1, CombatDifficulty.Normal), Is.False);
        Assert.That(state.DodgeDirection.X, Is.Not.Zero);
    }

    [Test]
    public void StunnedSentinelDoesNotDodgeOrRepositionUntilRecovery()
    {
        var state = new SentinelState();
        var bolt = new EnergyBolt(1, new Vector3(0, 0, -5), new Vector3(0, 0, 20), 1f);
        state.Stun();

        Assert.That(state.TryDodge(bolt, Vector3.Zero, 1, CombatDifficulty.Hard), Is.False);
        Assert.That(state.Move(Vector3.Zero, 40 * Vector3.UnitZ, 1, false, 0.02f), Is.EqualTo(Vector3.Zero));

        state.AdvanceClock(SentinelState.StunSeconds);
        Assert.That(state.Move(Vector3.Zero, 40 * Vector3.UnitZ, 1, false, 0.02f).Z, Is.Positive);
    }
}

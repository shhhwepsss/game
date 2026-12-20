using System;
using System.Numerics;
using NUnit.Framework;

namespace PowerFantasy.Simulation.Tests
{
    [Category("Combat")]
    public class EnergyBoltSimulationTests
    {
        [Test]
        public void AttackCycle_ChargesBeforeReleaseAndIgnoresPressDuringRecovery()
        {
            EnergyAttackCycle cycle = default;
            cycle = cycle.Step(true, 0.25f, 0.5f, 0.125f, out bool fired);
            Assert.That(fired, Is.False);
            Assert.That(cycle.ChargeRemaining, Is.EqualTo(0.25f));
            cycle = cycle.Step(true, 0.25f, 0.5f, 0.125f, out fired);
            Assert.That(fired, Is.False);
            cycle = cycle.Step(false, 0.25f, 0.5f, 0.125f, out fired);
            Assert.That(fired, Is.True);
            cycle = cycle.Step(true, 0.25f, 0.5f, 0.25f, out fired);
            Assert.That(fired, Is.False);
            Assert.That(cycle.ChargeRemaining, Is.Zero);
            cycle = cycle.Step(true, 0.25f, 0.5f, 0.25f, out fired);
            Assert.That(cycle.ChargeRemaining, Is.EqualTo(0.25f));
        }

        [Test]
        public void Step_FastBoltReportsFirstContactAndCannotHitTwice()
        {
            Vector3 target = Vector3.UnitZ * 10f;
            EnergyBolt bolt = EnergyBoltSimulation.Fire(5, Vector3.Zero, target, 120f, 2f);

            var contact = EnergyBoltSimulation.Step(bolt, target, 1f, 0.2f);
            Assert.That(contact.Hit, Is.True);
            Assert.That(contact.Bolt.Position.Z, Is.EqualTo(9f).Within(0.001f));
            Assert.That(contact.Finished, Is.True);
            Assert.That(EnergyBoltSimulation.Step(contact.Bolt, target, 1f, 0.2f).Hit, Is.False);
        }

        [Test]
        public void Step_LockedBoltKeepsLaunchDirectionAfterTargetMoves()
        {
            Vector3 targetAtRelease = Vector3.UnitZ * 10f;
            Vector3 aim = EnergyBoltSimulation.AimPoint(Vector3.UnitY, Vector3.UnitX, targetAtRelease, 1f, true);
            EnergyBolt bolt = EnergyBoltSimulation.Fire(5, Vector3.Zero, aim, 100f, 2f);
            Vector3 targetAfterDodging = targetAtRelease + Vector3.UnitX * 5f;

            var result = EnergyBoltSimulation.Step(bolt, targetAfterDodging, 1f, 0.2f);

            Assert.That(result.Hit, Is.False);
            Assert.That(result.Bolt.Position, Is.EqualTo(Vector3.UnitZ * 20f));
            Assert.That(result.Bolt.Velocity, Is.EqualTo(Vector3.UnitZ * 100f));
        }

        [Test]
        public void Step_MovingTargetCrossesBoltPathBetweenTicks()
        {
            var bolt = EnergyBoltSimulation.Fire(5, Vector3.Zero, Vector3.UnitZ, 20f, 2f);
            var targetAtEndOfTick = new Vector3(5f, 0f, 10f);
            var targetDisplacement = Vector3.UnitX * 10f;

            var step = EnergyBoltSimulation.Step(bolt, targetAtEndOfTick, 1f, 1f, targetDisplacement);

            Assert.That(step.Hit, Is.True);
            Assert.That(step.Bolt.Position.Z, Is.EqualTo(10f - 2f / MathF.Sqrt(5f)).Within(0.0001f));
        }

        [Test]
        public void AimPoint_UnlockedAttackUsesCrosshairRayFromOffsetCamera()
        {
            Vector3 viewOrigin = new Vector3(0f, 2f, -6f);
            Vector3 targetOnReticle = new Vector3(0f, 2f, 10f);
            Vector3 aim = EnergyBoltSimulation.AimPoint(viewOrigin, Vector3.UnitZ, targetOnReticle, 1f, false);
            Assert.That(aim, Is.EqualTo(new Vector3(0f, 2f, 9f)));
            EnergyBolt bolt = EnergyBoltSimulation.Fire(1, Vector3.Zero, aim, 100f, 2f);
            Assert.That(EnergyBoltSimulation.Step(bolt, targetOnReticle, 1f, 0.2f).Hit, Is.True);
        }

        [Test]
        public void Step_NearMissStopsAtExpiryBeforeReachingDistantTarget()
        {
            var bolt = EnergyBoltSimulation.Fire(2, Vector3.Zero, Vector3.UnitZ, 100f, 0.1f);
            var step = EnergyBoltSimulation.Step(bolt, new Vector3(1.01f, 0f, 9f), 1f, 0.2f);

            Assert.That(step.Hit, Is.False);
            Assert.That(step.Finished, Is.True);
            Assert.That(step.Bolt.Position, Is.EqualTo(Vector3.UnitZ * 10f));
        }
    }
}

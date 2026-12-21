using System;
using System.Numerics;
using NUnit.Framework;

namespace PowerFantasy.Simulation.Tests
{
    [Category("FlightControls")]
    public class FlightSimulationTests
    {
        private static readonly FlightTuning ManeuverTuning = new FlightTuning(
            12f, 3f, 1f, boostMaximumSpeed: 6f, brakeDeceleration: 8f, dashSpeed: 10f, dashCooldown: 1f);

        [Test]
        public void Step_CameraRotationDirectsMovementAndDashWithoutOverwritingLook()
        {
            var cameraRotation = RotationFromDegrees(-25f, 40f, 0f);
            var freeLook = RotationFromDegrees(12f, -70f, 0f);
            var start = new FighterState(Vector3.Zero, Vector3.Zero, Quaternion.Identity);
            var forward = new PlayerInputFrame(Vector3.UnitZ, lookRotation: freeLook, movementRotation: cameraRotation);
            var sidewaysDash = new PlayerInputFrame(Vector3.UnitX, dashPressed: true, lookRotation: freeLook,
                movementRotation: cameraRotation);

            var moved = FlightSimulation.Step(start, forward, ManeuverTuning, 1f);
            var dashed = FlightSimulation.Step(start, sidewaysDash, ManeuverTuning, 1f);

            const float directionTolerance = MathF.PI / 1800f;
            Vector3 expectedMoveDirection = Vector3.Transform(Vector3.UnitZ, cameraRotation);
            Vector3 expectedDashDirection = Vector3.Transform(Vector3.UnitX, cameraRotation);
            Assert.That(Vector3.Distance(Vector3.Normalize(moved.Velocity), expectedMoveDirection),
                Is.LessThan(directionTolerance));
            Assert.That(Vector3.Distance(Vector3.Normalize(dashed.Velocity), expectedDashDirection),
                Is.LessThan(directionTolerance));
            Assert.That(moved.LookRotation, Is.EqualTo(freeLook));
            Assert.That(dashed.LookRotation, Is.EqualTo(freeLook));
        }

        [Test]
        public void Step_WithBoostHeld_ClampsSpeedToBoostMaximum()
        {
            var start = new FighterState(Vector3.Zero, Vector3.Zero, Quaternion.Identity);
            var normal = FlightSimulation.Step(start, new PlayerInputFrame(Vector3.UnitZ), ManeuverTuning, 1f);
            var boosted = FlightSimulation.Step(
                start, new PlayerInputFrame(Vector3.UnitZ, boostHeld: true), ManeuverTuning, 1f);

            Assert.That(normal.Velocity, Is.EqualTo(Vector3.UnitZ * 3f));
            Assert.That(boosted.Velocity, Is.EqualTo(Vector3.UnitZ * 6f));
        }

        [Test]
        public void Step_WithBrakeHeld_StopsFasterThanNaturalDecay()
        {
            var start = new FighterState(Vector3.Zero, Vector3.UnitZ * 3f, Quaternion.Identity);
            var natural = FlightSimulation.Step(start, new PlayerInputFrame(Vector3.Zero), ManeuverTuning, 0.25f);
            var braking = FlightSimulation.Step(
                start, new PlayerInputFrame(Vector3.UnitZ, brakeHeld: true), ManeuverTuning, 0.25f);

            Assert.That(natural.Velocity, Is.EqualTo(Vector3.UnitZ * 2.75f));
            Assert.That(braking.Velocity, Is.EqualTo(Vector3.UnitZ));
        }

        [Test]
        public void Step_WithDash_FollowsLookRelativeWasdEvenWhenDrifting()
        {
            var start = new FighterState(Vector3.Zero, Vector3.UnitX, RotationFromDegrees(0f, 90f, 0f));
            var input = new PlayerInputFrame(Vector3.UnitX + Vector3.UnitY, dashPressed: true);

            var result = FlightSimulation.Step(start, input, ManeuverTuning, 0.25f);

            Assert.That(Vector3.Distance(result.Velocity, -Vector3.UnitZ * 10f), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(result.Position, -Vector3.UnitZ * 2.5f), Is.LessThan(0.0001f));
        }

        [Test]
        public void Step_WithDashAndNoWasd_FollowsLookForward()
        {
            var start = new FighterState(Vector3.Zero, Vector3.Zero, RotationFromDegrees(30f, 0f, 0f));
            var input = new PlayerInputFrame(Vector3.UnitY, dashPressed: true);

            var result = FlightSimulation.Step(start, input, ManeuverTuning, 0.25f);

            Assert.That(result.Velocity.Y, Is.EqualTo(-5f).Within(0.0001f));
            Assert.That(result.Velocity.Z, Is.EqualTo(8.660254f).Within(0.0001f));
        }

        [Test]
        public void Step_DashChargesRefillIndependentlyAndBlockedPressesDoNotQueue()
        {
            var tuning = new FlightTuning(12f, 3f, 100f, dashSpeed: 10f, dashCooldown: 3f);
            var start = new FighterState(Vector3.Zero, Vector3.Zero, Quaternion.Identity);
            var press = new PlayerInputFrame(Vector3.UnitX, dashPressed: true, lookRotation: Quaternion.Identity);

            var first = FlightSimulation.Step(start, press, tuning, 0.02f);
            var blockedByCooldown = FlightSimulation.Step(first, press, tuning, 2f);
            var second = FlightSimulation.Step(blockedByCooldown, press, tuning, 1f);
            var blockedByEmpty = FlightSimulation.Step(second, press, tuning, 3f);
            var refillWithoutPress = FlightSimulation.Step(blockedByEmpty, default, tuning, 4f);
            var third = FlightSimulation.Step(refillWithoutPress, press, tuning, 0.02f);
            var fourth = FlightSimulation.Step(third, press, tuning, 3f);

            Assert.That(start.DashCharges, Is.EqualTo(2));
            Assert.That(first.Velocity.X, Is.EqualTo(10f));
            Assert.That(blockedByCooldown.DashCooldownRemaining, Is.EqualTo(1f));
            Assert.That(blockedByCooldown.DashCount, Is.EqualTo(1));
            Assert.That(second.Velocity.X, Is.EqualTo(10f));
            Assert.That(blockedByEmpty.Velocity.X, Is.EqualTo(3f));
            Assert.That(blockedByEmpty.DashCharges, Is.Zero);
            Assert.That(blockedByEmpty.DashCount, Is.EqualTo(2));
            Assert.That(blockedByEmpty.DashFirstRechargeRemaining, Is.EqualTo(4f));
            Assert.That(blockedByEmpty.DashSecondRechargeRemaining, Is.EqualTo(7f));
            Assert.That(refillWithoutPress.Velocity.X, Is.Zero);
            Assert.That(refillWithoutPress.DashCharges, Is.EqualTo(1));
            Assert.That(third.Velocity.X, Is.EqualTo(10f));
            Assert.That(fourth.Velocity.X, Is.EqualTo(10f));
            Assert.That(fourth.DashCount, Is.EqualTo(4));
        }

        [Test]
        public void Step_WithRepeatedDash_BlocksUntilCooldownExpires()
        {
            var start = new FighterState(Vector3.Zero, Vector3.Zero, Quaternion.Identity);
            var first = FlightSimulation.Step(
                start, new PlayerInputFrame(Vector3.UnitZ, dashPressed: true), ManeuverTuning, 0.25f);
            var nextInput = new PlayerInputFrame(Vector3.UnitX, dashPressed: true);
            var blocked = FlightSimulation.Step(first, nextInput, ManeuverTuning, 0.75f);
            var ready = FlightSimulation.Step(blocked, nextInput, ManeuverTuning, 0.25f);

            Assert.That(first.DashCooldownRemaining, Is.EqualTo(1f));
            Assert.That(blocked.DashCooldownRemaining, Is.EqualTo(0.25f));
            Assert.That(blocked.Velocity, Is.Not.EqualTo(Vector3.UnitX * 10f));
            Assert.That(ready.Velocity, Is.EqualTo(Vector3.UnitX * 10f));
        }

        [TestCase(1f, 0.5f)]
        [TestCase(-1f, -0.5f)]
        public void Step_WithVerticalInput_UsesCameraLocalVertical(float vertical, float expectedForward)
        {
            var lookRotation = RotationFromDegrees(30f, 0f, 0f);
            var state = new FighterState(Vector3.Zero, Vector3.Zero, lookRotation);
            var input = new PlayerInputFrame(new Vector3(0f, vertical, 0f));
            var tuning = new FlightTuning(1f, 2f, 1f);

            var result = FlightSimulation.Step(state, input, tuning, 1f);

            Assert.That(result.Velocity.X, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(result.Velocity.Y, Is.EqualTo(vertical * 0.8660254f).Within(0.0001f));
            Assert.That(result.Velocity.Z, Is.EqualTo(expectedForward).Within(0.0001f));
        }

        [Test]
        public void Step_WithForwardInput_AcceleratesAndMovesInLookDirection()
        {
            var state = new FighterState(Vector3.Zero, Vector3.Zero, RotationFromDegrees(0f, 90f, 0f));
            var input = new PlayerInputFrame(Vector3.UnitZ);
            var tuning = new FlightTuning(4f, 10f, 2f);

            var result = FlightSimulation.Step(state, input, tuning, 0.5f);

            Assert.That(Vector3.Distance(result.Velocity, Vector3.UnitX * 2f), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(result.Position, Vector3.UnitX), Is.LessThan(0.0001f));
        }

        [Test]
        public void Step_WithDiagonalInput_RespectsMaximumSpeed()
        {
            var state = new FighterState(Vector3.Zero, Vector3.Zero, Quaternion.Identity);
            var input = new PlayerInputFrame(Vector3.UnitX + Vector3.UnitZ);
            var tuning = new FlightTuning(10f, 2f, 1f);

            var result = FlightSimulation.Step(state, input, tuning, 1f);

            Assert.That(result.Velocity.Length(), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(result.Velocity.X, Is.EqualTo(result.Velocity.Z).Within(0.0001f));
        }

        [Test]
        public void Step_WithNoInput_DecaysVelocityToZeroWithoutReversing()
        {
            var state = new FighterState(Vector3.Zero, Vector3.UnitZ, Quaternion.Identity);
            var input = new PlayerInputFrame(Vector3.Zero);
            var tuning = new FlightTuning(4f, 10f, 2f);

            var slowing = FlightSimulation.Step(state, input, tuning, 0.25f);
            var stopped = FlightSimulation.Step(slowing, input, tuning, 1f);

            Assert.That(slowing.Velocity, Is.EqualTo(Vector3.UnitZ * 0.5f));
            Assert.That(stopped.Velocity, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void Step_ReplayingInputFromSavedState_ReproducesMovementAndCooldown()
        {
            const float tick = 1f / 60f;
            var start = new FighterState(Vector3.Zero, Vector3.Zero, Quaternion.Identity);
            var saved = FlightSimulation.Step(start, new PlayerInputFrame(Vector3.UnitX, dashPressed: true),
                ManeuverTuning, tick);
            var recording = new[]
            {
                new PlayerInputFrame(Vector3.UnitZ, boostHeld: true, lookRotation: RotationFromDegrees(25f, 30f, 0f)),
                new PlayerInputFrame(-Vector3.UnitX, dashPressed: true),
                new PlayerInputFrame(Vector3.Zero, brakeHeld: true)
            };

            var playback = saved;
            var expected = new FighterState[recording.Length];
            for (int frame = 0; frame < recording.Length; frame++)
            {
                playback = FlightSimulation.Step(playback, recording[frame], ManeuverTuning, tick);
                expected[frame] = playback;
            }

            playback = saved;
            for (int frame = 0; frame < recording.Length; frame++)
            {
                playback = FlightSimulation.Step(playback, recording[frame], ManeuverTuning, tick);
                Assert.That(playback.Position, Is.EqualTo(expected[frame].Position));
                Assert.That(playback.Velocity, Is.EqualTo(expected[frame].Velocity));
                Assert.That(playback.LookRotation, Is.EqualTo(expected[frame].LookRotation));
                Assert.That(playback.DashCooldownRemaining, Is.EqualTo(expected[frame].DashCooldownRemaining));
            }
        }

        private static Quaternion RotationFromDegrees(float pitch, float yaw, float roll)
        {
            const float radiansPerDegree = MathF.PI / 180f;
            return Quaternion.CreateFromYawPitchRoll(
                yaw * radiansPerDegree, pitch * radiansPerDegree, roll * radiansPerDegree);
        }
    }
}

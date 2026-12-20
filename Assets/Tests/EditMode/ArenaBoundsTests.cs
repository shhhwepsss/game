using System;
using System.Numerics;
using NUnit.Framework;

namespace PowerFantasy.Simulation.Tests
{
    [Category("Arena")]
    public class ArenaBoundsTests
    {
        private static readonly ArenaTuning Arena = new ArenaTuning(new Vector3(3f, 4f, 5f), 10f, 0.9f, 10f);
        private static readonly FlightTuning Flight = new FlightTuning(12f, 3f, 1f, dashSpeed: 10f);

        [Test]
        public void GetReturnForce_InsideAndAtSoftThreshold_IsZero()
        {
            Assert.That(ArenaBounds.GetReturnForce(Arena.Center + Vector3.UnitY * 8f, Arena), Is.EqualTo(Vector3.Zero));
            Assert.That(ArenaBounds.GetReturnForce(Arena.Center + Vector3.UnitY * 9f, Arena), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void Step_OutsideSoftThreshold_PullsTowardCenterInProportionToExcess()
        {
            var near = new FighterState(Arena.Center + Vector3.UnitY * 9.5f, Vector3.Zero, Quaternion.Identity);
            var far = new FighterState(Arena.Center + Vector3.UnitY * 11f, Vector3.Zero, Quaternion.Identity);
            var noInput = new PlayerInputFrame(Vector3.Zero);

            var nearResult = FlightSimulation.Step(near, noInput, Flight, 0.1f, Arena);
            var farResult = FlightSimulation.Step(far, noInput, Flight, 0.1f, Arena);

            Assert.That(Vector3.Distance(nearResult.Velocity, -Vector3.UnitY * 0.5f), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(farResult.Velocity, -Vector3.UnitY * 2f), Is.LessThan(0.0001f));
        }

        [Test]
        public void Step_AfterDashPastBoundary_ReturnsWithinTwoSeconds()
        {
            const float tickDuration = 1f / 60f;
            var start = new FighterState(Arena.Center + Vector3.UnitX * 8.95f, Vector3.Zero, Quaternion.Identity);
            var dash = new PlayerInputFrame(Vector3.UnitX, dashPressed: true);
            var noInput = new PlayerInputFrame(Vector3.Zero);

            var state = FlightSimulation.Step(start, dash, Flight, tickDuration, Arena);
            Assert.That(Vector3.Distance(state.Position, Arena.Center), Is.GreaterThanOrEqualTo(9f));

            float farthestDistance = Vector3.Distance(state.Position, Arena.Center);
            for (int tick = 0; tick < 120; tick++)
            {
                state = FlightSimulation.Step(state, noInput, Flight, tickDuration, Arena);
                farthestDistance = MathF.Max(farthestDistance, Vector3.Distance(state.Position, Arena.Center));
            }

            Assert.That(farthestDistance, Is.GreaterThan(Arena.Radius));
            Assert.That(Vector3.Distance(state.Position, Arena.Center), Is.LessThan(9f));
        }
    }
}
